# Behavior

How each feature of Smart Hunter works, with its special cases and its settings. [README.md](../README.md) gives an overview.

## Leave a prey that is bleeding out

For example, with the default threshold of 6 in-game hours, a prey expected to be downed in 5 hours is left. A prey expected to be downed in 10 hours is still hunted.

### How a hunt goes

1. During a hunt, the mod estimates how long the prey has before blood loss downs it, from its current blood loss and bleed rate.
2. Once this time is below the threshold, the hunter stops the hunt and moves on to another prey or to other work.
3. No hunter hunts this prey while its time stays below the threshold. If its bleeding slows down and the time rises above the threshold, it can be hunted again.
4. Once the prey is downed, a hunter comes back to kill it, as in the vanilla game, unless the setting to [let it die](#let-a-downed-prey-die-from-blood-loss) is on. This can happen earlier than estimated, because of pain or other injuries.

The prey keeps its hunting designation until it dies, so its corpse is not forbidden and haulers bring it back.

### Force hunt

When the player right-clicks a prey that is left, with a hunter selected, the menu offers to force its hunt, and says in about how long it will be downed or die. This hunt does not stop because the prey is bleeding out: the hunter shoots the prey until it is downed, then kills it.

A hunt that the player prioritizes before the prey is left is a normal hunt: the hunter still stops once the prey is bleeding out.

### Special cases

- **Downed prey**: hunted and killed, whatever its estimated time, unless the setting to [let it die](#let-a-downed-prey-die-from-blood-loss) is on.
- **Minor bleeding**: too weak for blood loss to grow, so the prey is never expected to be downed. It is hunted as in the vanilla game.
- **Prey that blood loss cannot kill**, such as a dryad: it bleeds, but its blood loss never grows. It is hunted as in the vanilla game.
- **Hostile prey**, such as an animal that turned on the hunter after being wounded: never left. The hunter keeps shooting it until it comes close enough for the hunter's hostility response to make them flee.
- **Hunter without a ranged weapon**, such as a melee hunter with Combat Extended: hunts as in the vanilla game, since no ammunition is used.
- **Burst**: when the hunter stops, the aimed shot is cancelled, but a burst already being fired is not interrupted. Some ammunition can therefore still be wasted.
- **Prey that licks its wounds**, with the mod Zoology: Realistic Animal Overhaul: its bleeding can stop before it is downed. It is then hunted again. The settings show a warning when Zoology is enabled.

## Let a downed prey die from blood loss

This feature is off by default. It works whether or not hunters leave a prey that is bleeding out.

When it is on, hunters do not kill a downed prey that blood loss is expected to kill, however long this takes: the threshold does not apply. A hunter whose prey is downed during the hunt stops, and moves on to another prey or to other work.

The prey keeps its hunting designation until it dies, so its corpse is not forbidden and haulers bring it back. Until then, the player can still choose to [force its hunt](#force-hunt): the hunter then comes to kill it.

### Special cases

- **Prey that is not bleeding, only has minor bleeding, or that blood loss cannot kill**, such as a dryad: killed as in the vanilla game, since blood loss would never kill it. This also applies if its bleeding slows down while it is left.
- **Hunter without a ranged weapon**: leaves a downed prey too.

## Haul corpses urgently

This feature needs [Allow Tool](../README.md#compatibility). Without it, corpses are hauled as in the vanilla game.

When an animal dies on the map, its corpse is marked to be hauled urgently, so colonists haul it before other work. The corpse is also allowed, even where the game would forbid it, such as outside the home area.

By default, this applies to every animal except insectoids, whatever the cause of its death. In the settings, a checkbox turns this on or off for each of these groups:

- **Prey designated for hunting**, whatever the creature is.
- **Other wild animals**: those not designated for hunting.
- **Animals of the colony**.
- **Insectoids**, such as those of an infestation. Off by default, because colonists would go and get their corpses near the hives.
- **Animals of other factions**, such as visitors or raiders.

With all of them off, this feature is off.

By default, rotten animals are not hauled urgently, since they give no meat or leather. Colonists haul them as in the vanilla game. This also applies to a corpse that rots while it waits to be hauled: it is then no longer hauled urgently, but it stays allowed, even outside the home area. Two checkboxes turn this off, for every rotten animal or only for those that rot before they are hauled.

### Special cases

- **Wild man designated for hunting**: counts as a prey designated for hunting.
- **Insectoid of the colony**: counts as an animal of the colony. An insectoid designated for hunting counts as a prey.
- **Corpse already in its best storage, or in a place not discovered yet**: not marked.
- **Animal that is already rotten when it dies**, which can happen after toxic buildup or scaria: not marked, unless rotten animals are hauled urgently too.
- **Animal's corpse that you marked yourself with Allow Tool**: also loses its mark if it rots before it is hauled, unless "Also cancel urgent hauling when a corpse rots before it is hauled" is off. Mark it once it is rotten to have it hauled urgently.

## Slaughter exploding animals safely

In the vanilla game, a handler slaughters a boomalope or a boomrat like any other animal, and is caught in the explosion. With this mod, the handler has time to get away.

### How a slaughter goes

1. If a [slaughter spot](#slaughter-spot) is available, the handler brings the animal there. Otherwise, the animal is killed where it stands.
2. The handler gives the animal a fatal cut, which downs it immediately.
3. The handler and everyone nearby run away, and stay away until the animal is dead. The handler waits for that before doing anything else, queued orders included.
4. The animal dies from the cut about 10 in-game minutes later, and explodes.

The fatal cut does not reduce the meat and leather. It is final: cancelling the slaughter afterwards does not save the animal.

### Special cases

- **Animals kept close together**: without a slaughter spot, the explosion can burn the animals nearby, and make others explode. Animals do not run away, only people do. Use a slaughter spot to avoid this.
- **Handler with little room to get away**: keeps looking for somewhere else while the explosion can reach them. A handler who is shut in with the animal stays there: open a door.
- **Colonist who is drafted, or following another order from the player**: does not run away.
- **Toxalope**, which releases toxic gas instead of exploding: slaughtered in the same way.

## Slaughter spot

The slaughter spot is where handlers bring animals to slaughter them. It is optional, free, and placed like a building, from the Misc tab of the Architect menu.

A new spot accepts every animal. Its Animals tab lists them, to choose which ones are killed there. A button selects only the exploding animals.

The handler leads the animal to the closest available spot that accepts it, or carries it if it is downed. Only one animal is killed at a time on each spot: place several to go faster. A spot is not available either while something is burning nearby.

When no spot is available, the animal is slaughtered where it stands. A setting makes it wait for a spot instead: the right-click menu then says why it waits.

### Exploding animals

Place the spot away from anything that can burn, on bare stone or concrete for example. The circle around it shows how far the explosion of a boomalope reaches.

A corpse left on a spot does not make it unavailable. Keep the other animals away from the spot: the explosion could make them explode too.

When you place the spot, a message warns you if exploding animals are in the same pen, or if there are burnable materials near the spot.

### Special cases

- **"Slaughter exploding animals safely" turned off**: exploding animals are still brought to the spot, but killed at once.
- **Animals added by a mod after the spot was placed**: not accepted until you select them in its tab.

## Settings

They are in Options > Mod options > Smart Hunter.

| Setting | Default | Effect |
|---|---|---|
| Leave a prey that is bleeding out | On | When off, hunters shoot every prey until it is downed or dead, as in the vanilla game. |
| Threshold | 6 in-game hours | A prey is left when its estimated time is below this value. A higher value makes hunters stop earlier. |
| Also take into account when the prey is downed | On | When off, the time is estimated until the prey dies from blood loss instead, so hunters shoot longer. |
| Let a downed prey die from blood loss | Off | When on, hunters do not kill a downed prey that blood loss is expected to kill. |
| Haul urgently, when they die | All on, except insectoids | One checkbox for each group of animals whose corpses are hauled urgently: prey designated for hunting, other wild animals, animals of the colony, insectoids, and animals of other factions. |
| Do not haul rotten animals urgently | On | When off, corpses are hauled urgently even when they are rotten. |
| Also cancel urgent hauling when a corpse rots before it is hauled | On | When off, a corpse that was fresh when it was marked is hauled urgently even once it is rotten. |
| Slaughter exploding animals safely | On | When off, exploding animals are killed at once, as in the vanilla game. |
| Wait for an available slaughter spot | Off | When on, an animal waits while no slaughter spot that accepts it is available, instead of being slaughtered where it stands. |
