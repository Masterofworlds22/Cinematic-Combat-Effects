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

namespace FieldEffects
{
    // Observe the actual explosion even for damage workers that override ExplosionStart.
    // No prefix cancels gameplay or modifies the arguments of the original method.
    [StaticConstructorOnStartup]
    internal static class Hooks
    {
        // A foreign def or a changed map must never prevent native impact or explosion damage.
        static bool disabled;
        static void StopObserving(Exception ex)
        {
            if (disabled) return;
            disabled = true;
            Log.Warning("[Field Effects] Visual observers disabled for this session. Native effects retained. " + ex);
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
                Observe(typeof(Explosion), nameof(Explosion.StartExplosion), nameof(Started));
                Observe(typeof(Bullet), "Impact", nameof(AfterHit), nameof(BeforeHit));
#if FIELD_CE
                Observe(typeof(ExplosionCE), nameof(ExplosionCE.StartExplosionCE), nameof(Started));
                Observe(typeof(ExplosionCE), nameof(ExplosionCE.MergeWith), nameof(Merged), nameof(Merging));
                Observe(typeof(ProjectileCE), "CheckIntercept", nameof(Intercept));
                Observe(typeof(BulletCE), nameof(BulletCE.Impact), nameof(AfterHit), nameof(BeforeCE));
                Log.Message("[Field Effects] 0.1.0 test active with Combat Extended");
#else
                Log.Message("[Field Effects] 0.1.0 test active without Combat Extended");
#endif
            }
            catch (Exception ex)
            {
                h.UnpatchAll(h.Id);
                Log.Error("[Field Effects] Observers disabled on incompatible game build. " + ex);
                return;
            }
            try
            {
                h.Patch(AccessTools.DeclaredMethod(typeof(DamageWorker),nameof(DamageWorker.ExplosionAffectCell)),
                    transpiler:new HarmonyMethod(typeof(Hooks),nameof(TintCells)) { priority=Priority.Last });
            }
            catch (Exception ex) { Log.Warning("[Field Effects] Keeping original explosion tiles. " + ex); }
        }

        // Preserve the stock fleck creation, random rotation and ambient dust calls. Only the
        // per-instance tint of an orange BlastDry square inside our own active plume changes.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static Color Tint(Color native, Explosion e, IntVec3 cell)
        {
            if (disabled) return native;
            try
            {
                if (e?.damType?.explosionCellFleck?.defName != "BlastDry" || !e.Spawned ||
                    e.Map!=Find.CurrentMap || !e.doVisualEffects || !cell.InBounds(e.Map) || cell.Fogged(e.Map)) return native;
                return e.Map.GetComponent<FieldMap>()?.Covers(e)==true ? Color.clear : native;
            }
            catch (Exception ex) { StopObserving(ex); return native; }
        }

        static IEnumerable<CodeInstruction> TintCells(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var emit = AccessTools.DeclaredMethod(typeof(FleckMaker),nameof(FleckMaker.ThrowExplosionCell),
                new[] {typeof(IntVec3),typeof(Map),typeof(FleckDef),typeof(Color)});
            if (emit==null) return code;
            int i=code.FindIndex(x=>x.Calls(emit));
            if (i<0 || code.FindLastIndex(x=>x.Calls(emit))!=i || code[i].labels.Count!=0 || code[i].blocks.Count!=0)
                return code;
            code.Insert(i,new CodeInstruction(OpCodes.Ldarg_1));
            code.Insert(i+1,new CodeInstruction(OpCodes.Ldarg_2));
            code.Insert(i+2,CodeInstruction.Call(typeof(Hooks),nameof(Tint)));
            return code;
        }

        internal static bool Owned(ThingDef def)
        {
            string id = def?.modContentPack?.PackageIdPlayerFacing;
            return "mow.superdestroyer".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "superdestroyer.prototype".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "mow.seafweapons.lite".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "seaf.helldivers2.lite".Equals(id, StringComparison.OrdinalIgnoreCase)
                || "mow.seafvehicles.patriot".Equals(id, StringComparison.OrdinalIgnoreCase);
        }

        static bool Owned(Explosion e) => Owned(e.weapon) || Owned(e.projectile) || Owned(e.instigator?.def);

        static void Started(Explosion __instance, bool __runOriginal)
        {
            if (disabled || !__runOriginal) return;
            try { Record(__instance); }
            catch (Exception ex) { StopObserving(ex); }
        }
        static void Record(Explosion e)
        {
            if (!e.Spawned || !e.doVisualEffects || e.damType == null || Owned(e) ||
                (e.damType != DamageDefOf.Bomb && e.damType.defName != "BombSuper") ||
                !float.IsFinite(e.radius) || e.radius <= 0f || e.excludeRadius > 0f ||
                e.overrideCells != null || e.affectedAngle.HasValue) return;
            float height = 0;
#if FIELD_CE
            if (e is ExplosionCE ce)
            {
                if (ce.toBeMerged || !float.IsFinite(ce.height)) return;
                height = ce.height;
            }
#endif
            if (e.Position.InBounds(e.Map) && !e.Position.Fogged(e.Map))
                e.Map.GetComponent<FieldMap>()?.Register(e, height);
        }

