# Changelog

All notable changes to this mod are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the mod uses [Semantic Versioning](https://semver.org/).

## [1.2.0] - 2026-12-21

### Added
- French translation. New `Language` setting (Auto, English, French) in "1. General": Auto follows the game's language. Applied right away.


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
