using System;
using System.Runtime.CompilerServices;
using Verse;

namespace FieldEffects
{
    // Lite calls this synchronously from the matched DamageWorker.ExplosionStart
    // after ruling out utilities, interceptions, proximity and timed airbursts.
    public static class ExplosionsV1
    {
        // A later retry must not reset a crater deadline or revive a declined or expired burst.
        static readonly ConditionalWeakTable<Explosion, object> offered = new();
        static readonly object token = new();

        public static bool TryPresent(Explosion explosion)
        {
            try
            {
                if (!Hooks.CanPresentLite(explosion)) return false;
                var layer = BlastLayer.For(explosion.Map);
                if (!offered.TryGetValue(explosion, out _))
                {
                    offered.Add(explosion, token);
                    layer.Offer(explosion);
                }
                return layer.Covers(explosion);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[Cinematic Combat Effects] Keeping native Lite blast visuals. " + ex, 214452628);
                return false;
            }
        }
    }
}
