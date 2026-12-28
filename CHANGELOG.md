# Changelog

[1.10.0](#1100---2026-12-28) · [1.9.0](#190---2026-12-26) · [1.8.0](#180---2026-12-25) · [1.6.0](#160---2026-12-25) · [1.5.2](#152---2026-12-25) · [1.5.1](#151---2026-12-23) · [1.5.0](#150---2026-12-22) · [1.4.0](#140---2026-12-22) · [1.3.0](#130---2026-12-22) · [1.2.0](#120---2026-12-21) · [1.1.0](#110---2026-12-16) · [1.0.0](#100---2026-12-15)

All notable changes to this mod are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the mod uses [Semantic Versioning](https://semver.org/).

## [1.10.0] - 2026-12-28

### Added
- Ghost flight through walls for solo players and hosts. Press F2 or use General tools. Change the key with `GhostKey`.
- Free camera and a shared flying speed in General tools. Both modes show the controls on screen.

## [1.9.0] - 2026-12-26

### Added
- Reroll the shop items, in the General tools: replaces everything for sale with a new draw, without leaving the shop. Solo or host.

## [1.8.0] - 2026-12-25

### Added
- One window for every test command, about 100 of them. Left and Right go from mod to mod, Backspace sorts them by category.
- Right Shift pins a command. The Pinned page is kept from one game to the next.
- A command that can't work right now is grey, and says why when you select it.
- Three commands on the level's monsters: kill the nearest one, empty the level, and fill it again with a new draw like the one made when a level starts. Killing also works for the host of a multiplayer game, the other two are for solo games.
- Two commands that work with any mod: give the team money, and win the level to go straight to the shop.
- Mods can describe their commands in `DevHubEntry.Commands`. The page of this mod explains how.

### Changed
- The test tools are now the General tools page. Insert still opens them.
- A command with a value asks for Enter first, then Left and Right change it.
- A mod's own key opens this window on its page. Mods that don't describe their commands yet keep their own menu.

## [1.6.0] - 2026-12-25

### Added
- Test monster in the test tools: a duck, a chef or a huntsman (small, medium, big) that stands still and never attacks. It has the real monster's health, weight and stun, so weapons, items and other mods treat it like any monster. It comes back 3 seconds after it dies. Solo games only, inside a level.

## [1.5.2] - 2026-12-25

### Fixed
- Untargetable now also works on the monsters that don't hunt by sight. Some pick the nearest or a random player, or turn on whoever touches or grabs them, so they still came for you.
- Turning it on during a chase makes the monster give up.
- Your steps, landings and voice no longer call monsters while it is on. Guns, explosions and other loud objects still do.

### Changed
- New short description on the mod's page.

## [1.5.1] - 2026-12-23

### Changed
- Shorter page: the full guide, settings and test menu open with a click.

No gameplay change.

## [1.5.0] - 2026-12-22

### Added
- Dummies in the test tools: 1 to 3 fake players that stand still, for testing alone what normally needs a team. The game counts them as living players, monsters can target them, and you can kill or revive them from the menu. Solo games only, inside a level.

## [1.4.0] - 2026-12-22

### Added
- A small history of the last commands used in the dev menus, all mods together: the last 8 in the hub, the last 4 in each menu. It is cleared when the game closes.

### Changed
- The hub and the test tools share one panel style with the mods' dev menus.
- The hub shows a mod's own key only while that mod's dev menu is turned on in its settings.

## [1.3.0] - 2026-12-22

### Fixed
- Opening a dev menu from the hub with Enter no longer runs the first line of that menu too. The menu now opens when you let go of Enter.

### Changed
- The hub no longer writes `DevMenuEnabled = true` in a mod's config. A dev menu that is off opens from the hub for that one time and goes back off when it closes, so its own key stays free for other mods. To keep a menu and its key on, set `DevMenuEnabled` in that mod's options.
- Mods where the hub already turned the setting on keep it on: set `DevMenuEnabled` back to `false` there if you don't want the key.

## [1.2.0] - 2026-12-21

### Added
- French translation. New `Language` setting (Auto, English, French) in "1. General": Auto follows the game's language. Applied right away.
- In French, the option names in REPOConfig and the option descriptions in the config file are translated too.
- Test tools (Insert, also first in the hub list): god mode (no damage), can't die (take damage but never drop below 1 HP), fast regen (5 to 100 HP/s), untargetable (monsters don't see you, host or solo), infinite stamina, heal to full, and an on-screen damage meter (HP, DPS over 5 s, peak, total, biggest hit, last hits with their source). Local to you, all off after a restart. New `ToolsKey` setting in "2. Test tools".


## [1.1.0] - 2026-12-16

First public release, under a new name.

### Changed
- Renamed from Dev Hub to **Sokenzane Mods Dev Menu**, to make clear it is the dev menu hub of the Sokenzane mods. The plugin GUID (`Sokenzane.DevHub`), the DLL name and the config file stay the same, so existing settings are kept.
- The in-game title and the small tab above an open dev menu use the new name.
- New icon, in the shared look of the Sokenzane mods.

### Notes
- AI disclosure added to the README and to the assembly metadata, as Thunderstore asks.

## [1.0.0] - 2026-12-15

### Added
- F9 opens a hub listing the dev menus of every installed mod that exposes a `DevHubEntry` class (Taxman Contracts 1.2.0+, Cursed Valuables 1.1.0+, Black Market 1.1.0+).
- Up / Down + Enter opens a menu (turning it on in its config if needed); F9 from a dev menu goes back to the hub.
- One dev menu at a time, a small "F9: Dev Hub" tab above an open menu, and a warning when a mod uses the hub's key.
- Settings: `Enabled`, `HubKey` (selector in REPOConfig), `OneMenuAtATime`, `ShowHint`.
