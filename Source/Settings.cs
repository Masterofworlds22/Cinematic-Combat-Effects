using System;
using UnityEngine;
using Verse;

namespace FieldEffects
{
    public sealed class GroundMarkSettings : ModSettings
    {
        internal const int TicksPerStep = 15000, Default = 20, Max = 120;
        internal int crater = Default, burn = Default;
        internal bool home;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref crater, "craterQuarterDays", Default);
            Scribe_Values.Look(ref burn, "burnQuarterDays", Default);
            Scribe_Values.Look(ref home, "cleanHomeMarks", false);
            crater = Math.Clamp(crater, 1, Max);
            burn = Math.Clamp(burn, 1, Max);
        }

        static int Duration(Listing_Standard list, string label, int value)
        {
            list.LabelDouble(label, (value * .25f).ToString("0.##") + (value == 4 ? " day" : " days"));
            return Mathf.RoundToInt(list.Slider(value, 1, Max));
        }

        internal void Draw(Rect area)
        {
            var list = new Listing_Standard();
            list.Begin(area);
            list.Label("Ground marks");
            list.GapLine();
            crater = Duration(list, "Blast craters", crater);
            burn = Duration(list, "Burn marks from compatible mods", burn);
            list.Gap();
            list.Label("Dry days until marks disappear. Changes apply to existing marks too. Rain can fade outdoor marks faster.");
            list.Gap();
            list.CheckboxLabeled("Allow cleaners to remove ground marks in the Home area", ref home);
            list.Label("Pawns assigned to Cleaning can clear cosmetic marks one cell at a time. Physical craters still need to be filled.");
            list.Gap();
            if (list.ButtonText("Restore defaults", widthPct: .45f))
            {
                crater = burn = Default;
                home = false;
            }
            list.End();
        }
    }

    public sealed class CinematicCombatEffectsMod : Mod
    {
        internal static GroundMarkSettings Settings { get; private set; } = new();
        public CinematicCombatEffectsMod(ModContentPack content) : base(content)
            => Settings = GetSettings<GroundMarkSettings>();
        public override string SettingsCategory() => "Cinematic Combat Effects";
        public override void DoSettingsWindowContents(Rect inRect) => Settings.Draw(inRect);
    }
}
