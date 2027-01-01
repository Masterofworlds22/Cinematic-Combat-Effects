# Cinematic Combat Effects

**Explosions and craters · RimWorld 1.7 · 1.0.0 RC 4**

A frag grenade kicks dirt out from under its fireball. A mortar shell throws a wider ring of dust and debris. A large warhead lifts a column of smoke with a rolling, incandescent crown. When the smoke clears, a dark bowl and a broken rim show where the blast hit.

[Cinematic Combat Effects](https://github.com/Masterofworlds22/Cinematic-Combat-Effects) by **Masterofworlds22** follows the explosion that RimWorld or Combat Extended (CE) creates. Conventional explosives from weapon packs can use the same visuals without per-weapon XML patches. The game and your combat mods remain responsible for ammunition, ballistics, fuses, fragmentation, damage, fires and sound.

This private candidate adds conventional explosions from compatible **SEAF Weapons Lite** builds. Super Destroyer and SEAF Vehicles can also use CCE for the Eagle 500 kg and Patriot Hellbomb clouds. All three integrations are optional.

## What changes in play

| Blast radius | Presentation |
| --- | --- |
| Below 1.3 cells | Compact flash, spray or grit and a short smoke trail |
| 1.3 through 8 cells | Fireball, pressure wave, expanding dust and tumbling debris |
| Over 8 through 50 cells | A wider front, a rising column and a rolling crown, with a bounded cloud height |
| Above 50 cells | Original visuals |

**Craters** are cosmetic overlays. Soil shows a broad disturbance. Hard surfaces get a smaller scar. The artwork leaves terrain, movement cost, fertility and buildings alone. A normal HE mortar can leave RimWorld's own cleanable blast mark under the cosmetic artwork. Antigrain warheads create a real, fillable pit in RimWorld 1.7. Soot blends over its rim and the pit keeps its usual movement penalty. Filling the pit leaves the cosmetic scorch to weather away. Scars last five dry days by default. Rain at an unroofed center accelerates weathering. Replacing the underlying terrain cuts away the changed tiles on the next weather check, within 250 ticks. A ground mark has a maximum radius of 14.45 cells, independent of the damage radius.

Water, thick roofs, open space and elevated CE detonations do not receive ground marks. CE heights over 0.35 count as airborne for presentation. The mod waits four ticks for CE to merge blasts before committing the ground mark. A map retains up to 64 marks. The oldest gives way when the next mark arrives.

## Ground mark settings

Open **Options → Mod settings → Cinematic Combat Effects**. These settings apply across saves.

| Option | Default | Effect |
| --- | --- | --- |
| Blast craters | 5 days | Duration of CCE craters and participating blast marks |
| Burn marks from compatible mods | 5 days | Independent duration for marks such as laser scorching supplied by an integration |
| Allow cleaners to remove ground marks in the Home area | Off | Adds low-priority work for pawns assigned to Cleaning |

Both durations range from a quarter of a day to 30 days, in quarter-day steps. CCE craters hold their full strength for the first fifth of their lifetime, then fade. Shortening the duration can remove existing marks. Lengthening it cannot recover marks already discarded. The burn setting has no effect on vanilla fires, scorch filth or cosmetic craters.

With cleaning enabled, each job clears one Home cell across the participating cosmetic layers. CCE waits 600 ticks after a blast before offering its own tiles. The job takes 60 ticks after the pawn arrives. It respects allowed areas, reservations, fog and fire on the target. The pawn stops if the tile leaves Home or the setting is switched off. Cleaning leaves ordinary filth and fillable craters to RimWorld.

## Install

1. Use RimWorld 1.7 and [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077). [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended) is optional. No expansions, weapon packs, vehicles or Super Destroyer installation are required.
2. Extract the mod folder into the game's local Mods directory. Check that the path ends in `Mods/CinematicCombatEffects/About/About.xml`. For a source build, copy `Build/CinematicCombatEffects` to the same location.
3. Keep any old copy of **Field Effects** outside active mod directories. The package ID remains `mow.fieldeffects` for continuity. Enable **Cinematic Combat Effects** after Harmony and CE. [LoadFolders.xml](Mod/LoadFolders.xml) loads the shared cleaning definitions and selects one assembly automatically. Keep the entire mod folder together.
4. **Disable Better Explosions.** The two mods replace the same blast visuals. The metadata declares `nephlite.advexplosions` incompatible.

### Saves

Start with a backup of your colony. The mod saves the terrain mask, location, age and seed of each ground mark and any marks still in the merge window. Flash and smoke animations are transient. Removing the mod hides its marks. Saving without it discards them from the new save.

**Before removal**, turn off Home cleaning, let time advance until any in-progress or queued ground-cleaning jobs have ended, then make a fresh save. RimWorld can save the custom job and its driver while work is underway.

If you used the 0.1.0 private playtest, first load a copy of the colony with this version enabled and save into a new slot. The legacy reader converts the old map component to optional fields. Removing the original playtest directly can leave an unresolved component name.

### Scope and compatibility

- The mod follows circular `Bomb` and `BombSuper` events using the stock `BlastDry` cell effect. A weapon that bypasses those events, replaces the cell effect or disables visuals can retain its own presentation. EMP, gas, fire-only damage, custom cell lists, rings, cones and hidden origins are excluded.
- Automatic replacement skips recognized Super Destroyer, SEAF Weapons Lite and SEAF Vehicles Patriot events. The Eagle and Hellbomb clouds require a partner that explicitly calls CCE. Older partners keep their existing behavior. The short landing print stays transient.
- The shared effect queue can show 16 simultaneous custom bursts per map, including at most three large columns. Additional blasts keep their native visuals and receive no extra marks while the queue is full. Only one crater texture is built per map per rendered frame.
- This build covers explosions and their aftermath. Bullet contact effects from 0.1.0 are absent. Muzzle flashes and barrel heat are outside this version.
- In CE 17.8, loading a save made during an active explosion can log duplicate and missing `damagedThings` references. The same diagnostics occurred with CCE present and absent. CCE leaves CE's serializer unchanged. For a clean test save, wait until the blasts finish.

## Optional integration for other mods

### SEAF Weapons Lite

Both combat backends expose [FieldEffects.ExplosionsV1](Source/ExplosionsV1.cs) in `FieldEffects.dll`. The first paired Lite build is **0.14.0 RC 5**. Both the local ID `seaf.helldivers2.lite` and the Workshop ID `mow.seafweapons.lite` work. Check the candidate revision or the presence of the method. The in-game version alone cannot distinguish RC 4 and RC 5.

```csharp
public static bool TryPresent(Verse.Explosion explosion);
```

Lite resolves the method once and calls it from the matched native `DamageWorker.ExplosionStart` before the first cell effect. Pass the exact running explosion once. The caller must confirm an armed, conventional impact and rule out interceptions, proximity bursts and expired time fuses. CCE requires a recognized Lite projectile on the visible current map. It also handles CE component explosions that have no weapon field.

- **True** means CCE is covering the burst. It clears the matching `BlastDry` tint and adds one cosmetic crater when the surface and height allow it.
- **False or no method** leaves the stock effects in place. Skip the Lite overlay and leave the stock tint alone. Never create another explosion to retry the call.
- CE wall hits can show a burst without a mark. A native `Filth_BlastMark` request, such as GR‑8 HE, keeps its own visuals and filth. CE merges involving Lite keep native effects because the incoming round can merge before Lite confirms the hit.

The API is specific to the two Lite IDs. Other weapon packs using ordinary circular explosions already use automatic detection. Quasar, Scorcher, Punisher Plasma and utility effects stay with Lite. The handoff never applies damage, calls a second detonation or plays sound.

### Mushroom clouds

Compatible versions of Super Destroyer and SEAF Vehicles can bind [FieldEffects.MushroomCloudsV1](Source/MushroomCloudsV1.cs) in `FieldEffects.dll`. Both assemblies expose these static methods. Resolve the exact signature once after assemblies load. Check the cloud method itself, since RC 2 exposes only the ground mark API.

```csharp
public static void DrawEagle500(Verse.Map map, UnityEngine.Vector3 point,
    int ageTicks, int seed, bool water, bool hard);
public static void DrawHellbomb(Verse.Map map, Verse.IntVec3 cell,
    int ageTicks, int seed, float radius);
```

Call **one** method per event per rendered frame from the map draw callback. Keep the seed and contact point stable. Compute age in game ticks from the saved detonation time, including after a pause or reload.

| Event | Arguments and lifetime | Who handles the rest |
| --- | --- | --- |
| Eagle 500 kg strike | Use the impact X and Z, surface flags and ages 0–225. CCE sets the draw altitude. | Super Destroyer keeps the strike, camera and ground imprint. |
| Patriot self-destruct | Use the centered ground cell, hull seed, 24-cell radius and ages 0–271. The renderer accepts finite radii above zero through 50. | Patriot keeps the fuse and detonation. Super Destroyer can supply one imprint and camera response. Skip its Eagle cloud. |

For the combined Patriot path, check that Super Destroyer exposes `SentryPresentation.EagleCloudsEnabled` and that it returns true before asking it for the imprint. Older Super Destroyer builds can draw their own cloud on that call. Use the stock fallback when the split is unavailable.

These calls draw the flash, rising column, rolling crown and debris. They create no explosion, damage, sound, shake, saved object or ground mark. A hidden origin, an inactive map or an expired age produces no draw. Do not add a second flash or an automatic large-blast effect. If the method is unavailable, the caller should use a single stock flash at detonation and skip the custom cloud.

### Ground marks

The [GroundMarksV1 contract](Source/GroundMarksV1.cs) is identical in both backends. A partner owns its mark rendering, saved marks, rain accounting and fallback. Resolve `FieldEffects.GroundMarksV1` in `FieldEffects.dll` after assemblies load, for example with Harmony's `AccessTools.TypeByName`. Bind the getters once and read their current values as marks age. Avoid a hard assembly reference. Keep the stock fallback available if the API is missing.

```csharp
public static int CraterLifetimeTicks { get; }
public static int BurnLifetimeTicks { get; }
public static bool HomeCleaningEnabled { get; }
public static bool Register(string id,
    Action<Map, HashSet<IntVec3>> collect,
    Func<Map, IntVec3, bool> has,
    Func<Map, IntVec3, bool> clear);
```

The duration range is 15,000 to 1,800,000 ticks with a default of 300,000. Register once with a unique package ID at startup, even when Home cleaning is off. Blank or duplicate IDs and missing callbacks return false. Use static callbacks on the supplied map without retaining it or consuming simulation randomness.

- `collect` adds currently cleanable cosmetic cells to the supplied set. CCE owns Home filtering, deduplication and job scheduling. Do not retain the set. Discovery can lag by up to 120 ticks.
- `has` checks current membership cheaply, including expiry. A stale candidate cannot authorize removal.
- `clear` removes only the provider's eligible cosmetic layers at this one cell. Return true if changed. Never remove gameplay objects or start a second job.

An exception disables that provider's cleaning callbacks for the session and logs a warning. The other layers continue to participate. Registration never submits another explosion or draws another imprint.

## Build from source

Use Python 3.11 or newer and an installed .NET SDK with C# 10 support. Put `python` and `dotnet` on your PATH. The [build script](build.py) uses the Python standard library and local compiler references. It downloads nothing and writes to the ignored `Build` directory.

For a Steam installation on Windows, adjust the library root in this PowerShell example. The game and Workshop may use separate libraries.

```powershell
$steamApps = Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps'
$env:RIMWORLD17 = Join-Path $steamApps 'common\RimWorld'
$workshop = Join-Path $steamApps 'workshop\content\294100'
$env:HARMONY17 = Join-Path $workshop '2009463077\1.7\Assemblies\0Harmony.dll'
$env:CE17 = Join-Path $workshop '2890901044'
python .\build.py
```

The corresponding command-line options are `--game`, `--harmony` and `--ce`. The game directory must contain `Version.txt` and `Assembly-CSharp.dll`. Point Harmony at the DLL and CE at the directory containing `Assemblies/CombatExtended.dll`.

| Command | Result |
| --- | --- |
| `python build.py` | Both backends, shared job definitions, metadata, three license texts and source notices under `Build/CinematicCombatEffects/` |
| `python build.py --backend Vanilla` | Vanilla DLL under `Build/Vanilla/` without CE |
| `python build.py --backend CE` | CE DLL under `Build/CE/` |
| `python build.py --verify` | Verify source, metadata, notices, compiler, dependency and DLL hashes against [build-info.json](build-info.json) |
| `python build.py --package` | Verify both backends and reproduce the recorded ZIP under `Build/` |

The reference build uses RimWorld 1.7.5041 rev1065, CE 17.8.0.0, Harmony for 1.7, and .NET SDK 6.0.202. The ordered game references and SHA-256 digests identify the exact local inputs. Development builds may use another compatible SDK via `--sdk`. After a source change, use the ordinary build until the new version has its own reviewed record.

The [private packaging manifest](Workshop/manifest.json) identifies the base player archive and the three menu files used for the artwork edition. The short [menu description](Workshop/About.xml) replaces the detailed in-game text. The two original PNG files stay outside this source repository. Both editions use identical combat assemblies and definitions. Install only one.

## Source and credits

| Area | Code |
| --- | --- |
| Detection, ownership, merge and cell tint | [Hooks.cs](Source/Hooks.cs) |
| Per-map queue and camera visibility | [BlastLayer.cs](Source/BlastLayer.cs) |
| Procedural masks and regular blasts | [Paint.cs](Source/Paint.cs) |
| Large pressure fronts and columns | [Column.cs](Source/Column.cs) |
| Lite explosion handoff | [ExplosionsV1.cs](Source/ExplosionsV1.cs) |
| Partner clouds | [MushroomCloudsV1.cs](Source/MushroomCloudsV1.cs), [Eagle500.cs](Source/Eagle500.cs) and [Hellbomb.cs](Source/Hellbomb.cs) |
| Weathering, persistence and migration | [Ground.cs](Source/Ground.cs) and [Crater.cs](Source/Crater.cs) |
| Player settings and optional integration | [Settings.cs](Source/Settings.cs) and [GroundMarksV1.cs](Source/GroundMarksV1.cs) |
| Home cleaning | [Cleaning.cs](Source/Cleaning.cs) and [definitions](Mod/Common/Defs/Cleaning.xml) |

Includes original work from [Super Destroyer](https://github.com/Masterofworlds22/Super-Destroyer) and [SEAF Vehicles](https://github.com/Masterofworlds22/SEAF-Vehicles) by **Masterofworlds22**. The Eagle and autocannon effects informed the smaller blasts and craters. The Patriot self-destruct supplied the large-blast choreography.

[Cinematic Combat Effects](https://github.com/Masterofworlds22/Cinematic-Combat-Effects) by **Masterofworlds22** uses [CC BY-NC-ND 4.0 with additional permissions](LICENSE) for the original material covered by the license. You can share it unchanged for noncommercial purposes with credit and the required notices.

You can publish free translations, compatibility patches and original add-ons that require this mod. Freely accessible monetized gameplay videos, livestreams and voluntary tips are welcome. Paid copies, paywalls and paid early access are outside these permissions. See [third-party notices](THIRD_PARTY_NOTICES.md) for separate rights and credits. The [Super Destroyer](LICENSES/Super-Destroyer.txt) and [SEAF Vehicles](LICENSES/SEAF-Vehicles.txt) terms accompany their contributions.

## Unofficial community mod

> Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
