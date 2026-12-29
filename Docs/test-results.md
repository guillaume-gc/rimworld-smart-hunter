# Test results

The results of the [manual tests](manual-tests.md), for each maintained version of the mod. For now, only the latest version is maintained.

Update the results before each release.

| Result | Meaning |
|---|---|
| ✅ | Passed. |
| ❌ | Failed, followed by what went wrong. |
| not run | Not tested. |
| n/a | Does not apply to this column, or not needed there. |

The vanilla game shares a column with Yayo's Combat 3, and is not tested separately. Yayo's Combat 3 keeps the vanilla hunt driver, and only adds its ammunition on top, so a test passed with it also covers the code that the vanilla game runs. Combat Extended replaces the hunt driver with its own: it needs its own results, except for the tests that do not depend on combat: these run once, with either mod. [game-internals.md](game-internals.md) describes both.

## Latest major

Tested with RimWorld 1.7.5041, Yayo's Combat 3 1.7.1 and Combat Extended.

| Test | Vanilla and Yayo's Combat 3 | Combat Extended |
|---|---|---|
| 1. Not hunted until downed | ✅ | ✅ |
| 2. Hostile prey still shot | ✅ | ✅ |
| 3. Loading a save | ✅ | ✅ |
| 4. Prey hauled urgently | ✅ | ✅ |
| 5. No urgent hauling without Allow Tool | ✅ | ✅ |
| 6. Downed prey left to die | ✅ | ✅ |
| 7. Force hunt | ✅ | ✅ |
| 8. Prey without blood loss | ✅ | ✅ |
| 9. Prioritized hunt stops | ✅ | ✅ |
| 10. Rotten animal not hauled urgently | not run | n/a |
| 11. Animal that rots before it is hauled | not run | n/a |
| 12. Exploding animal: fatal cut | not run | n/a |
| 13. Exploding animal: ordered | not run | n/a |
| 14. Exploding animal: setting off | not run | n/a |
| 15. Slaughter spot | not run | n/a |
| 16. Slaughter spot: ordinary animals | not run | n/a |
| 17. Slaughter spot: choice of animals | not run | n/a |
