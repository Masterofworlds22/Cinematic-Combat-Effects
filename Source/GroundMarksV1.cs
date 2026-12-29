using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;

namespace FieldEffects
{
    // Optional integration. Resolve this type after mod assemblies load. A provider
    // retains its own save data and rendering. Callbacks run on the game thread.
    public static class GroundMarksV1
    {
        static GroundMarkSettings Settings => CinematicCombatEffectsMod.Settings;
        public static int CraterLifetimeTicks => Settings.crater * GroundMarkSettings.TicksPerStep;
        public static int BurnLifetimeTicks => Settings.burn * GroundMarkSettings.TicksPerStep;
        public static bool HomeCleaningEnabled => Settings.home;

        sealed class Provider
        {
            internal string id;
            internal Action<Map, HashSet<IntVec3>> collect;
            internal Func<Map, IntVec3, bool> has, clear;
            internal bool failed;

            internal void Disable(Exception error)
            {
                failed = true;
                Log.Warning("[Cinematic Combat Effects] Disabled ground cleaning for " + id + " this session. " + error);
            }
        }

        static readonly List<Provider> providers = new();

        public static bool Register(string id, Action<Map, HashSet<IntVec3>> collect,
            Func<Map, IntVec3, bool> has, Func<Map, IntVec3, bool> clear)
        {
            if (string.IsNullOrWhiteSpace(id) || collect == null || has == null || clear == null) return false;
            id = id.Trim();
            foreach (var provider in providers)
                if (StringComparer.OrdinalIgnoreCase.Equals(provider.id, id)) return false;
            providers.Add(new Provider { id = id, collect = collect, has = has, clear = clear });
            return true;
        }

        // Only the candidate list is cached. Live checks and removal never trust
        // a cached cell. A participant can be the only source of marks on a map.
        sealed class Candidates
        {
            internal readonly HashSet<IntVec3> cells = new(), scratch = new();
            internal int tick, count = -1;
        }

        static readonly ConditionalWeakTable<Map, Candidates> maps = new();
        internal static void Forget(Map map) => maps.Remove(map);

        internal static IEnumerable<IntVec3> Cells(Map map)
        {
            if (!HomeCleaningEnabled || map == null) return Array.Empty<IntVec3>();
            var index = maps.GetValue(map, _ => new Candidates());
            int now = GenTicks.TicksGame;
            if (index.count == providers.Count && (uint)(now - index.tick) < 120) return index.cells;
            index.tick = now;
            index.count = providers.Count;
            index.cells.Clear();
            BlastLayer.Existing(map)?.Collect(map, index.cells);
            foreach (var provider in providers)
            {
                if (provider.failed) continue;
                index.scratch.Clear();
                try
                {
                    provider.collect(map, index.scratch);
                    foreach (var c in index.scratch)
                        if (c.y == 0 && c.InBounds(map) && map.areaManager.Home[c]) index.cells.Add(c);
                }
                catch (Exception error) { provider.Disable(error); }
            }
            index.scratch.Clear();
            return index.cells;
        }

        internal static bool Has(Map map, IntVec3 c)
        {
            if (BlastLayer.Existing(map)?.HasMark(map, c) == true) return true;
            foreach (var provider in providers)
            {
                if (provider.failed) continue;
                try { if (provider.has(map, c)) return true; }
                catch (Exception error) { provider.Disable(error); }
            }
            return false;
        }

        internal static void Clear(Map map, IntVec3 c)
        {
            // Clear every contributor, including overlaps, in a single job.
            BlastLayer.Existing(map)?.ClearMarks(map, c);
            foreach (var provider in providers)
            {
                if (provider.failed) continue;
                try
                {
                    if (provider.has(map, c) && !provider.clear(map, c) && provider.has(map, c))
                        provider.Disable(new InvalidOperationException("A mark remained eligible after a failed removal."));
                }
                catch (Exception error) { provider.Disable(error); }
            }
        }
    }
}
