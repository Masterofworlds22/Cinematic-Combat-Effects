# Changelog

## 1.0.0 RC 4 · SEAF Weapons Lite and startup materials

- Updated the license to [CC BY-NC-ND 4.0 with additional permissions](LICENSE) on 1 January 2027. The game files are unchanged.
- Added a direct, optional explosion handoff for SEAF Weapons Lite 0.14.0 RC 5 on vanilla combat and Combat Extended. Both package IDs retain their automatic exclusions, so older Lite builds continue to draw their own effects.
- A confirmed conventional detonation can use one CCE burst and, where appropriate, one cosmetic crater. Elevated CE wall hits can show a burst without a crater. The GR‑8 HE's native blast mark, aerial fuse effects, shield interceptions, utilities, Quasar and plasma effects retain their own presentation.
- Both the main renderer and its cloud renderer now declare their material initialization to RimWorld. Shared materials initialize once on the main thread, whichever renderer runs first. The change removes the developer warning without changing the cloud artwork.
- Confirmed an existing CE 17.8 save diagnostic with five active explosions both with and without CCE. The pending cosmetic mark loaded and settled once.

## 1.0.0 RC 3 · Eagle and Hellbomb clouds

- Added the optional `FieldEffects.MushroomCloudsV1` draw calls for vanilla combat and Combat Extended. The Eagle 500 kg strike uses its 226-tick sequence. The Patriot Hellbomb uses its own 272-tick flash, pressure front, stem, crown and ejecta.
- Each event uses one cloud. The caller keeps its detonation clock, gameplay and sound. Super Destroyer can still provide the ground mark and camera response for a Patriot detonation.
- Kept the existing automatic effect exclusions, generic large-blast appearance, crater and burn settings, cleaning jobs and save format. Older partner versions continue to use their own fallback behavior.

## 1.0.0 RC 2 · Shared ground marks

- Added independent crater and burn durations from 0.25 to 30 dry days. Both default to five days. Existing marks retain their age and rain history.
- Added optional Home area cleaning for cosmetic marks. It starts off. Each job cleans a single cell while leaving gameplay craters and regular filth in place.
- Added the optional `FieldEffects.GroundMarksV1` integration for both combat backends. Participating mods keep their own rendering and saved data. The original blast exclusions remain in place.
- Added shared job definitions to the mod folder. Keep the entire folder together when updating.

## 1.0.0-rc.1 Workshop packaging

- Added the Workshop icon, preview and shorter menu text. Both RC 1 assemblies and all credits remain in the package.

## 1.0.0 RC 1 · Explosions and craters

- Changed the in-game name from Field Effects to Cinematic Combat Effects. Retained the package ID and automatic CE selection.
- Focused this build on explosions and their ground marks. Removed ordinary bullet observers, projectile interception hooks and contact rendering.
- Adapted the 24-cell Patriot self-destruct's procedural column for circular blasts above eight cells, up to and including 50 cells. Retained the original effects on the Patriot itself.
- Scaled the ground overlay for heavy explosions with a 14.45-cell cap. Blended soot over the fillable antigrain pit. Kept terrain clipping, partial resurfacing, rain and five-day expiry.
- Moved crater data to optional map fields. Added a load-only reader for both settled and pending marks from the original private playtest.
- Bounded concurrent effects and preserved native visuals for overflow, unsupported shapes and replaced cell visuals. Declared Better Explosions incompatible.
- Added reproducible ZIP assembly with licenses and source credits.

## 0.1.0 · First playtest

The first build was tested under the name **Field Effects** on RimWorld 1.7.5041 rev1065. The 0.1.0 source import retained the original mod metadata and save identifiers.

- Added compact and large blast effects for conventional circular explosions, with different responses to water, hard surfaces and elevated detonations.
- Added cosmetic craters that survive saving, weather over time and clear as tiles are resurfaced.
- Added bullet impacts for metal, wood, rock, soil and water.
- Added automatic Combat Extended selection and handling for intercepted projectiles, merged explosions and fragmentation.
- Preserved pending ground marks across a save during the merge window and captured ownership before a merge can change the instigator.

### Known limitations

Unusual projectile implementations can bypass the observed game methods. Muzzle effects, barrel heat and direct pawn impact effects are outside this playtest.

Combat Extended 17.8.0.0 logged duplicate and missing `damagedThings` references when loading a game saved during an active CE explosion. A control with this mod absent reproduced both diagnostics. In the tested scenario they did not appear after the explosion finished. This project does not modify CE serialization.
