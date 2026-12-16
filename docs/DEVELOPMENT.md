# Dev Hub - development notes

- Plugin GUID `Sokenzane.DevHub`, package `Sokenzane-DevHub`, assembly `DevHub.dll`, namespace `DevHub`.
- `HubMenu` scans `BepInEx.Bootstrap.Chainloader.PluginInfos` (again whenever the plugin count changes). For each plugin it looks for `<plugin class namespace>.DevHubEntry`, a static class, and binds its `Title`, `Key`, `Enabled`, `Open` properties with reflection (`HubEntry`). No compile-time link either way, so every mod keeps working alone.
- An entry whose properties throw is marked broken and dropped (logged once).
- `WatchMenus` polls `Open` on every entry each frame: when one turns on, the hub closes and (with `OneMenuAtATime`) the other menus close.
- Drawn with IMGUI, at the same place as the dev menus (x 20, y 18% of the screen), so the hub and a menu replace each other on screen.
- Keys use `KeyChoices` (same list as the other Sokenzane mods), an `AcceptableValueList<string>` that REPOConfig renders as a selector.

## Build

Same toolchain as the other mods: `dotnet build DevHub.csproj -c Release` (paths to the game and BepInEx core in the .csproj, override with `-p:REPOManagedDir=... -p:BepInExCoreDir=...`), or `scripts/build.ps1` to build and install into the `Taxman Dev` r2modman profile, `scripts/package.ps1` for the Thunderstore zip.
