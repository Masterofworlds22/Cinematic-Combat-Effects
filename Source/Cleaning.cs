using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace FieldEffects
{
    public sealed class WorkGiver_CleanGroundMark : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;
        public override bool ShouldSkip(Pawn pawn, bool forced = false) => !GroundMarksV1.HomeCleaningEnabled;
        public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn) => GroundMarksV1.Cells(pawn.Map);

        internal static bool Eligible(Pawn pawn, IntVec3 c)
        {
            if (!GroundMarksV1.HomeCleaningEnabled || !pawn.Spawned) return false;
            var map = pawn.Map;
            return c.y == 0 && c.InBounds(map) && map.areaManager.Home[c] && !c.Fogged(map)
                && c.InAllowedArea(pawn) && !c.IsForbidden(pawn) && !c.ContainsStaticFire(map)
                && GroundMarksV1.Has(map, c);
        }

        public override bool HasJobOnCell(Pawn pawn, IntVec3 c, bool forced = false)
            => Eligible(pawn, c) && pawn.CanReserve(c);

        public override Job JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
        {
            if (!Eligible(pawn, cell) || !pawn.CanReserveAndReach(cell, PathEndMode, MaxPathDanger(pawn))) return null;
            return JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("CCE_CleanGroundMark"), cell);
        }
    }

    public sealed class JobDriver_CleanGroundMark : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
            => pawn.Reserve(job.targetA, job, errorOnFailed: errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => !WorkGiver_CleanGroundMark.Eligible(pawn, job.targetA.Cell));
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(60, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A)
                .FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Do(() =>
            {
                var c = job.targetA.Cell;
                if (WorkGiver_CleanGroundMark.Eligible(pawn, c)) GroundMarksV1.Clear(pawn.Map, c);
            });
        }
    }
}
