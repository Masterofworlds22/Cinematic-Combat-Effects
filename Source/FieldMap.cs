using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace FieldEffects
{
    internal sealed class Blast : IExposable
    {
        public Blast() { }
        internal IntVec3 center;
        internal Vector3 forward;
        internal int id, seed, born, changed;
        internal bool airborne, water, hard, marked, pendingOnly, skip = false;
        internal float radius;
        internal int Duration => radius < 1.3f ? 59 : 124;

        internal void Read(Explosion e, float height, int now)
        {
            center = e.Position;
            radius = Mathf.Clamp(e.radius, .25f, 8f);
            changed = now;
            // Conservative presentation threshold, independent of the CE wall collision rules.
            airborne = height > .35f;
            var surface = Hit.Ground(center.GetTerrain(e.Map));
            water = surface == Surface.Water;
            hard = surface == Surface.Hard;
            Thing shooter = e.instigator;
            forward = shooter?.Spawned == true && shooter.Map == e.Map ?
                (center.ToVector3Shifted() - shooter.Position.ToVector3Shifted()).Yto0().normalized : Vector3.zero;
        }
        // Only pending ground records are saved. Never replay a flash from an earlier session.
        public void ExposeData()
        {
            Scribe_Values.Look(ref center,"center");
            Scribe_Values.Look(ref born,"born");
            Scribe_Values.Look(ref changed,"changed");
            Scribe_Values.Look(ref id,"explosion");
            Scribe_Values.Look(ref seed,"seed");
            Scribe_Values.Look(ref radius,"radius");
            Scribe_Values.Look(ref hard,"hard");
        }
    }

    // One bounded queue per effect type. Only the small ground records are serialized.
    public sealed class FieldMap : MapComponent
    {
        const int BlastLimit=32, HitLimit=128, MarkLimit=64;
        readonly List<Blast> blasts = new();
        readonly Queue<Hit> hits = new();
        List<Crater> marks = new();
        List<Blast> pending;
        int lastBuild = -1;
        public FieldMap(Map map) : base(map) { }

        internal bool Covers(Explosion e)
        {
            if(e.radius>8f || e.Position.Fogged(map)) return false;
            foreach(var b in blasts) if(b.id==e.thingIDNumber) return !b.skip && !b.pendingOnly;
            return false;
        }

        internal void Register(Explosion e, float height)
        {
            int now = GenTicks.TicksGame;
            foreach (Blast b in blasts)
                if (b.id == e.thingIDNumber) { b.pendingOnly=false; b.Read(e,height,now); return; }
            var entry = new Blast { id=e.thingIDNumber, born=now, seed=unchecked(e.thingIDNumber*719+now) };
            entry.Read(e,height,now);
            if (blasts.Count>=BlastLimit) blasts.RemoveAt(0);
            blasts.Add(entry);
        }

#if FIELD_CE
        internal void Merge(CombatExtended.ExplosionCE keep, CombatExtended.ExplosionCE drop, bool owned)
        {
            Blast old = null, current = null;
            foreach (var b in blasts)
            {
                if (b.id == drop.thingIDNumber) old=b;
                if (b.id == keep.thingIDNumber) current=b;
            }
            if (old!=null && current!=null) blasts.Remove(old);
            var eventToKeep = current ?? old;
            if (eventToKeep == null && !owned) return; // Started creates the first visible record.
            if (eventToKeep == null)
            {
                if (blasts.Count>=BlastLimit) blasts.RemoveAt(0);
                eventToKeep = new Blast { born=GenTicks.TicksGame };
                blasts.Add(eventToKeep);
            }
            eventToKeep.id = keep.thingIDNumber;
            eventToKeep.skip |= owned || old?.skip==true || !keep.doVisualEffects || keep.Position.Fogged(map);
            eventToKeep.Read(keep,keep.height,GenTicks.TicksGame);
        }
#endif
        internal void RegisterHit(Hit hit)
        {
            if (hits.Count>=HitLimit) hits.Dequeue();
            hits.Enqueue(hit);
        }

        public override void MapComponentTick()
        {
            int now = GenTicks.TicksGame;
            while (hits.Count>0 && now-hits.Peek().tick>=23) hits.Dequeue();
            for (int i=blasts.Count-1; i>=0; --i)
            {
                var b = blasts[i];
                if (now-b.born>=b.Duration || (b.pendingOnly && b.marked)) { blasts.RemoveAt(i); continue; }
                // CE permits starts up to three ticks apart to merge. Delay the ground record only.
                if (b.marked || b.skip || b.airborne || b.water || now-b.changed<4) continue;
                b.marked = true;
                var mark = Crater.Create(map,b);
                if (mark == null) continue;
                if (marks.Count>=MarkLimit) { marks[0].Dispose(); marks.RemoveAt(0); }
                marks.Add(mark);
            }
            if (marks.Count==0 || now%250 != 0) return;
            for (int i=marks.Count-1; i>=0; --i)
                if (!marks[i].Weather(map,now)) { marks[i].Dispose(); marks.RemoveAt(i); }
        }

        public override void MapComponentDraw()
        {
            if (map!=Find.CurrentMap || Find.CameraDriver==null || (marks.Count==0 && hits.Count==0 && blasts.Count==0)) return;
            int now = GenTicks.TicksGame;
            var view = Find.CameraDriver.CurrentViewRect;
            foreach (var m in marks) m.Draw(map,view,now,ref lastBuild);
            if (blasts.Count==0 && hits.Count==0) return;
            Color sky=Paint.Ambient(map);
            var nearby = view.ExpandedBy(2);
            var wide = view.ExpandedBy(10);
            try
            {
                foreach (var b in blasts)
                {
                    if (b.skip || b.pendingOnly || !wide.Contains(b.center) || b.center.Fogged(map)) continue;
                    Paint.Burst(b,now-b.born,sky);
                }
                foreach (var h in hits)
                {
                    IntVec3 c=h.point.ToIntVec3();
                    if (nearby.Contains(c) && !c.Fogged(map)) Paint.Contact(h,now-h.tick,sky);
                }
            }
            finally { Paint.Flush(); }
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref marks, "fieldEffectsCraters",LookMode.Deep);
            if(Scribe.mode==LoadSaveMode.Saving)
                pending=blasts.FindAll(b=>!b.marked && !b.skip && !b.airborne && !b.water);
            Scribe_Collections.Look(ref pending, "fieldEffectsPending",LookMode.Deep);
            if(Scribe.mode==LoadSaveMode.Saving) pending=null;
            if (Scribe.mode==LoadSaveMode.PostLoadInit)
            {
                marks ??= new List<Crater>();
                marks.RemoveAll(m => m==null || !m.Valid(map));
                if (marks.Count>MarkLimit) marks.RemoveRange(0,marks.Count-MarkLimit);
                if(pending!=null)
                {
                    foreach(var b in pending)
                    {
                        if(blasts.Count>=BlastLimit)break;
                        if(b==null || !b.center.InBounds(map) || !float.IsFinite(b.radius) || b.radius<=0 || b.radius>8)continue;
                        b.pendingOnly=true;
                        blasts.Add(b);
                    }
                    pending=null;
                }
            }
        }
        public override void MapRemoved()
        {
            foreach (var m in marks) m.Dispose();
            marks.Clear(); hits.Clear(); blasts.Clear();
        }
    }
}
