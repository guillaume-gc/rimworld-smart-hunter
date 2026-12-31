# Manual tests in game

The unit tests cover the hunting logic on its own. These tests check what they cannot: that the patches reach the game, and that the game, Combat Extended and Yayo's Combat 3 behave as [game-internals.md](game-internals.md) says.

Run them before a release, and after an update of RimWorld, Combat Extended or Yayo's Combat 3. Write the results in [test-results.md](test-results.md).

## Setup

- Mods, in this order: Harmony, then Combat Extended or Yayo's Combat 3 (with its ammunition setting on), then Smart Hunter. Run tests 1 to 3, 6, 7 and 9 with each of the two, since they depend on combat. Run the others once, with either. Add Allow Tool for tests 4, 10 and 11, and disable it for test 5.
- Development mode on. Keep the debug log open (the bug icon): nothing may log an error, and Smart Hunter may not log a warning. At startup, a warning about a value that RimWorld may have changed means that this value has to be checked in the game's code before going on.
- Launching the game with the `-quicktest` argument starts a new test colony directly, without the menus.
- Open the test tools with the button in the mod's settings (Options > Mod options > Smart Hunter).

## Tests

Each test runs with one button of the test tools: press them in order, and check each result before starting the next test. The button resets everything, sets up the situation near the hunters just before what the test checks, sends the hunters to work, and shows the expected result in the window. Only some tests need more: tests 3, 7, 13 and 17 need saving and loading, tests 7 and 15 need the right-click menu, and test 17 needs the tab of the slaughter spot.

Tests 4, 5, 10 and 11 check the mark of the corpse themselves: the window says whether they passed. In test 5, any mark on the corpse is a failure. The rest of what they describe is to be checked by eye.

Hunters stop whatever they are doing, and one of them starts to hunt at once if the game and the mod allow it. Only one hunter hunts a given prey: the others may wander or do other work.

The tests run one at a time, because they share the hunters and the test settings. These replace the player's settings during the tests, start from the default values, and are never saved. The player's settings apply again once the test tools are closed or the mod's settings are opened, which also ends the running test. Use at least one hunter, and a map with a stockpile that accepts corpses for tests 1 and 4.

In a creature's Health tab, the game only shows the time until death, which is much longer.

