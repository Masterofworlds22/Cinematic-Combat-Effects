# Cinematic Combat Effects

**Explosions and craters · RimWorld 1.7 · 1.0.0 RC 1**

A frag grenade kicks dirt out from under its fireball. A mortar shell throws a wider ring of dust and debris. A large warhead lifts a column of smoke with a rolling, incandescent crown. When the smoke clears, a dark bowl and a broken rim show where the blast hit.

[Cinematic Combat Effects](https://github.com/Masterofworlds22/Cinematic-Combat-Effects) by **Masterofworlds22** follows the explosion that RimWorld or Combat Extended (CE) creates. Conventional explosives from weapon packs can use the same visuals without per-weapon XML patches. The game and your combat mods remain responsible for ammunition, ballistics, fuses, fragmentation, damage, fires and sound.

## Workshop build 1.0.0-rc.1

The public build keeps the package ID `mow.fieldeffects`, both compiled backends, the load rules and the full license bundle. Replace `About/About.xml` with `Workshop/About.xml` for the short menu text. Include the original project credits in the listing.

[Workshop inputs and hashes](Workshop/manifest.json) identify the player ZIP and the changed files, including the external native icon and preview. The artwork is distributed separately.

## What changes in play

| Blast radius | Presentation |
| --- | --- |
| Below 1.3 cells | Compact flash, spray or grit and a short smoke trail |
| 1.3 through 8 cells | Fireball, pressure wave, expanding dust and tumbling debris |
| Over 8 through 50 cells | A wider front, a rising column and a rolling crown, with a bounded cloud height |
| Above 50 cells | Original visuals |

**Craters** are cosmetic overlays. Soil shows a broad disturbance. Hard surfaces get a smaller scar. The artwork leaves terrain, movement cost, fertility and buildings alone. A normal HE mortar can also leave a cleanable blast mark. Antigrain warheads create a real, fillable pit in RimWorld 1.7. Soot blends over its rim and the pit keeps its usual movement penalty. Filling the pit leaves the cosmetic scorch to weather away. Scars last up to five in-game days. Rain at an unroofed center accelerates weathering. Replacing the underlying terrain cuts away the changed tiles on the next weather check, within 250 ticks. A ground mark has a maximum radius of 14.45 cells, independent of the damage radius.

Water, thick roofs, open space and elevated CE detonations do not receive ground marks. CE heights over 0.35 count as airborne for presentation. The mod waits four ticks for CE to merge blasts before committing the ground mark. A map retains up to 64 marks. The oldest gives way when the next mark arrives.

## Install

1. Use RimWorld 1.7 and [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077). [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended) is optional. No expansions, weapon packs, vehicles or Super Destroyer installation are required.
2. Extract the mod folder into the game's local Mods directory. Check that the path ends in `Mods/CinematicCombatEffects/About/About.xml`. For a source build, copy `Build/CinematicCombatEffects` to the same location.
3. Keep any old copy of **Field Effects** outside active mod directories. The package ID remains `mow.fieldeffects` for continuity. Enable **Cinematic Combat Effects** after Harmony and CE. [LoadFolders.xml](Mod/LoadFolders.xml) selects one assembly automatically.
4. **Disable Better Explosions.** The two mods replace the same blast visuals. The metadata declares `nephlite.advexplosions` incompatible.

### Saves

Start with a backup of your colony. The mod saves the terrain mask, location, age and seed of each ground mark and any marks still in the merge window. Flash and smoke animations are transient. Removing the mod hides its marks. Saving without it discards them from the new save.

If you used the 0.1.0 private playtest, first load a copy of the colony with this version enabled and save into a new slot. The legacy reader converts the old map component to optional fields. Removing the original playtest directly can leave an unresolved component name.

### Scope and compatibility

- The mod follows circular `Bomb` and `BombSuper` events using the stock `BlastDry` cell effect. A weapon that bypasses those events, replaces the cell effect or disables visuals can retain its own presentation. EMP, gas, fire-only damage, custom cell lists, rings, cones and hidden origins are excluded.
- Recognized Super Destroyer, SEAF Weapons Lite and SEAF Vehicles Patriot events keep their own effects. The Patriot self-destruct remains under that mod's control.
- A map can show 16 simultaneous custom bursts, including at most three large columns. Additional blasts keep their native visuals and receive no extra marks while the queue is full. Only one crater texture is built per map per rendered frame.
- This build covers explosions and their aftermath. Bullet contact effects from 0.1.0 are absent. Muzzle flashes and barrel heat are outside this version.
- A CE 17.8 control with the original test mod absent reproduced load diagnostics for `damagedThings` when saving during an active CE explosion. This project does not patch CE's serializer. See the [changelog](CHANGELOG.md).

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
| `python build.py` | Both backends, metadata, three license texts and source notices under `Build/CinematicCombatEffects/` |
| `python build.py --backend Vanilla` | Vanilla DLL under `Build/Vanilla/` without CE |
| `python build.py --backend CE` | CE DLL under `Build/CE/` |
| `python build.py --verify` | Verify source, metadata, notices, compiler, dependency and DLL hashes against [build-info.json](build-info.json) |
| `python build.py --package` | Verify both backends and reproduce the recorded ZIP under `Build/` |

The reference build uses RimWorld 1.7.5041 rev1065, CE 17.8.0.0, Harmony for 1.7, and .NET SDK 6.0.202. The ordered game references and SHA-256 digests identify the exact local inputs. Development builds may use another compatible SDK via `--sdk`. After a source change, use the ordinary build until the new version has its own reviewed record.

## Source and credits

| Area | Code |
| --- | --- |
| Detection, ownership, merge and cell tint | [Hooks.cs](Source/Hooks.cs) |
| Per-map queue and camera visibility | [BlastLayer.cs](Source/BlastLayer.cs) |
| Procedural masks and regular blasts | [Paint.cs](Source/Paint.cs) |
| Large pressure fronts and columns | [Column.cs](Source/Column.cs) |
| Weathering, persistence and migration | [Ground.cs](Source/Ground.cs) and [Crater.cs](Source/Crater.cs) |

Includes original work from [Super Destroyer](https://github.com/Masterofworlds22/Super-Destroyer) and [SEAF Vehicles](https://github.com/Masterofworlds22/SEAF-Vehicles) by **Masterofworlds22**. The Eagle and autocannon effects informed the smaller blasts and craters. The Patriot self-destruct supplied the large-blast choreography.

The [Cinematic Combat Effects Attribution License](LICENSE) permits modification, forks, maintenance, redistribution and reuse of original work. Keep the license with copies. When publicly redistributing substantial portions, visibly credit Masterofworlds22 and link to the [original project](https://github.com/Masterofworlds22/Cinematic-Combat-Effects) on each listing you control, including Steam Workshop and Nexus Mods descriptions and GitHub READMEs. Keep the [Super Destroyer](LICENSES/Super-Destroyer.txt) and [SEAF Vehicles](LICENSES/SEAF-Vehicles.txt) license texts and credits with the work adapted from each. See [third-party notices](THIRD_PARTY_NOTICES.md).

## Unofficial community mod

> Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
