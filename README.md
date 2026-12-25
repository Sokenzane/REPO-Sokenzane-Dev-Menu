<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-Sokenzane-Dev-Menu/main/icon.png" alt="" width="160">
</p>

# Sokenzane Mods Dev Menu

Test any Sokenzane mod in seconds: press **F9** to open all their test menus from one list.

It works with:

- [Taxman Contracts](https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/) 1.2.0 or later
- [Cursed Valuables](https://thunderstore.io/c/repo/p/Sokenzane/CursedValuables/) 1.1.0 or later
- [Black Market](https://thunderstore.io/c/repo/p/Sokenzane/BlackMarket/) 1.1.0 or later
- the next Sokenzane mods, which will plug in the same way

None of them is a dependency: install this next to at least one of them, otherwise the list stays empty. Each mod still works without this one, with its own key. This is a tool for modders, testers and curious hosts. Regular players don't need it.

Formerly called Dev Hub (not released under that name).

## How to use it

- Press **F9** to open the hub, and **F9** again to close it.
- **Up / Down** to choose a dev menu, **Enter** to open it. **F9** brings you back to the hub.
- Press **Insert** for the test tools: god mode, damage meter, dummies, test monster.

<details>
<summary>More about the hub</summary>

- Press **F9**: the hub lists the dev menus it found, with the key of those turned on in their mod's settings.
- **Up / Down** to choose, **Enter** to open that menu. The menu opens when you let go of Enter. The mods' dev menus are off by default, so their keys don't clash with other mods: the hub still opens them, and they go back off when they close. Test effects that need the menu on (the Black Market beacon, for example) stop at that point. To keep a menu and its own key on, set `DevMenuEnabled = true` in that mod's settings.
- In any dev menu, press **F9** again to come back to the hub, then pick another one. Press **F9** in the hub to close it.
- The bottom of the hub and of each menu lists the last commands you used, whichever mod they came from.
- Only one dev menu is shown at a time, even when you open them with their own keys.
- While a dev menu is open, a small **"F9: Sokenzane dev menus"** tab sits above it as a reminder.

The hub only opens menus: what each menu can do (and whether it is host only) is up to its mod. Nothing is sent over the network.

</details>

<details>
<summary>All the test tools</summary>

Press **Insert** (or pick **Test tools** at the top of the hub) for tools that make testing a mod easier. Everything is off again after a restart.

- **God mode**: you take no damage at all.
- **Can't die**: hits still land, but you never drop below 1 HP. Good for seeing how much a monster or a trap really hurts.
- **Fast regen**: heals 5 to 100 HP per second (Left / Right to change).
- **Untargetable**: monsters act as if you weren't there, even if you touch them, and a monster already after you gives up. Your steps and voice don't call them; guns, explosions and other loud objects still do. An attack aimed at something else can still hurt you: add god mode for that. Host or solo only.
- **Infinite stamina** and **Heal to full**.
- **Damage meter**: a small panel on the right with your HP, damage per second over the last 5 seconds, the peak, the total, the biggest hit and the last hits with what dealt them. It keeps counting in god mode. One line resets it.
- **Dummies** (solo games only): adds 1 to 3 fake players next to you (Left / Right to change, Enter to bring them back to you). They stand still, but the game counts them as living players: monsters can go for them, they leave a head when they die, and the level goes on as long as one of you is alive. Two more lines kill the nearest one or revive the dead ones. The truck leaves without them, they are never saved, and they are gone at the end of the level.
- **Test monster** (solo games only): puts a monster in front of you that stands still and never attacks. Left / Right picks a duck, a chef or a huntsman (small, medium, big), Enter brings it to you. It is the game's own monster, with its real health, weight and stun, so weapons, items and other mods treat it like any other. The menu shows its health, the last hit and how long it stays stunned. It comes back 3 seconds after it dies, and one more line removes it.
- **Monsters of the level**: three commands. *Kill the nearest monster* (solo or host) deals it a deadly hit, so it dies, drops its orb and comes back later as usual. *Empty the level* (solo) removes every monster for good. *Fill the level again* (solo) replaces them with a new draw, like the one made when a level starts: they appear far from the truck after a few seconds.

</details>

## Default keys of the Sokenzane mods

| Key | What |
|---|---|
| F6 | Taxman Contracts dev menu |
| F7 | Black Market dev menu |
| F8 | Taxman Contracts board (show / hide) |
| F9 | Sokenzane Mods Dev Menu |
| F10 | Cursed Valuables dev menu |
| Insert | Test tools (god mode, damage meter) |

Every key can be changed in each mod's config, or in game with [REPOConfig](https://thunderstore.io/c/repo/p/nickklmao/REPOConfig/), where keys appear as a selector. The hub warns you if a mod uses the same key as the hub.

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager), or copy `DevHub.dll` into `BepInEx/plugins/`.

## Configuration

Settings live in `BepInEx/config/Sokenzane.DevHub.cfg` (the file keeps its old name). All of them are personal.

<details>
<summary>All settings</summary>

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | `true` | Turns the hub on or off. |
| `HubKey` | `F9` | Opens the hub, or goes back to it from a dev menu. |
| `OneMenuAtATime` | `true` | Closes the other dev menus when one opens. |
| `ShowHint` | `true` | Shows the small hub tab above an open dev menu. |
| `ToolsKey` | `Insert` | Opens the test tools. |

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away. In French, the option names in REPOConfig and the descriptions in the config file (what r2modman shows) are translated too; the keys in the file stay the same, so your settings carry over.

</details>

## For modders

Your own mod can show up in the hub with one small class and no reference to this mod.

<details>
<summary>Adding a mod to the hub</summary>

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

</details>

## AI disclosure

This mod was made with the help of generative AI. The code, the icon and this README were made with **Claude**, Anthropic's AI model, following Sokenzane's ideas and direction. Sokenzane designed the mod and decides what goes into each release.

## Source and license

Download on Thunderstore: https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/

Source code: https://github.com/Sokenzane/REPO-Sokenzane-Dev-Menu

Released under the MIT License (see LICENSE).