1. **Not hunted until downed.** No hunter takes the prey. Right-click it with a hunter selected: the menu offers to force its hunt, because it "will be downed in less than 1 hour". Do not choose it. One hour later it is downed: a hunter finishes it off and carries it to storage.
2. **Hostile prey still shot.** The hunters keep shooting the prey although it is bleeding out, until it comes close enough to make them flee.
3. **Loading a save.** The game pauses as soon as a hunter hunts the prey: save, load that save, then unpause. The hunter goes on hunting, then stops at the first wound, or after half an hour at most, and moves on to other work. The prey keeps its hunting designation. Keep the window open until you load the save. Loading closes it without ending the test: do not open the mod's settings before the end, because this would apply the player's settings again.
4. **Prey hauled urgently.** Only "Prey designated for hunting" is checked. The prey dies by itself after 1 second. Its corpse is marked to be hauled urgently, and a colonist carries it to storage before other work. The mark is then gone.
5. **No urgent hauling without Allow Tool.** Only runs when Allow Tool is disabled. Every group is checked. A wild animal dies by itself after 1 second. Nothing else happens: its corpse is not marked, it is hauled or left as in the vanilla game, and the debug log has no error. In the mod's settings, the checkboxes under "Haul urgently, when they die" and the two settings about rotten animals below them are greyed out.
6. **Downed prey left to die.** The setting "Let a downed prey die from blood loss" is turned on. No hunter comes to kill the prey, which is already downed. Right-click it with a hunter selected: the menu offers to force its hunt, because it "will die in less than 1 hour". Do not choose it. One hour later it dies from blood loss, and its corpse is not forbidden.
7. **Force hunt.** No hunter takes the prey. Right-click it with a hunter selected, and choose "Force hunt elk (will be downed in about 3 hours)", whose tooltip explains why hunters leave this prey. The game pauses as soon as the hunt starts: save, load that save, then unpause. The hunter hunts the prey until it is downed, then finishes it off. Keep the window open until you load the save.
8. **Prey without blood loss.** Needs the Ideology expansion. As test 6, but the prey is a dryad, which bleeds but would never die from it: a hunter comes to finish it off.
9. **Prioritized hunt stops.** A hunter is ordered to hunt the prey, which is not bleeding out yet. The hunter shoots it, then stops as in test 3, although it was an order.
10. **Rotten animal not hauled urgently.** The setting "Do not haul rotten animals urgently" is turned on, as it is by default. A wild animal, not designated for hunting, dies by itself after 1 second with a high toxic buildup, so its corpse is already rotten. Its corpse is not marked to be hauled urgently. It is hauled or left as in the vanilla game.
11. **Animal that rots before it is hauled.** The setting "Also cancel urgent hauling when a corpse rots before it is hauled" is turned on, as it is by default. A wild animal dies at once, and its corpse is fresh: it is marked to be hauled urgently. After 2 seconds, it rots by itself: the mark is then gone. A colonist who was already on the way still hauls it.
12. **Exploding animal: fatal cut.** A colonist gives a boomalope of the colony a fatal cut: it is downed at once, and the colonist runs away, then waits, with "getting away from boomalope" as their activity. About 7 seconds later at normal speed, it dies and explodes. Only then does the colonist do something else. Nobody is hurt, no letter is sent, and its corpse, if it did not burn, is not forbidden. With Ideology, the window then says that the test passed: the game counted a slaughter. The explosion can start a fire: run tests 12 to 15 away from the base.
13. **Exploding animal: ordered.** A colonist is ordered to slaughter the boomalope, then to equip the knife next to it. Once the boomalope is downed, the colonist runs away, with "getting away from boomalope" as their activity, and the game pauses: save, load that save, then unpause. The colonist waits until the boomalope explodes, and only then equips the knife. Nobody is hurt. Keep this window open until you load the save.
14. **Exploding animal: setting off.** As test 12, but the setting "Slaughter exploding animals safely" is turned off: the colonist kills the boomalope at once, as in the vanilla game, and is caught in the explosion.
15. **Slaughter spot.** The setting "Wait for an available slaughter spot" is turned on. Two boomalopes of the colony are to be slaughtered, and a slaughter spot is placed nearby. A colonist leads one of them to the spot on a rope, gives it a fatal cut there, and runs away. After the explosion, right-click the other one with a colonist selected: it cannot be slaughtered while something burns near the spot, and the menu says why.
16. **Slaughter spot: ordinary animals.** As test 15, with two elk, one of them downed. A colonist leads the healthy one to the spot and kills it at once, as in the vanilla game, without running away. Only then, a colonist carries the downed one to the spot and kills it there too. No letter is sent.
17. **Slaughter spot: choice of animals.** An elk of the colony is to be slaughtered, a slaughter spot is placed nearby, and the game is paused. This test checks the Animals tab, so make the choice yourself. In the tab, click "Only exploding animals". Save, then load that save: only the exploding animals are still selected. Unpause: a colonist kills the elk where it stands, not on the spot.

Tests 4, 10 and 11 need Allow Tool. When a corpse is not marked, a colonist may still haul it, as in the vanilla game.

No button tests the checkboxes themselves, because the tests use their own settings. With Allow Tool enabled, restore the default settings, change every setting of the mod, starting from the bottom because some settings hide others, then restart the game: each one is as you left it. "Restore the default settings" then sets them all back.

No button tests the warnings of the slaughter spot, which are shown when it is placed by hand: place one (Architect > Misc) in a fenced pen with a boomalope and some wood. Messages warn that animals that explode are in the same pen, and that there are burnable materials nearby.

After a change to the texts, also look at the mod's settings and at the test tools in French: every text has to fit. A unit test already checks that no text is missing.

## Options

### Mod settings

