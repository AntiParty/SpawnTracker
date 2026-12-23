# SpawnTracker

MegaBonk overlay that counts chests, ShadyGuys, charge shrines and Moai on the current stage.
See [the mod page readme](thunderstore_packaging/README.md) for what it shows.

## Building

1. Install BepInEx (IL2CPP) for MegaBonk and start the game once so BepInEx generates its `interop` folder.
   Do this again after a game update.
2. Run `dotnet build -c Release`. The mod is written to `bin/Release/net6.0/SpawnTracker.dll`.

The build reads the Thunderstore Mod Manager `Default` profile. For any other install, pass its BepInEx folder:

```
dotnet build -c Release -p:BepInExDir="D:\SteamLibrary\steamapps\common\Megabonk\BepInEx"
```
