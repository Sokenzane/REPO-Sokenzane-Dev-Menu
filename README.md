<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-Sokenzane-Dev-Menu/main/icon.png" alt="" width="160">
</p>

# Sokenzane Mods Dev Menu

The dev / test menu hub for the **Sokenzane mods**. Press **F9** to see the dev menus of every Sokenzane mod you have installed, and jump from one to the other.

It works with:

- [Taxman Contracts](https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/) 1.2.0 or later
- [Cursed Valuables](https://thunderstore.io/c/repo/p/Sokenzane/CursedValuables/) 1.1.0 or later
- [Black Market](https://thunderstore.io/c/repo/p/Sokenzane/BlackMarket/) 1.1.0 or later
- the next Sokenzane mods, which will plug in the same way

None of them is a dependency: install this next to at least one of them, otherwise the list stays empty. Each mod still works without this one, with its own key. This is a tool for modders, testers and curious hosts. Regular players don't need it.

Formerly called Dev Hub (not released under that name).

## How to use it

- Press **F9**: the hub lists the dev menus it found, with each menu's own key.
- **Up / Down** to choose, **Enter** to open that menu. If its dev menu is turned off in its config, Enter turns it on first (it writes `DevMenuEnabled = true` in that mod's settings).
- In any dev menu, press **F9** again to come back to the hub, then pick another one. Press **F9** in the hub to close it.
- Only one dev menu is shown at a time, even when you open them with their own keys.
- While a dev menu is open, a small **"F9: Sokenzane dev menus"** tab sits above it as a reminder.

The hub only opens menus: what each menu can do (and whether it is host only) is up to its mod. Nothing is sent over the network.

## Default keys of the Sokenzane mods

| Key | What |
|---|---|
| F6 | Taxman Contracts dev menu |
| F7 | Black Market dev menu |
| F8 | Taxman Contracts board (show / hide) |
| F9 | Sokenzane Mods Dev Menu |
| F10 | Cursed Valuables dev menu |

Every key can be changed in each mod's config, or in game with [REPOConfig](https://thunderstore.io/c/repo/p/nickklmao/REPOConfig/), where keys appear as a selector. The hub warns you if a mod uses the same key as the hub.

## Language

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away.

## Configuration

`BepInEx/config/Sokenzane.DevHub.cfg` (the file keeps its old name) (all settings are personal):

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | `true` | Turns the hub on or off. |
| `HubKey` | `F9` | Opens the hub, or goes back to it from a dev menu. |
| `OneMenuAtATime` | `true` | Closes the other dev menus when one opens. |
| `ShowHint` | `true` | Shows the small hub tab above an open dev menu. |

## Adding a mod

The hub and your mod never reference each other. Add a **public static class named `DevHubEntry` in the same namespace as your plugin class**, with these public static properties:

```csharp
public static class DevHubEntry
{
    public static string Title => "My Mod";                    // name shown in the hub
    public static string Key => ModConfig.DevMenuKey.Value;    // optional: your menu's own key
    public static bool Enabled                                  // optional: your "dev menu enabled" setting
    {
        get => ModConfig.DevMenuEnabled.Value;
        set => ModConfig.DevMenuEnabled.Value = value;
    }
    public static bool Open                                     // required: show or hide your menu
    {
        get => DevMenu.Instance != null && DevMenu.Instance.IsOpen;
        set { if (DevMenu.Instance != null) DevMenu.Instance.IsOpen = value; }
    }
}
```

Only `Open` (get and set) is required. The hub reads the list of plugins through BepInEx when it starts and again whenever a plugin is added.

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager), or copy `DevHub.dll` into `BepInEx/plugins/`.

## AI disclosure

This mod was made with the help of generative AI. The code, the icon and this README were made with **Claude**, Anthropic's AI model, following Sokenzane's ideas and direction. Sokenzane designed the mod and decides what goes into each release.


## Source and license

Download on Thunderstore: https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/

Source code: https://github.com/Sokenzane/REPO-Sokenzane-Dev-Menu

Released under the MIT License (see LICENSE).
