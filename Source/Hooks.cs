using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
#if FIELD_CE
using CombatExtended;
#endif

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.0.0-rc.2")]

namespace FieldEffects
{
    [StaticConstructorOnStartup]
    internal static class Hooks
    {
        const string Tag = "[Cinematic Combat Effects] ";
        static bool disabled, tintInstalled;

        static void StopObserving(Exception ex)
        {
            if (disabled) return;
            disabled = true;
            Log.Warning(Tag + "Visual observers disabled for this session. Native effects retained. " + ex);
        }

        static Hooks()
        {
            var h = new Harmony("mow.fieldeffects");
            void Observe(Type type, string name, string after, string before = null)
            {
                var target = AccessTools.DeclaredMethod(type, name) ?? throw new MissingMethodException(type.FullName, name);
                h.Patch(target, before == null ? null : new HarmonyMethod(typeof(Hooks), before),
                    new HarmonyMethod(typeof(Hooks), after) { priority = Priority.Last });
            }
            try
            {
                // Warm the small reusable masks on the main thread before the first firefight.
                Paint.Prepare();
                h.Patch(AccessTools.DeclaredMethod(typeof(DamageWorker), nameof(DamageWorker.ExplosionAffectCell)),
                    transpiler: new HarmonyMethod(typeof(Hooks), nameof(TintCells)) { priority = Priority.Last });
                if (!tintInstalled) throw new InvalidOperationException("Unrecognized explosion fleck call.");
                Observe(typeof(MapComponentUtility), nameof(MapComponentUtility.MapComponentOnDraw), nameof(Draw));
                Observe(typeof(MapComponentUtility), nameof(MapComponentUtility.MapComponentTick), nameof(Tick));
                Observe(typeof(Map), nameof(Map.ExposeData), nameof(SaveData));
                Observe(typeof(Map), nameof(Map.Dispose), nameof(Removed));
                Observe(typeof(Explosion), nameof(Explosion.StartExplosion), nameof(Started));
#if FIELD_CE
                Observe(typeof(ExplosionCE), nameof(ExplosionCE.StartExplosionCE), nameof(Started));
                Observe(typeof(ExplosionCE), nameof(ExplosionCE.MergeWith), nameof(Merged), nameof(Merging));
                Log.Message(Tag + "1.0.0 RC 2 active with Combat Extended");
#else
                Log.Message(Tag + "1.0.0 RC 2 active without Combat Extended");
#endif
            }
            catch (Exception ex)
            {
                disabled = true;
                h.UnpatchAll(h.Id);
                Log.Error(Tag + "Observers disabled on incompatible game build. " + ex);
            }
        }

        static void Tick(Map __0)
        {
            if (disabled) return;
            try { BlastLayer.Existing(__0)?.Tick(__0); }
            catch (Exception ex) { StopObserving(ex); }
        }

        static void SaveData(Map __instance)
        {
            try { BlastLayer.For(__instance).ExposeData(__instance); }
            catch (Exception ex) { StopObserving(ex); }
        }

        static void Removed(Map __instance)
        {
            try { BlastLayer.Release(__instance); }
            catch (Exception ex) { StopObserving(ex); }
        }

        static void Draw(Map __0, bool __runOriginal)
        {
            if (disabled || !__runOriginal || __0 != Find.CurrentMap || Find.CameraDriver == null) return;
            try { BlastLayer.Existing(__0)?.Draw(__0); }
            catch (Exception ex) { StopObserving(ex); }
        }

        // Keep the fleck call, vanilla RNG sequence, ambient dust, flash and damage path intact.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static Color Tint(Color native, Explosion e, IntVec3 cell)
        {
            if (disabled) return native;
            try
            {
                if (e?.damType?.explosionCellFleck?.defName != "BlastDry" || !e.Spawned ||
                    e.Map != Find.CurrentMap || !e.doVisualEffects || !cell.InBounds(e.Map) || cell.Fogged(e.Map) ||
                    e.Position.Fogged(e.Map)) return native;
                return BlastLayer.Existing(e.Map)?.Covers(e) == true ? Color.clear : native;
            }
            catch (Exception ex) { StopObserving(ex); return native; }
        }