        static void BeforeHit(Bullet __instance, Thing __0, bool __1, Vector3 ___origin, out Hit __state)
        {
            var p = __instance;
            __state = default;
            if (disabled || __1) return;
            try
            {
                if (!Eligible(p, p.EquipmentDef, p.Launcher)) return;
                var pos = p.ExactPosition;
                __state = Hit.Capture(p, pos, pos - ___origin, __0);
            }
            catch (Exception ex) { StopObserving(ex); }
        }
        static bool Eligible(Thing p, ThingDef equipment, Thing shooter)
        {
            // Secondary CE fragments identify themselves as their equipment.
            var shot = p.def.projectile;
            return p.Spawned && p.Map == Find.CurrentMap && equipment != null && equipment.projectile == null
                && shot != null && shot.explosionRadius <= 0 && !shot.flyOverhead &&
                shot.damageDef == DamageDefOf.Bullet && !Owned(equipment) && !Owned(p.def) && !Owned(shooter?.def);
        }
        static void AfterHit(Hit __state, bool __runOriginal)
        {
            if (__runOriginal) __state.owner?.RegisterHit(__state);
        }

#if FIELD_CE
        static readonly ConditionalWeakTable<ProjectileCE, object> intercepted = new();
        static readonly object sentinel = new();
        static void Intercept(ProjectileCE __instance, bool __result)
        {
            if (!disabled && __result) intercepted.GetValue(__instance, _ => sentinel);
        }
        static void BeforeCE(BulletCE __instance, Thing __0, out Hit __state)
        {
            var p = __instance;
            __state = default;
            if (disabled) return;
            try
            {
                if (!Eligible(p, p.equipmentDef, p.launcher) || intercepted.TryGetValue(p, out _)) return;
                var pos = p.ExactPosition;
                __state = Hit.Capture(p, pos, pos - new Vector3(p.origin.x, 0, p.origin.y), __0);
            }
            catch (Exception ex) { StopObserving(ex); }
        }
        // CE can replace an instigator during MergeWith. Snapshot ownership before that mutation.
        static void Merging(ExplosionCE __instance, ExplosionCE __0, out bool __state)
            => __state=Owned(__instance) || (__0!=null && Owned(__0));
        static void Merged(ExplosionCE __1, ExplosionCE __2, bool __result, bool __state)
        {
            if (disabled || !__result || __1?.Map == null || __2 == null) return;
            try { __1.Map.GetComponent<FieldMap>()?.Merge(__1, __2, __state || Owned(__1) || Owned(__2)); }
            catch (Exception ex) { StopObserving(ex); }
        }
#endif
    }

    internal enum Surface { Soil, Hard, Water, Metal, Wood }

    internal struct Hit
    {
        internal FieldMap owner;
        internal Vector3 point, forward;
        internal Surface surface;
        internal int projectile, tick;
        internal static Surface Ground(TerrainDef t) => t.IsWater ? Surface.Water :
            t.IsFloor || t.IsIce || t.IsRock || t.IsRoad ? Surface.Hard : Surface.Soil;

        // Snapshot before damage can destroy a wall or a shield. Bias the fan back out of the struck face.
        internal static Hit Capture(Thing projectile, Vector3 p, Vector3 direction, Thing target)
        {
            Map map = projectile.Map;
            if (!float.IsFinite(p.x) || !float.IsFinite(p.z) || !float.IsFinite(direction.x) ||
                !float.IsFinite(direction.z) || target is Pawn || target is Corpse) return default;
            Vector3 ray = direction.Yto0().normalized;
            if (ray.sqrMagnitude < .1f) ray = Vector3.forward;
            Surface surface;
            if (target != null)
            {
                if (target.TryGetComp<CompProjectileInterceptor>() != null ||
                    target.TryGetComp<CompShield>()?.ShieldState == ShieldState.Active) return default;
                var rect = target.OccupiedRect();
                p.x = Mathf.Clamp(p.x,rect.minX+.01f,rect.maxX+.99f);
                p.z = Mathf.Clamp(p.z,rect.minZ+.01f,rect.maxZ+.99f);
                if (target is Building && target.def.Fillage == FillCategory.Full)
                {
                    if (Mathf.Abs(ray.x) > Mathf.Abs(ray.z)) p.x = ray.x > 0 ? rect.minX+.01f : rect.maxX+.99f;
                    else p.z = ray.z > 0 ? rect.minZ+.01f : rect.maxZ+.99f;
                    ray = -ray;
                }
                ThingDef material = target.Stuff ?? target.def;
                if (material?.stuffProps == null && target.def.costList?.Count > 0) material = target.def.costList[0].thingDef;
                var cats = material?.stuffProps?.categories;
                surface = target is Plant || cats?.Contains(StuffCategoryDefOf.Woody) == true ? Surface.Wood :
                    cats?.Contains(StuffCategoryDefOf.Metallic) == true ? Surface.Metal : Surface.Hard;
            }
            else surface = Surface.Soil;
            IntVec3 c = p.ToIntVec3();
            if (!c.InBounds(map) || c.Fogged(map) || c.GetRoof(map)?.isThickRoof == true) return default;
            TerrainDef t = c.GetTerrain(map);
            if (t == null || t == TerrainDefOf.Space) return default;
            return new Hit { owner=map.GetComponent<FieldMap>(), point=p.WithY(Paint.Height), forward=ray,
                surface=target==null ? Ground(t) : surface, projectile=projectile.thingIDNumber, tick=GenTicks.TicksGame };
        }
    }
}
