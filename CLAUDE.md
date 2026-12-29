# CLAUDE.md

Smart Hunter is a RimWorld mod that makes hunting and slaughtering smarter, with features that can each be turned off. Its principles are described in `README.md`, and its expected behavior in `Docs/behavior.md`.

## Rules

- Before proposing or adding a feature, check that it fits the "Philosophy" section of `README.md`. If it does not, say so first.
- Only implement what `Docs/behavior.md` describes. Items under "Ideas for later" in `README.md` are not in scope until the user moves them. When the user asks for a new behavior, update that file in the same change.
- Keep it simple (KISS): choose the simplest solution that meets the need, for the player as well as in the code.
  - Each rule, setting or special case makes the mod harder to understand and to maintain: only add one when nothing simpler meets the need.
  - Reuse what the game, or a mod that the feature already relies on, provides before making something new: its jobs, designations, UI and textures. For example, people run away from a fatal cut with the game's own reaction to grenades, and corpses are hauled urgently with Allow Tool's designation.
  - When the player can avoid a problem, prefer a short warning to a mechanism that prevents it.
  - Before presenting a design or a change, look for what can be removed from it.
- Keep the rules of this file as short as possible: merge, shorten or remove rules before adding one.
- No game files, decompiled game code or other mods' assets are committed to this repository.
- Before changing or adding a Harmony patch, read `Docs/game-internals.md`. After an update of RimWorld, Combat Extended or Yayo's Combat 3, check the facts you rely on against the current code before using them, and update that file when something changed or when you learn something new.

## Performance and reliability

These two always come first. When another convention conflicts with them, they win, and a comment says why.

- Know how often the code runs. Treat as a hot path anything that runs every tick, for every job, or for each creature when a colonist looks for work. For example:
  - The conditions added to a job, checked every tick for every hunter, and `Hediff_FatalCut.TickInterval`.
  - The patch of `JobDriver.SetupToils`, which runs for every job in the game.
  - The patches of `HasJobOnThing`, for hunting and for slaughter, and what they call, such as `SlaughterSpot.Find`.
- In a hot path, do not allocate memory: no LINQ, no boxing, no string building, no closure created on each call. Check the cheapest conditions first, and return as soon as the answer is known.
- Compute once, at startup, what does not change during a game, such as values read from defs.
  - Read values from the game rather than copying them. When a value has to be copied, add it to `GameValueCheck`, which warns at startup if the game changes it.
- An error in a patch can break hunting for the whole colony. Handle what the game or another mod can leave missing (a despawned prey, a hunter without equipment, a def without stages), and fall back to the vanilla behavior.
- Do not hide errors with an empty or catch-all `catch`: handle the case that causes them, so that real problems still reach the log. A `catch` that cleans up and rethrows is fine.
- Prefer a Harmony postfix to a prefix that skips the original method or to a transpiler, to stay compatible with other mods and with game updates.

## Tests

- After a code change, build the mod and run the unit tests before saying that it is done.
- Cover each rule and edge case of `Logic/` with a unit test, and check changes to patches in game with `Docs/manual-tests.md`.
- Test that a feature works, and also that it does not break what already existed. For each setting, the unit tests or the manual tests also cover the same situation with the setting off, and the cases that the feature must leave unchanged. A new manual test also gets its button in the test tools.
- Keep the number of manual tests reasonable. Only add one for something important that the player can see, or that has a serious risk of bugs, and that the unit tests cannot cover.
  - Test each patch or game mechanism once in game, not each variation of it: the unit tests cover the variations.
  - The result is clear within about a minute, without relying on luck or on reading the log.
  - Combine checks that share a situation.
  - Run a test with both Combat Extended and Yayo's Combat 3 only when combat matters to it. Otherwise, run it once.
  - When adding a test, review the list, and merge or remove those that have become redundant.
  - The whole list takes about 30 minutes at most.
- Only test what this mod decides, not the logic of another mod, even where this mod follows it. For example, test whose corpses the setting marks to be hauled urgently, but not which corpses Allow Tool accepts, such as one already stored, in a place not discovered yet, or forbidden.

## Conventions

- Code, comments, docs and commits are in English.
- Use the words defined in `Docs/glossary.md`, in code, comments, docs and UI text: one word per concept, and one concept per word. When a new concept needs a word, add it there.
- Name a class after what it does. In `Logic/`, the class that holds the rules of a feature ends with `Decision` (`UrgentHaulingDecision`). The class that connects it to the game is named after the feature, without `Rules` (`UrgentHauling`).
- A text shown to the player says what happens or what to do, and why, in a few short, straight sentences, without explaining how the mod works or what is obvious on screen.
  - Not "To reserve a spot, away from anything that can burn, for the animals whose explosion starts fires.", but "Make sure exploding animals are slaughtered in a safe spot."
  - Start an item's description with what the player uses it for.
  - Say what a mark, such as a circle, stands for, and where its value comes from.
  - When a button changes what the player chose, end its tooltip with a line saying so, such as "Replaces your current selection."
  - Use the game's own names for animals and items, in each language.
  - Show each new or changed text to the user, in English and French, and use the user's wording when they give one.
- Apply every change to the texts of `Languages/` to both English and French, in the same commit: a text that is added, reworded or removed in one is also added, reworded or removed in the other.
- Keep `README.md` short: what the mod does, in a sentence or two for each feature, and what players need to know before installing it. The rules, special cases and settings of each feature go in `Docs/behavior.md`.
- Leave minor details out of both, such as the version shown in the settings, or a button that is greyed out: when they need checking in game, they belong in `Docs/manual-tests.md`.
- Split calculations that combine several concepts into explaining variables: one step per line, each result named after what it means, with its unit when it has one (`bloodLossLeft`, then `daysLeft`).
- Commits follow [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): message`, one intention per commit, no body.
- Versions follow [Semantic Versioning](https://semver.org/): major when an update breaks something for existing players, such as their saves or settings; minor for new features; patch for fixes only.
- Never add a `Co-Authored-By` trailer or any other Claude attribution to commit messages or pull request descriptions.
- Only commit when the user asks.

## Development

@CONTRIBUTING.md

Before preparing a release or a Workshop upload, read `Docs/release.md`.
