using System.Collections.Generic;
using Verse;

namespace FieldEffects
{
    internal sealed partial class BlastLayer
    {
        const int MarkLimit = 64;
        readonly List<Crater> marks = new();
        int lastBuild = -1;
        List<Crater> loading;
        List<Blast> pending;

        internal void Collect(Map map, HashSet<IntVec3> cells)
        {
            foreach (var mark in marks) mark.Collect(map, cells);
        }

        internal bool HasMark(Map map, IntVec3 c)
        {
            foreach (var mark in marks) if (mark.MarkAt(map, c, false)) return true;
            return false;
        }

        internal void ClearMarks(Map map, IntVec3 c)
        {
            foreach (var mark in marks) mark.MarkAt(map, c, true);
        }

        internal void Tick(Map map)
        {
            if (blasts.Count == 0 && marks.Count == 0) return;
            int now = GenTicks.TicksGame;
            Expire(now);
            // CE can merge detonations up to three ticks apart. Only commit the survivor.
            foreach (var b in blasts)
            {
                if (b.marked || b.airborne || b.water || now - b.changed < 4) continue;
                b.marked = true;
                var mark = Crater.Create(map, b);
                if (mark == null) continue;
                if (marks.Count >= MarkLimit)
                {
                    marks[0].Dispose();
                    marks.RemoveAt(0);
                }
                marks.Add(mark);
            }
            if (now % 250 != 0) return;
            for (int i = marks.Count - 1; i >= 0; --i)
                if (!marks[i].Weather(map, now))
                {
                    marks[i].Dispose();
                    marks.RemoveAt(i);
                }
        }

        // Optional map fields. No registered thing, terrain, component class or reference
        // is left in the base map lists. An unmodded game simply ignores these two fields.
        internal void ExposeData(Map map)
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                var existing = marks;
                var queued = blasts.FindAll(b => !b.marked && !b.airborne && !b.water);
                if (existing.Count > 0) Scribe_Collections.Look(ref existing, "fieldEffectsCraters", LookMode.Deep);
                if (queued.Count > 0) Scribe_Collections.Look(ref queued, "fieldEffectsPending", LookMode.Deep);
                return;
            }
            Scribe_Collections.Look(ref loading, "fieldEffectsCraters", LookMode.Deep);
            Scribe_Collections.Look(ref pending, "fieldEffectsPending", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            Restore(map, loading, pending);
            loading = null;
            pending = null;
        }

        internal void Restore(Map map, List<Crater> saved, List<Blast> queued)
        {
            if (saved != null)
                foreach (var m in saved)
                {
                    if (marks.Count >= MarkLimit) break;
                    if (m != null && m.Valid(map)) marks.Add(m);
                }
            if (queued == null) return;
            foreach (var b in queued)
            {
                if (blasts.Count >= BlastLimit) break;
                if (b == null || !b.center.InBounds(map) || !float.IsFinite(b.radius) ||
                    b.radius <= 0 || b.radius > Blast.MaxRadius) continue;
                b.pendingOnly = true;
                blasts.Add(b);
            }
        }

        internal static void Release(Map map)
        {
            GroundMarksV1.Forget(map);
            var layer = Existing(map);
            if (layer == null) return;
            layers.Remove(map);
            foreach (var mark in layer.marks) mark.Dispose();
        }
    }

    // 0.1.0 stored the two lists inside this exact component name. CustomMapComponent
    // is never auto-created. Migrate on load and remove the empty legacy container.
    public sealed class FieldMap : CustomMapComponent
    {
        List<Crater> marks;
        List<Blast> pending;
        public FieldMap(Map map) : base(map) { }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref marks, "fieldEffectsCraters", LookMode.Deep);
            Scribe_Collections.Look(ref pending, "fieldEffectsPending", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            BlastLayer.For(map).Restore(map, marks, pending);
            map.components.Remove(this);
        }
    }
}
