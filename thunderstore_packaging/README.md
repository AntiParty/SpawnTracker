# SpawnTracker

Adds counters in the game's own HUD style to the bottom-left, showing what spawned on the current stage:

- **Chests**: unopened / total
- **ShadyGuys**: used / total
- **Shrines**: uncharged / total charge shrines
- **Moai**: used / total

The overlay appears once a stage has spawned and hides when the run ends. Count changes are also written to the BepInEx log. There are no settings.

## Installation

Install with a Thunderstore mod manager, or install BepInEx IL2CPP and put `SpawnTracker.dll` in `BepInEx/plugins`.

## Changelog

### 0.6.0
- Updated for the current MegaBonk version.
- The overlay now uses the game's HUD font and scaling, and sits above the item rows.
- Counts now come from the game's own counters instead of patches.
- Fixed the Moai total and the shrine total carrying over between stages.

### 0.4.2
- Added GUI overlay only after chests are spawned.
- Logs ShadyGuy interactions and disappearances.
- Improved chest tracking logic to prevent negative counts.

### 0.4.1
- Initial public release.
