# Cinematic Combat Effects

**RimWorld 1.7 · Playtest 0.1.0 · Vanilla combat and Combat Extended**

[Cinematic Combat Effects](https://github.com/Masterofworlds22/Cinematic-Combat-Effects) by **Masterofworlds22** adds blast plumes, weathering craters and material-specific bullet impacts to RimWorld. A grenade throws up a ring of dust, plasteel sheds sparks and rounds striking shallow water send up droplets and ripples.

The mod observes shared explosion and bullet events. A weapon that uses these paths can pick up the effects without an individual weapon patch. The game and combat mods still handle damage, flight, fragmentation and ammunition.

## What to expect

- **Explosions** scale with blast radius. Surface debris and crater placement respond to terrain and, with Combat Extended (CE), detonation height.
- **Craters** are visual overlays. They survive saving, fade over up to five in-game days and weather faster in rain. Resurfacing removes the affected portion. The marks leave movement costs and soil fertility intact.
- **Bullet hits** produce wood splinters, metal sparks, stone chips, dirt spray or water ripples. Direct pawn and corpse hits are excluded.

The playtest covers conventional circular blasts and common firearm projectiles. Weapons using their own impact or explosion systems may need integration. The mod skips recognized effects owned by Super Destroyer, SEAF Weapons Lite and SEAF Vehicles Patriot to avoid drawing them twice.

## Requirements and installation

Use a local copy of RimWorld 1.7 and [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077). [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended) is optional. Neither Super Destroyer nor a weapon pack is required.

**The verified 0.1.0 build appears as Field Effects in the mod list.** This source snapshot keeps its original display name, package ID `mow.fieldeffects`, assembly name and save identifiers. Cinematic Combat Effects is the project name. Enable only one copy.

1. Build both variants using the instructions below. Copy the resulting `Build/FieldEffects` folder into a test installation's `Mods` directory.
2. Confirm the resulting path is `Mods/FieldEffects/About/About.xml`. Load Field Effects after Harmony and CE, if installed. [LoadFolders.xml](Mod/LoadFolders.xml) selects the appropriate assembly.
3. Start with a disposable colony or a copy of a save. The mod stores cosmetic ground marks on the map. See the [playtest notes](CHANGELOG.md) for the known CE mid-explosion reload issue.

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
| `python build.py` | Both backends, XML and notices under `Build/FieldEffects/` |
| `python build.py --backend Vanilla` | `Build/Vanilla/FieldEffects.dll` without requiring CE |
| `python build.py --backend CE` | `Build/CE/FieldEffects.dll` with the CE integration enabled |
| `python build.py --verify` | Both backends with strict checks against the recorded inputs and output digests |

The single-backend commands are for development. Use the combined output for a complete test installation. Generated files, game assemblies, dependency binaries and media stay outside Git.

### Reproduce the playtest

The original environment used RimWorld **1.7.5041 rev1065**, Combat Extended **17.8.0.0** and .NET SDK **6.0.202**. The script prefers that SDK if installed. Use `--sdk` to select another installed SDK. Compiler or dependency updates may change the result.

[build-info.json](build-info.json) records the version, source order, reference names and SHA-256 digests. Strict verification compares the selected DLLs and original XML with the 0.1.0 package. The combined build also includes the license documents, which were absent from the historical ZIP. Verification checks the payload independently of archive compression.

## Code and credits

| Area | Source |
| --- | --- |
| Explosion, impact and interception hooks | [Hooks.cs](Source/Hooks.cs) |
| Per-map effect queues, merging and saves | [FieldMap.cs](Source/FieldMap.cs) |
| Procedural blasts and contact effects | [Paint.cs](Source/Paint.cs) |
| Crater shape, persistence and weathering | [Crater.cs](Source/Crater.cs) |

Includes work from [Super Destroyer](https://github.com/Masterofworlds22/Super-Destroyer) by **Masterofworlds22**, including the Eagle, autocannon and impact effects adapted for this mod.

The [Cinematic Combat Effects Attribution License 1.0](LICENSE) permits modification, forks, maintenance, redistribution and reuse of original work. Keep the license with copies. Public distributions of substantial portions must visibly credit Masterofworlds22 and link to the original project on each listing you control, including Steam Workshop and Nexus Mods descriptions and GitHub READMEs. Keep [Super Destroyer's license](LICENSES/Super-Destroyer.txt) and its credit for the material adapted from that project. See [third-party notices](THIRD_PARTY_NOTICES.md) for dependencies and separate distribution terms.

Example credit for this project

> Includes work from [Cinematic Combat Effects](https://github.com/Masterofworlds22/Cinematic-Combat-Effects) by Masterofworlds22.

## Unofficial community mod

> Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
