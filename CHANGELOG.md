# Changelog

## 0.1.0 · First playtest

The first build was tested under the name **Field Effects** on RimWorld 1.7.5041 rev1065. The source project is now called **Cinematic Combat Effects**. This import retains the original mod metadata and save identifiers.

- Added compact and large blast effects for conventional circular explosions, with different responses to water, hard surfaces and elevated detonations.
- Added cosmetic craters that survive saving, weather over time and clear as tiles are resurfaced.
- Added bullet impacts for metal, wood, rock, soil and water.
- Added automatic Combat Extended selection and handling for intercepted projectiles, merged explosions and fragmentation.
- Preserved pending ground marks across a save during the merge window and captured ownership before a merge can change the instigator.

### Known limitations

Unusual projectile implementations can bypass the observed game methods. Muzzle effects, barrel heat and direct pawn impact effects are outside this playtest.

Combat Extended 17.8.0.0 logged duplicate and missing `damagedThings` references when loading a game saved during an active CE explosion. A control with this mod absent reproduced both diagnostics. In the tested scenario they did not appear after the explosion finished. This project does not modify CE serialization.
