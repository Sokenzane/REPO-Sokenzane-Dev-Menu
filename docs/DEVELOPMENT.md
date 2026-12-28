# Dev Hub - development notes

[Flight](#flight) · [Build](#build)

- Plugin GUID `Sokenzane.DevHub`, package `Sokenzane-DevHub`, assembly `DevHub.dll`, namespace `DevHub`.
- `HubMenu` scans `BepInEx.Bootstrap.Chainloader.PluginInfos` (again whenever the plugin count changes). For each plugin it looks for `<plugin class namespace>.DevHubEntry`, a static class, and binds its properties with reflection (`HubEntry`). No compile-time link either way, so every mod keeps working alone.
- `DevHubEntry` needs `Commands` or `Open`. All members: `Title`, `Key`, `Enabled`, `Open`, `Commands` (`IEnumerable<Dictionary<string, object>>`), `Info` (`IEnumerable<string>`), `Accent` (`Color`), and the method `bool GiveMoney(int thousands)` for a mod that must handle extra team money itself (Casino Heist, during a hand).
- A command is a dictionary: `id`, `category` (strings), `label`, `run`, `value`, `blocked` (`Func<string>`), `change` (`Action<int>`), `on` (`Func<bool>`). Only `id`, `label` and one of `run` / `change` are needed. The Sokenzane mods build them with `DevCommand.Make` (same file in every mod) in `DevCommands.cs`.
- The list of commands is read once per mod, the texts and states several times per second while the menu is open. An entry whose properties throw is marked broken (logged once).
- `HubMenu` holds the pages and the keys, `HubView` draws, `Pins` and `History` keep the pinned and last commands, `ToolCommands` describes the General tools.
- `ShopItems` remembers the shelf spots (`ItemVolume`) before the game fills and destroys them. The reroll puts them back and calls `ShopManager.ShopInitialize`, so items added by other mods are in the draw.
- Two AppDomain values are shared with the mods: `Sokenzane.DevMenuOpen` (bool, missing without this mod) so they ignore the arrows and Enter while the menu is open, and `Sokenzane.DevMenuHistory`.
- A mod with `Commands` never shows its own menu while this one is installed: `WatchMenus` sees `Open` turn on, turns it off and goes to its page. Mods with `Open` only keep their menu.
- Drawn with IMGUI, fixed size, on the left of the screen.
- Keys use `KeyChoices` (same list as the other Sokenzane mods), an `AcceptableValueList<string>` that REPOConfig renders as a selector.

## Flight

`Ghost.cs` pauses Update and FixedUpdate on the local controller during flight. Ghost requires host authority for pit handling. It checks room volumes, floor support and capsule clearance on entry and exit. Free camera uses the game's timed camera and input overrides. Check both modes with a remapped keyboard and a gamepad, then test exits over a pit, at height, on tumble and during a level change.

## Build

Same toolchain as the other mods: `dotnet build DevHub.csproj -c Release` (paths to the game and BepInEx core in the .csproj, override with `-p:REPOManagedDir=... -p:BepInExCoreDir=...`), or `scripts/build.ps1` to build and install into the `Taxman Dev` r2modman profile, `scripts/package.ps1` for the Thunderstore zip.