- **Version**: in small grey text under the mod's name, the same as `modVersion` in `About/About.xml`.
- **"Leave a prey that is bleeding out"**: on by default. Off, hunters hunt every prey as in the vanilla game, and the next two settings are hidden. It applies at once, including to hunts in progress.
- **"Stop hunting a prey expected to be downed by blood loss within … in-game hours"**: the threshold, from 0.25 to 12 hours in steps of 0.25, 6 by default. A higher value makes hunters leave a prey earlier and saves more ammunition; a lower value makes them shoot longer. It applies at once, including to hunts in progress.
- **"Also take into account when the prey is downed"**: on by default. Off, the threshold is compared with the time until the prey dies from blood loss, so hunters shoot longer. A prey is usually downed long before it dies: unless it bleeds very fast, it is downed, then finished off, before it can be left. It applies at once.
- **Warning about Zoology**: only shown when Zoology: Realistic Animal Overhaul is enabled and "Leave a prey that is bleeding out" is on. The buttons at the bottom of the window stay visible.
- **"Let a downed prey die from blood loss"**: off by default, and shown whether or not "Leave a prey that is bleeding out" is on. On, hunters do not kill a downed prey that blood loss is expected to kill. It applies at once, including to hunts in progress: a hunter walking up to a downed prey stops.
- **"Haul urgently, when they die"**: a checkbox for each group: prey designated for hunting, other wild animals, animals of the colony, insectoids, and animals of other factions. All are checked by default, except insectoids. It applies to the animals that die from then on. Without Allow Tool, they are greyed out, clicking a checkbox does nothing, and a message says that Allow Tool is needed.
- **"Do not haul rotten animals urgently"**: on by default. On, a corpse that is already rotten when the animal dies is not marked. Off, rot changes nothing, and the next setting is hidden. It applies to the animals that die from then on. Without Allow Tool, it is greyed out like the checkboxes above it.
- **"Also cancel urgent hauling when a corpse rots before it is hauled"**: on by default. On, a marked corpse loses its mark when it rots. Off, it keeps it. It applies to the corpses that rot from then on: changing it neither adds nor removes the mark of a corpse that is already rotten. Without Allow Tool, it is greyed out too.
- **"Slaughter exploding animals safely"**: on by default. Off, exploding animals are slaughtered as in the vanilla game. It applies to the slaughters that start from then on.
- **"Wait for an available slaughter spot"**: off by default. Off, an animal is slaughtered where it stands when no slaughter spot is available. It applies to the slaughters that start from then on.
- **"Restore the default settings"**: sets every setting of the mod back to its default, at once and without asking.
- **"Open the test tools"**: opens the window below, after a warning that is only shown once until a save is loaded. It is only shown in development mode, as its tooltip says, and greyed out outside a game with a map.

### Test tools

Only the close button closes the window, not Escape or Enter, because closing it ends the running test. After a test that changes settings, such as test 6, the mod's settings show the same values as before the test, also after restarting the game.

- **"Reset everything"**: removes the animals and the weapons that the tools added, and every wild animal of the map, so that hunters have no other prey; the animals of the colony stay. It sets the time to 6 in the morning of the same day, the hour at which a new game starts, so that the day never changes. It heals every colonist (their implants stay), ends their mental breaks and gives them the default schedule. It also applies the mod's default settings while the test tools are open, without changing the player's, and sets up every colonist that can hunt, selected or not. They get hunting at the highest priority, shooting and melee skills of 20 so that they rarely miss, a bolt-action rifle if they have no ranged weapon (they drop any other weapon), a full weapon, and all their needs filled, so that they hunt instead of eating or sleeping. With Combat Extended, they also get three magazines in reserve, or 30 pieces of ammunition for a weapon without a magazine. A message says what was done, or why there is nothing to test. After loading a save, the weapons given before and the corpses of the animals are no longer known, and stay in the game. The skills are never set back.
- **"Back to the settings"**: closes the test tools and opens the mod's settings, which pause the game. This ends the running test, and shows the player's settings, not those of the test. Closing the settings returns to the game.
- **"Spawn a peaceful prey"**: spawns a healthy elk designated for hunting, on the next clicked cell, and sends a hunter that is not already hunting, healed first if they are downed or in a mental break. An elk never turns manhunter when hurt. The tests use elk too.
- **"Spawn a hostile prey"**: the same with a manhunter muffalo, which attacks the colonists. Test 2 uses one that is bleeding out.
- **"Spawn a dangerous prey"**: the same with a muffalo that is not hostile yet. Each wound can turn it manhunter, as in the vanilla game, but this is not certain: the hunters' shooting skill of 20 makes it rarer, the more so when their animals skill is high.
- **"Spawn a neutralized prey"**: the same with a muffalo that never moves from its cell, although it may turn around, and never turns manhunter, even when hurt. After loading a save, it still cannot move, but it can turn manhunter again.
- **"Clean up blood"**: removes the blood on the ground of the whole map, at once. A message says how many stains were removed. What mechanoids leave is not blood, and stays.
- **The buttons of the tests**: see [Tests](#tests). They change the weapons of the hunters and the test settings when the test needs it: "Reset everything" applies the default settings and takes back the weapons given. A test that needs a missing mod, or a mod to be disabled, is greyed out, and its tooltip says why.
