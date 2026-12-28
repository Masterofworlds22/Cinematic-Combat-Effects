# Third-party notices and source credits

The [Cinematic Combat Effects Attribution License 1.0](LICENSE) covers the project's original work to the extent the author can license it. Other material retains its own rights and terms.

## Super Destroyer

Cinematic Combat Effects includes work from [Super Destroyer](https://github.com/Masterofworlds22/Super-Destroyer) by **Masterofworlds22**. The procedural effects in [Paint.cs](Source/Paint.cs) adapt the Eagle, autocannon and Gatling contact renderers. [Crater.cs](Source/Crater.cs) adapts the Eagle ground mark. The portable compiler workflow follows that project's approach.

The [original Super Destroyer Attribution License 1.0](LICENSES/Super-Destroyer.txt) accompanies this source. Preserve that license and credit when reusing substantial parts of that work. Keep both applicable license texts and these notices with compiled distributions or in their accompanying documentation.

## RimWorld

[RimWorld](https://rimworldgame.com/) and its expansions belong to Ludeon Studios. The game, its libraries and extracted assets are excluded. The [RimWorld EULA](https://rimworldgame.com/eula/) governs use of the game and distribution of mods. Distribute the mod free of charge unless Ludeon has given prior written consent. The project license does not override these terms.

> Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

## Runtime and build dependencies

- [Harmony](https://github.com/pardeike/Harmony) is required. It is distributed separately under its [MIT license](https://github.com/pardeike/Harmony/blob/master/LICENSE).
- [Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended) is optional. Its code and assets remain subject to its own terms. Only the CE build references the locally installed assembly.
- Super Destroyer, SEAF Weapons Lite and SEAF Vehicles Patriot are separate mods. Their package identifiers are used to avoid duplicate visual effects. They are not required to play.
- The build uses a local Python interpreter, .NET SDK and compiler. No game files, dependency assemblies, compilers, external textures, sound recordings or music are bundled in this repository. File names and digests in the build record identify inputs for reproduction.
