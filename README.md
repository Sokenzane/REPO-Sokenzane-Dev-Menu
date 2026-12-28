<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-Sokenzane-Dev-Menu/main/icon.png" alt="" width="160">
</p>

# Sokenzane Mods Dev Menu

[How to use it](#how-to-use-it) · [Default keys](#default-keys-of-the-sokenzane-mods) · [Installation](#installation) · [Configuration](#configuration) · [For modders](#for-modders) · [Source and license](#source-and-license)

Test any Sokenzane mod in seconds: press **F9** to open all their test menus from one list.

About 100 commands in one window, sorted by mod or by category. It works with every Sokenzane mod:

- [Taxman Contracts](https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/), [Cursed Valuables](https://thunderstore.io/c/repo/p/Sokenzane/CursedValuables/), [Black Market](https://thunderstore.io/c/repo/p/Sokenzane/BlackMarket/), [Casino Heist](https://thunderstore.io/c/repo/p/Sokenzane/CasinoHeist/), [Safe Cracking](https://thunderstore.io/c/repo/p/Sokenzane/SafeCracking/), [Monster Bait](https://thunderstore.io/c/repo/p/Sokenzane/MonsterBait/)
- [Vending Machines](https://thunderstore.io/c/repo/p/Sokenzane/VendingMachines/), [Death Lottery](https://thunderstore.io/c/repo/p/Sokenzane/DeathLottery/), [Bouncy Castle](https://thunderstore.io/c/repo/p/Sokenzane/BouncyCastle/), [Trophy Room](https://thunderstore.io/c/repo/p/Sokenzane/TrophyRoom/), [Company Pet](https://thunderstore.io/c/repo/p/Sokenzane/CompanyPet/)

Update the mods to their versions of 2026-12-25 or later to see their commands. An older version still shows up, with one line that opens its own menu.

None of them is a dependency: each mod also works without this one, with its own key. This is a tool for modders, testers and curious hosts. Regular players don't need it.

## How to use it

| Key | What it does |
|---|---|
| **F9** | Opens and closes the menu. |
| **Left / Right** | Previous or next mod. |
| **Up / Down** | Chooses a command. |
| **Enter** | Runs it. On a command with a value, Enter selects the value, Left / Right change it and Enter runs. |
| **Backspace** | Sorts by category (players, monsters, items, money...) or back by mod. |
| **Right Shift** | Pins the command to the Pinned page, or unpins it. |

<details>
<summary>More about the menu</summary>

- A command that can't work right now is grey. Select it to read why: host only, only inside a level, and so on.
- The bottom of the window shows live facts about the mod, then the last commands you used.
- Your pinned commands are kept from one game to the next.
- A mod's own key (F6, F7...) opens the F9 menu on that mod's page, if you turned on `DevMenuEnabled` in its settings. The F9 menu shows every mod, whatever that setting says.
- What each command does, and whether it is host only, is up to its mod. The menu itself sends nothing over the network.

</details>

<details>
<summary>All the test tools</summary>

Press **Insert**, or go to the **General tools** page. Switches are off again after a restart.

- **Ghost** (F2, solo or host): stand on clear ground, then fly through walls and floors. You can still grab and use items. Switch it off to land below you or nearby. If there is no safe floor, you go back to your last safe spot.
- **Free camera**: fly the camera while your body stays put. Switch it off in the menu to return. Use one mode at a time.
- **Flying speed**: choose 3, 6, 12 or 24 m/s for both modes. Move where you look, hold Jump to go up, Crouch to go down and Sprint for double speed. Let go to hover.
- **God mode**: you take no damage at all.
- **Can't die**: hits still land, but you never drop below 1 HP. Good for seeing how much a monster or a trap really hurts.
- **Fast regen**: heals 5 to 100 HP per second.
- **Untargetable**: monsters act as if you weren't there, even if you touch them, and a monster already after you gives up. Your steps and voice don't call them; guns, explosions and other loud objects still do. An attack aimed at something else can still hurt you: add god mode for that. Host or solo only.
- **Infinite stamina** and **Heal to full**.
- **Damage meter**: a small panel on the right with your HP, damage per second over the last 5 seconds, the peak, the total, the biggest hit and the last hits with what dealt them. It keeps counting in god mode. One line resets it.
- **Dummies** (solo games only): adds 1 to 3 fake players next to you (one line brings them back to you). They stand still, but the game counts them as living players: monsters can go for them, they leave a head when they die, and the level goes on as long as one of you is alive. Two more lines kill the nearest one or revive the dead ones. The truck leaves without them, they are never saved, and they are gone at the end of the level.
- **Test monster** (solo games only): puts a monster in front of you that stands still and never attacks. Pick a duck, a chef or a huntsman (small, medium, big). It is the game's own monster, with its real health, weight and stun, so weapons, items and other mods treat it like any other. The menu shows its health, the last hit and how long it stays stunned. It comes back 3 seconds after it dies, and one more line removes it.
- **Monsters of the level**: three commands. *Kill the nearest monster* (solo or host) deals it a deadly hit, so it dies, drops its orb and comes back later as usual. *Empty the level* (solo) removes every monster for good. *Fill the level again* (solo) replaces them with a new draw, like the one made when a level starts: they appear far from the truck after a few seconds.
- **Reroll the shop items** (host, inside the shop): replaces everything for sale with a new draw, with the game's own odds and prices. Items in the cart or in your hands go too, items in an inventory stay.
- **Team money** (host): gives the team $1K, $10K, $50K or $100K.
- **Win the level** (host): ends the level, or leaves the truck, and goes to the shop.

</details>

## Default keys of the Sokenzane mods

| Key | What |
|---|---|
| F2 | Ghost on / off (solo or host) |
| F6 | Taxman Contracts dev menu |
| F7 | Black Market dev menu |
| F8 | Taxman Contracts board (show / hide) |
| F9 | Sokenzane Mods Dev Menu |
| F10 | Cursed Valuables dev menu |
| Insert | General tools (god mode, monsters, money) |

Every key can be changed in each mod's config, or in game with [REPOConfig](https://thunderstore.io/c/repo/p/nickklmao/REPOConfig/), where keys appear as a selector. The other mods and their keys are on their own pages.

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager), or copy `DevHub.dll` into `BepInEx/plugins/`.

## Configuration

Settings live in `BepInEx/config/Sokenzane.DevHub.cfg` (the file keeps its old name). All of them are personal.

<details>
<summary>All settings</summary>

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | `true` | Turns the menu on or off. |
| `HubKey` | `F9` | Opens and closes the menu. |
| `OneMenuAtATime` | `true` | For mods with their own menu only: closes the other menus when one opens. |
| `ShowHint` | `true` | For mods with their own menu only: shows a small reminder of the F9 key above it. |
| `GhostKey` | `F2` | Turns ghost on or off while playing, outside menus and chat. |
| `ToolsKey` | `Insert` | Opens the menu on the General tools page. |

Pinned commands are saved in `BepInEx/config/Sokenzane.DevHub.pins.txt`.

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away. In French, the option names in REPOConfig and the descriptions in the config file (what r2modman shows) are translated too; the keys in the file stay the same, so your settings carry over.

</details>

## For modders

Your own mod can add its commands to the menu with one small class and no reference to this mod.

<details>
<summary>Adding a mod to the menu</summary>

Add a **public static class named `DevHubEntry` in the same namespace as your plugin class**. This one adds a page with one command:

```csharp
public static class DevHubEntry
{
    public static string Title => "My Mod";

    public static IEnumerable<Dictionary<string, object>> Commands
    {
        get
        {
            yield return new Dictionary<string, object>
            {
                ["id"] = "spawn",
                ["category"] = "items",
                ["label"] = (Func<string>)(() => "Spawn a lamp"),
                ["run"] = (Func<string>)(() => { Lamp.Spawn(); return "Done."; }),
                ["blocked"] = (Func<string>)(() => SemiFunc.RunIsLevel() ? null : "Only inside a level."),
            };
        }
    }
}
```

- `id`: any text that never changes, pinned commands are saved with it.
- `category`: `players`, `moves`, `monsters`, `items`, `money`, `actions`, `settings`, `draws` or `display`. Anything else goes under Other.
- `run` returns the text to show, or null.
- `blocked` returns why the command can't run right now, or null.
- For a value, add `value` (`Func<string>`) and `change` (`Action<int>`, called with -1 or 1). Leave `run` out if the value applies as it changes.
- For a switch, add `on` (`Func<bool>`).

Two more optional properties: `Info` (`IEnumerable<string>`, live facts shown under the commands) and `Accent` (`UnityEngine.Color`).

A mod that already draws its own menu can offer `Open` (bool, get and set) instead of `Commands`, with `Key` (string) and `Enabled` (bool) if it has them. The page then has one line that opens that menu.

The list of plugins is read through BepInEx when the game starts and again whenever a plugin is added.

</details>

## AI disclosure

This mod was made with the help of generative AI. The code, the icon and this README were made with **Claude**, Anthropic's AI model. The ghost and the free camera were made with **GPT-6.3 Astra**, OpenAI's model, run through Codex. Both followed Sokenzane's ideas and direction. Sokenzane designed the mod and decides what goes into each release.

## Source and license

Download on Thunderstore: https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/

Source code: https://github.com/Sokenzane/REPO-Sokenzane-Dev-Menu

Released under the MIT License (see LICENSE).
