using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;
#if FIELD_CE
using CombatExtended;
#endif

namespace FieldEffects
{
    internal sealed class Blast : IExposable
    {
        public Blast() { }
        internal int changed;
        internal bool marked, pendingOnly;
        internal const float MaxRadius = 50f;
        internal IntVec3 center;
        internal Vector3 forward;
        internal int id, seed, born;
        internal bool airborne, water, hard;
        internal float radius;
        internal bool Large => radius > 8f;
        internal int Duration => Large ? Mathf.Min(272, 116 + Mathf.CeilToInt(6.5f * radius))
                                       : radius < 1.3f ? 59 : 124;
        // Include the stem, crown and rolling front when the origin is just off screen.
        internal int Margin => Large ? Mathf.CeilToInt(2f * radius + 6f) : radius < 1.3f ? 5 : 13;

        internal void Read(Explosion e)
        {
            id = e.thingIDNumber;
            changed = GenTicks.TicksGame;
            center = e.Position;
            radius = Mathf.Max(e.radius, .25f);
#if FIELD_CE
            airborne = e is ExplosionCE ce && ce.height > .35f;
#else
            airborne = false;
#endif
            var terrain = center.GetTerrain(e.Map);
            water = !airborne && terrain.IsWater;
            hard = terrain.IsFloor || terrain.IsIce || terrain.IsRock || terrain.IsRoad;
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

    // A weak map key gives the layer the lifetime of the map without a serialized MapComponent.
    internal sealed partial class BlastLayer
    {
        const int BlastLimit = 16, ColumnLimit = 3;
        static readonly ConditionalWeakTable<Map, BlastLayer> layers = new();
        readonly List<Blast> blasts = new(BlastLimit);
        internal static BlastLayer For(Map map) => layers.GetValue(map, _ => new BlastLayer());
        internal static BlastLayer Existing(Map map) => layers.TryGetValue(map, out var layer) ? layer : null;

        Blast FindById(int id)
        {
            foreach (var b in blasts) if (b.id == id) return b;
            return null;
        }

        internal bool Covers(Explosion e)
        {
            var b = FindById(e.thingIDNumber);
            return b != null && !b.pendingOnly && GenTicks.TicksGame - b.born < b.Duration;
        }

        void Expire(int now)
        {
            for (int i = blasts.Count - 1; i >= 0; --i)
                if (now - blasts[i].born >= blasts[i].Duration || (blasts[i].pendingOnly && blasts[i].marked))
                    blasts.RemoveAt(i);
        }

        internal void Offer(Explosion e)
        {
            // A reloaded pending record represents only the forthcoming ground mark.
            if (FindById(e.thingIDNumber) == null) Register(e);
        }

        internal void Register(Explosion e)
        {
            int now = GenTicks.TicksGame;
            Expire(now);
            var entry = FindById(e.thingIDNumber);
            // Never evict a visible effect to service a chain reaction. Overflow keeps native visuals.
            if (entry == null && blasts.Count >= BlastLimit) return;
            if (e.radius > 8f && (entry == null || !entry.Large))
            {
                int count = 0;
                foreach (var b in blasts) if (b.Large && !b.pendingOnly) ++count;
                if (count >= ColumnLimit)
                {
                    if (entry != null) blasts.Remove(entry);
                    return;
                }
            }
            if (entry == null)
            {
                entry = new Blast { born = now, seed = unchecked(e.thingIDNumber * 719 + now) };
                entry.Read(e);
                blasts.Add(entry);
            }
            else entry.Read(e);
        }

#if FIELD_CE
        internal void Merge(ExplosionCE keep, ExplosionCE drop, bool show)
        {
            var old = FindById(drop.thingIDNumber);
            var current = FindById(keep.thingIDNumber);
            if (old != null) blasts.Remove(old);
            if (!show)
            {
                if (current != null) blasts.Remove(current);
                return;
            }
            if (current == null && old != null)
            {
                old.id = keep.thingIDNumber;
                blasts.Add(old);
            }
            // Reuse the age and seed. If neither input has started yet, Started handles the survivor.
            if (current != null || old != null) Register(keep);
        }
#endif

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal void Draw(Map map)
        {
            if (blasts.Count == 0 && marks.Count == 0) return;
            int now = GenTicks.TicksGame;
            Expire(now);
            var view = Find.CameraDriver.CurrentViewRect;
            foreach (var mark in marks) mark.Draw(map, view, now, ref lastBuild);
            if (blasts.Count == 0) return;
            Color sky = Paint.Ambient(map);
            try
            {
                foreach (var b in blasts)
                {
                    if (b.pendingOnly || !view.ExpandedBy(b.Margin).Contains(b.center) || b.center.Fogged(map)) continue;
                    Paint.Burst(b, now - b.born, sky);
                }
            }
            finally { Paint.Flush(); }
        }
    }
}
