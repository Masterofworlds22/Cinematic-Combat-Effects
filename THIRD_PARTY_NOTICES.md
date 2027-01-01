# Third-party notices and source credits

The [CC BY-NC-ND 4.0 license and additional permissions](LICENSE) cover the project's original work to the extent the author can license it. Other material retains its own rights and terms.

## Super Destroyer

Cinematic Combat Effects includes work from [Super Destroyer](https://github.com/Masterofworlds22/Super-Destroyer) by **Masterofworlds22**. The main 500 kg detonation in [Eagle500.cs](Source/Eagle500.cs) preserves the Super Destroyer flash, turbulent stem, smoke, lighting and debris. The procedural effects in [Paint.cs](Source/Paint.cs) adapt the Eagle and autocannon renderers. The weathering overlay in [Crater.cs](Source/Crater.cs) adapts the Eagle ground mark. The portable compiler workflow follows that project's approach.

See the [Super Destroyer license and additional permissions](LICENSES/Super-Destroyer.txt) for the original project’s terms.

## SEAF Vehicles

Cinematic Combat Effects includes work from [SEAF Vehicles](https://github.com/Masterofworlds22/SEAF-Vehicles) by **Masterofworlds22**. The pressure front, stem, crown and ejecta in [Column.cs](Source/Column.cs) adapt the original procedural rendering code for the Patriot self-destruct. The separate [Hellbomb renderer](Source/Hellbomb.cs) adapts the Patriot’s original 272-tick overlay and its sampling and color functions. No vehicle models, game assets, sound effects or other recordings are included.

See the [SEAF Vehicles license and additional permissions](LICENSES/SEAF-Vehicles.txt) for the original project’s terms.

## RimWorld

[RimWorld](https://rimworldgame.com/) and its expansions belong to Ludeon Studios. The game, its libraries and extracted assets are excluded. The [RimWorld EULA](https://rimworldgame.com/eula/) governs use of the game and distribution of mods. Distribute the mod free of charge unless Ludeon has given prior written consent. The project license does not override these terms.

> Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

## Runtime and build dependencies

- [Harmony](https://github.com/pardeike/Harmony) is required. It is distributed separately under its [MIT license](https://github.com/pardeike/Harmony/blob/master/LICENSE).
- [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended) is optional. Its code and assets remain subject to its own terms. Only the CE build references the locally installed assembly.
- Super Destroyer, SEAF Weapons Lite and SEAF Vehicles Patriot are separate mods. Their package identifiers are used to avoid duplicate visual effects. They are not required to play.
- The build uses a local Python interpreter, .NET SDK and compiler. No game files, dependency assemblies, compilers, external textures, sound recordings or music are bundled in this repository. File names and digests in the build record identify inputs for reproduction.
