# RimWorld Smart Hunter

Makes animal hunting and handling in RimWorld smarter. Each feature can be turned off in the settings.

- **Leave a prey that is bleeding out.** Hunters stop shooting a prey once it is losing enough blood to be downed soon, and move on. This saves time, and ammunition with a mod such as Combat Extended or Yayo's Combat 3.

  ![A hunter stops shooting a bleeding elk and walks away. The elk will collapse soon.](https://raw.githubusercontent.com/guillaume-gc/rimworld-smart-hunter/main/Docs/Assets/SmartHunterDemo1.gif)

- **Let a downed prey die from blood loss.** Off by default. Hunters do not come back to kill a downed prey when its wounds are enough to kill it.
- **Haul corpses urgently.** With [Allow Tool](https://steamcommunity.com/sharedfiles/filedetails/?id=761421485), the corpses of animals are hauled before other work, so they are less likely to rot where they died.

  ![An elk bleeds out and dies, and its corpse is marked to be hauled urgently.](https://raw.githubusercontent.com/guillaume-gc/rimworld-smart-hunter/main/Docs/Assets/SmartHunterDemo2.gif)

- **Slaughter exploding animals safely.** Boomalopes and boomrats explode a few minutes after the handler's cut, so that everyone has time to get away.

  ![A pawn cuts a boomalope, then gets away before it explodes.](https://raw.githubusercontent.com/guillaume-gc/rimworld-smart-hunter/main/Docs/Assets/SmartHunterDemo3.gif)

- **Choose where animals are slaughtered.** Place a slaughter spot, and handlers bring the animals there to kill them. It is not the game's butcher spot, where corpses are cut into meat and leather.

  ![A pawn leads a boomalope to a slaughter spot, cuts it there, then gets away before it explodes.](https://raw.githubusercontent.com/guillaume-gc/rimworld-smart-hunter/main/Docs/Assets/SmartHunterDemo4.gif)

[Docs/behavior.md](Docs/behavior.md) describes how each feature works, its special cases and its settings.

## Philosophy

Smart Hunter improves the quality of life of hunting and handling animals.

- **Vanilla plus**: it should feel like part of the base game. It removes tedious or frustrating moments, without changing the balance or adding a new layer of gameplay.
- **You stay in control**: pawns make better decisions, but you still choose what to hunt and slaughter, and your orders come first.
- **Configurable**: each feature can be turned off, and its important choices are settings. The default values suit most colonies.
- **Simple**: each feature is easy to understand, and a setting is only added when players have a real reason to change it.
- **Light and compatible**: it must not slow the game down, and works alongside other mods rather than replacing what they do. Apart from Harmony, it does not require any other mod: a feature that relies on one, such as Allow Tool, is simply inactive without it.

It will not add new animals, weapons or items to craft, automate the choice of what to hunt or slaughter, or change combat.

## Compatibility

Smart Hunter targets RimWorld 1.7. It is designed to work with vanilla combat, Combat Extended and Yayo's Combat 3. It has also been used with about a hundred other mods, without any problem found.

**Allow Tool** is optional but recommended, to haul corpses urgently. The [original](https://steamcommunity.com/sharedfiles/filedetails/?id=761421485) does not declare support for RimWorld 1.7 yet, so [Allow Tool (1.7 Unofficial)](https://steamcommunity.com/sharedfiles/filedetails/?id=3858930592) is the safer choice. Use only one of them, before or after Smart Hunter in the mod list.

These mods have not been tested, and could cause problems:

- [Automatic Hunting](https://steamcommunity.com/sharedfiles/filedetails/?id=3340648302) and [Hunting Squad](https://steamcommunity.com/sharedfiles/filedetails/?id=1771088625) give hunts by themselves: a hunter could start hunting a prey that is left again and again.
- [Just A Flesh Wound](https://steamcommunity.com/sharedfiles/filedetails/?id=2260055393) and [More Injuries](https://steamcommunity.com/sharedfiles/filedetails/?id=3348840185) change bleeding or its effects: the estimated time could be less accurate.

With **Zoology: Realistic Animal Overhaul**, a prey that hunters leave can lick its wounds and recover. Hunters then hunt it again. To avoid this, turn off "Enable wound licking" in Zoology's settings.

## Installation

1. Install [Harmony](https://github.com/pardeike/HarmonyRimWorld), and optionally a version of Allow Tool (see [Compatibility](#compatibility)).
2. Download the zip from the [releases](https://github.com/guillaume-gc/rimworld-smart-hunter/releases), and unzip it.
3. Copy the `SmartHunter` folder into the game's `Mods` folder. To update the mod, delete the old folder first.
4. Enable Harmony, then Smart Hunter, in the mod list. If you use Allow Tool, enable it too, with the mods it requires.

If the game was running, restart it.

## Known issues

- A wounded prey can leave the map before it is downed, although this was rare in tests. It is then lost, as in the vanilla game when a wounded animal escapes. A lower threshold makes this less likely, because hunters shoot longer.
- With Allow Tool, a corpse to haul urgently is also allowed, even far from the colony: undrafted pawns can go and get it in a dangerous place, during a raid or an infestation for example. Keeping only prey designated for hunting avoids most of these trips. Insectoids are off by default to avoid those to an infestation.
- With Allow Tool, its alert about missing storage is shown when no storage accepts these corpses.

## Ideas for later

- Hunt the prey again if it comes too close to the edge of the map, so it cannot escape.
- Exceptions per species or danger level.

## Use of AI

This mod was written with the help of an AI assistant. The code has been reviewed by its author, and is checked by automated tests and by [tests in game](Docs/test-results.md). No generative AI art was used.

## License

[MIT](LICENSE)

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
