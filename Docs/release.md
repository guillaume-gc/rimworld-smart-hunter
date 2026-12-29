# Release

Releases are built by GitHub Actions (`.github/workflows/release.yml`) when a version tag is pushed. There are two kinds:

- **Pre-release**, such as `1.5.0-beta.1`: a test version, which is not sent to the Steam Workshop. Any version with a suffix is one.
- **Release**, such as `1.5.0`: the version sent to the Steam Workshop.

`modVersion` in `About/About.xml` is the only place where the version is written, suffix included.

1. Except for a pre-release, run the tests of [manual-tests.md](manual-tests.md). Write their results in [test-results.md](test-results.md).
2. Check that [CHANGELOG.md](../CHANGELOG.md) has a complete section for the new version (`## 1.5.0` for `1.5.0-beta.1` too), and that the description in `About/About.xml` matches the features in `README.md`.
3. Set the new version in `modVersion` in `About/About.xml`, and commit it.
4. Tag that commit with the same version, as an annotated tag, and push it with the branch:

   ```sh
   git tag -a v1.2.3 -m "v1.2.3"
   git push --follow-tags
   ```

`--follow-tags` only pushes annotated tags that point to the pushed commits, so local lightweight tags stay local. GitHub does not trigger workflows when more than three tags are pushed at once.

The workflow fails if the tag does not match `modVersion`. Otherwise it builds the mod, packages `About/`, `Defs/`, `Languages/`, `Textures/`, `LICENSE` and `1.7/Assemblies/SmartHunter.dll` into `SmartHunter-1.2.3.zip`, and creates the GitHub release. Its notes link to `CHANGELOG.md`, except for a pre-release, whose notes only say that it is for testing.

The Steam Workshop upload is manual:

1. Remove the development link from the game's `Mods` folder, so that the game does not see two mods with the same package id.
2. Unzip the release into the `Mods` folder, turn on development mode, and upload it from the mod list. Use the entry of this version in [workshop-changelog.txt](workshop-changelog.txt) as the change notes. Write this entry first, with everything in `CHANGELOG.md` that players can notice since the last upload, and commit it.
3. If the features, compatibility or known issues in `README.md` changed, update [workshop-description.txt](workshop-description.txt), which uses Steam's formatting tags, and commit it. After the first upload, and whenever this file changes, paste it as the description of the Workshop page.
4. The first upload creates `About/PublishedFileId.txt` in the unzipped copy. Copy it into the repository and commit it, so later uploads update the same Workshop item.
5. Remove the unzipped copy and put the development link back.
