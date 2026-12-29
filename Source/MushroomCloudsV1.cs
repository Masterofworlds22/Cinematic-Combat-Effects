using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace FieldEffects
{
    // Optional, stateless draw calls. Each caller retains its saved clock and
    // submits exactly one profile per visible frame, including after a reload.
    public static class MushroomCloudsV1
    {
        static bool Visible(Map map, IntVec3 cell, int margin)
        {
            return map != null && Paint.CloudReady && map == Find.CurrentMap && WorldRendererUtility.DrawingMap
                && Find.CameraDriver != null && cell.y == 0 && cell.InBounds(map)
                && Find.CameraDriver.CurrentViewRect.ExpandedBy(margin).Contains(cell) && !cell.Fogged(map);
        }

        public static void DrawHellbomb(Map map, IntVec3 cell, int ageTicks, int seed, float radius)
        {
            if ((uint)ageTicks >= 272 || !float.IsFinite(radius) || radius <= 0 || radius > Blast.MaxRadius
                || !Visible(map, cell, 36)) return;
            try { Paint.Cloud.Hellbomb(cell.ToVector3Shifted(), ageTicks, seed, radius); }
            finally { Paint.Flush(); }
        }

        public static void DrawEagle500(Map map, Vector3 point, int ageTicks, int seed, bool water, bool hard)
        {
            if ((uint)ageTicks >= 226 || !float.IsFinite(point.x) || !float.IsFinite(point.z)
                || point.x < 0 || point.z < 0 || map == null || point.x >= map.Size.x || point.z >= map.Size.z
                || !Visible(map, point.Yto0().ToIntVec3(), 22)) return;
            try { Paint.Cloud.Eagle500(point, ageTicks, seed, Paint.Ambient(map), water, hard); }
            finally { Paint.Flush(); }
        }
    }

    internal static partial class Paint
    {
        internal static bool CloudReady => glow != null;

        // These partner effects originally draw at the signal layer. Share the
        // procedural textures while leaving ordinary blast materials untouched.
        [StaticConstructorOnStartup]
        internal static partial class Cloud
        {
            static readonly Material ash, smoke, fire, flame, shock, slab, glow;
            static float Altitude => AltitudeLayer.FogOfWar.AltitudeFor() + .01f;

            static Cloud()
            {
                int queue = Mathf.Max(3180, (MatBases.FogOfWar?.renderQueue ?? 3175) + 1);
                Material Signal(Material source, int offset) => new Material(source) { renderQueue = queue + offset };
                ash = Signal(Paint.ash, 0);
                smoke = Signal(Paint.smoke, 1);
                fire = Signal(Paint.fire, 2);
                flame = Signal(Paint.flame, 3);
                shock = Signal(Paint.shock, 4);
                slab = Signal(Paint.slab, 6);
                glow = Signal(Paint.glow, 7);
            }

            static void Sheet(Material material, Vector3 p, float w, float h, float angle, Color color, float alpha)
            {
                if (alpha < .008f || w < .01f || h < .01f) return;
                Submit(material, glow, p, w, h, angle, color, alpha);
            }

            static void Stamp(Material material, Vector3 p, float w, float h, float angle, Color color, float alpha)
            {
                if (alpha < .008f || w <= .003f || h <= .003f) return;
                Submit(material, glow, p, w, h, angle, color, alpha);
            }
        }
    }
}
