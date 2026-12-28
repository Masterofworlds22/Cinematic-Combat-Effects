using UnityEngine;
using Verse;

namespace FieldEffects
{
    // Adapted from the Patriot self-destruct by Masterofworlds22 (SEAF Vehicles).
    // Rebuild the entire effect with our masks. No vehicle, fuse, orbital strike or second explosion.
    internal static partial class Paint
    {
        static readonly Color incandescent = new(1f, .87f, .60f);
        static readonly Color cinder = new(.28f, .235f, .215f);

        static void Column(Blast blast, int age, Color sky)
        {
            Vector3 p = blast.center.ToVector3Shifted().WithY(Height);
            int seed = blast.seed;
            float r = blast.radius;
            float t = age * (272f / blast.Duration);
            // The pressure front follows the real radius. Above the donor's 24 cells, use a
            // shorter, broader crown so the column stays legible at the normal camera limit.
            float scale = r <= 24f ? r / 24f : 1f + (r - 24f) * .018f;
            float bloom = 1f - Ease(t / 19f), burn = 1f - Ease((t - 8f) / 65f);
            float rise = Growth(t * .024f), spread = Growth(t * .048f);
            var ambient = Color.Lerp(sky, Color.white, .18f + .82f * burn);
            var soot = (blast.water ? new Color(.42f,.48f,.53f) : cinder) * ambient;
            if (t < 116f)
            {
                if (t < 42f)
                {
                    float front = 2.27f * r * (.06f + .94f * Growth(t * .088f));
                    Sheet(shock, p, front, front * .96f, 0, incandescent, .85f * (1f - Ease((t - 14f) / 28f)));
                    Sheet(glow, p, 4.1f * r, 3.5f * r, 0, incandescent, .68f * bloom);
                    Sheet(glow, p, 3f * r, 1.3f * scale, 0, Color.white, 1.38f * bloom);
                    Sheet(glow, p, 2.5f * r, 2.2f * r, 0, gold, .52f * burn);
                    float heart = (5f + 12f * Growth(t * .20f)) * scale;
                    Sheet(flame, p, heart, heart, seed % 90, Color.white, 1f - Ease((t - 4f) / 35f));
                }
                if (!blast.airborne)
                {
                    var soil = blast.water ? new Color(.65f,.83f,.95f)
                        : blast.hard ? new Color(.50f,.49f,.47f) : new Color(.55f,.44f,.34f);
                    var dust = Color.Lerp(soil * ambient, incandescent, .58f * burn);
                    // An expanding, irregular skirt of entrained dust or spray.
                    for (int i = 0; i < 32; ++i)
                    {
                        int k = unchecked(seed + 97 * i);
                        float u = Unit(k+1), a = t - 3f - 6f * Unit(k+2);
                        if (a < 0) continue;
                        float expansion = Growth(a * .058f);
                        var dir = Dir((i + .42f * Unit(k+3)) * (Tau / 32));
                        var at = p + dir * (r * (.71f + u * .21f) * expansion);
                        float size = (2f + 5f * expansion + .011f * a) * (.68f + .45f * Unit(k+4)) * r / 24f;
                        float density = Ease(a / 9f) * (1f - Ease((a - 19f) / (50f + 34f * u)));
                        Sheet(ash, at, size * 1.24f, size * (blast.water ? .92f : .58f),
                            dir.AngleFlat() + 88f, dust, density * .72f);
                    }
                }
            }

            // Rising turbulent stem, followed by a rolling ring and a smaller cap.
            var lift = new Vector3(t * .017f, 0, 15f * rise + t * .023f) * scale;
            for (int i = 0; i < 11; ++i)
            {
                int k = unchecked(seed + i * 431);
                float f = (i + .4f) / 11f, phase = Unit(k) * Tau + t * .021f;
                float size = (3.8f + 4.7f * Unit(k+1) + f * f * 3f) * spread * scale;
                var at = p + lift * f + Dir(phase) * (1.85f * rise * scale);
                float fade = 1f - Ease((t - 76f - 35f * f) / 139f);
                Sheet(smoke, at, size * (.89f - f * .19f), size * 1.35f, phase * 57f, soot, fade * .92f);
                Sheet(fire, at, size * .72f, size * 1.1f, phase * 57f, incandescent, burn * .74f);
            }
            var top = p + lift;
            for (int i = 0; i < 24; ++i)
            {
                int k = unchecked(seed + 253 * i);
                float u = Unit(k+4), v = Unit(k+7), turn = t * .026f + u * Tau;
                var dir = Dir(i * 2.39996f + .24f * u);
                float belt = i < 16 ? 1f : .43f;
                var roll = dir * (belt * (8.2f + t * .019f + Mathf.Sin(turn) * 1.15f) * spread);
                roll.z = roll.z * .45f + (i < 16 ? 0 : 2.95f) * rise + Mathf.Cos(turn) * 1.35f;
                var at = top + roll * scale;
                float size = (6.6f + 5.6f * v + t * .014f) * spread * scale;
                float fade = 1f - Ease((t - 108f - 27f * u) / (98f + 36f * v));
                var shade = Color.Lerp(soot, new Color(.68f,.615f,.53f) * ambient, Sat(.31f + .033f * roll.z + .4f * u));
                float heat = 1f - Ease((t - 22f - 29f * u) / (39f + 42f * v));
                float spin = 360f * v + t * (u - .5f) * 1.75f;
                Sheet(smoke, at, size * 1.27f, size, spin, shade, fade * .89f);
                Sheet(fire, at, size * 1.13f, size * .93f, spin, Color.white, heat * .86f);
                Sheet(flame, at - Vector3.forward * (1.6f * rise * scale), size * .96f, size * .9f,
                    spin + 25f, Color.white, heat * heat);
            }
            Sheet(glow, top, 38f * spread * scale, 24f * spread * scale, 0, ember, burn * .71f);
            if (t > 104f || blast.airborne) return;
            for (int i = 0; i < 22; ++i)
            {
                int k = unchecked(seed + i * 811);
                float u = Unit(k+1), f = t / (52f + 52f * Unit(k+2));
                if (f >= 1f) continue;
                var range = Dir(i * 2.4f + Unit(k)) * ((5f + 16f * u) * r / 24f);
                var at = p + range * f + Vector3.forward * ((22f + 35f * Unit(k+4)) * f * (1f-f) * scale);
                float size = (.14f + u * .42f) * scale;
                Sheet(blast.water ? grit : slab, at, size, size * 1.34f, t * 7f + i,
                    blast.water ? Color.white : soot, 1f - Ease((f - .78f) * 5f));
                if (!blast.water) Sheet(glow, at, 2f * size, 3f * size, 0, gold, 1.2f * (1f-f));
            }
        }
    }
}