        static IEnumerable<CodeInstruction> TintCells(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var emit = AccessTools.DeclaredMethod(typeof(FleckMaker), nameof(FleckMaker.ThrowExplosionCell),
                new[] { typeof(IntVec3), typeof(Map), typeof(FleckDef), typeof(Color) });
            tintInstalled = false;
            if (emit == null) return code;
            int i = code.FindIndex(x => x.Calls(emit));
            if (i < 0 || code.FindLastIndex(x => x.Calls(emit)) != i || code[i].labels.Count != 0 || code[i].blocks.Count != 0)
                return code;
            code.Insert(i, new CodeInstruction(OpCodes.Ldarg_1));
            code.Insert(i+1, new CodeInstruction(OpCodes.Ldarg_2));
            code.Insert(i+2, CodeInstruction.Call(typeof(Hooks), nameof(Tint)));
            tintInstalled = true;
            return code;
        }

        static bool Owned(ThingDef def)
        {
            string id = def?.modContentPack?.PackageIdPlayerFacing;
            return "mow.superdestroyer".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "superdestroyer.prototype".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "mow.seafweapons.lite".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "seaf.helldivers2.lite".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "mow.seafvehicles.patriot".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "seaf.vehicles.patriot".Equals(id, StringComparison.OrdinalIgnoreCase);
        }

        // A foreign effect that replaces the stock fleck retains the entire blast.
        static bool Eligible(Explosion e)
        {
            if (e == null || !e.Spawned || !e.doVisualEffects || e.damType?.explosionCellFleck?.defName != "BlastDry" ||
                e.damType.explosionCellMote != null ||
                (e.damType != DamageDefOf.Bomb && e.damType.defName != "BombSuper") ||
                !float.IsFinite(e.radius) || e.radius <= 0f || e.radius > Blast.MaxRadius ||
                e.excludeRadius > 0f || e.overrideCells != null || e.affectedAngle.HasValue ||
                Owned(e.weapon) || Owned(e.projectile) || Owned(e.instigator?.def)) return false;
#if FIELD_CE
            if (e is ExplosionCE ce && (ce.toBeMerged || !float.IsFinite(ce.height) || suppressed.TryGetValue(ce, out _)))
                return false;
#endif
            return e.Position.InBounds(e.Map) && !e.Position.Fogged(e.Map);
        }

        static void Started(Explosion __instance, bool __runOriginal)
        {
            if (disabled || !tintInstalled || !__runOriginal) return;
            try
            {
                if (Eligible(__instance)) BlastLayer.For(__instance.Map).Register(__instance);
            }
            catch (Exception ex) { StopObserving(ex); }
        }

#if FIELD_CE
        // CE may change the instigator or restart the survivor. Preserve a veto from either input.
        static readonly ConditionalWeakTable<ExplosionCE, object> suppressed = new();
        static void Merging(ExplosionCE __instance, ExplosionCE __0, out bool __state)
        {
            __state = false;
            if (disabled) return;
            try { __state = Eligible(__instance) && Eligible(__0); }
            catch (Exception ex) { StopObserving(ex); }
        }

        static void Merged(ExplosionCE __1, ExplosionCE __2, bool __result, bool __state)
        {
            if (disabled || !__result || __1?.Map == null || __2 == null) return;
            try
            {
                var layer = BlastLayer.Existing(__1.Map);
                bool show = __state && Eligible(__1);
                if (!show) suppressed.GetOrCreateValue(__1);
                layer?.Merge(__1, __2, show);
            }
            catch (Exception ex) { StopObserving(ex); }
        }
#endif
    }
}
