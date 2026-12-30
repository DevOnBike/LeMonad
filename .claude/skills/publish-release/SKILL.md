---
name: publish-release
description: Release a new version of DevOnBike.LeMonad to NuGet.org - version bump, verification, merge, the Trusted Publishing workflow, post-publish checks and the git tag. Use when the user asks to release, publish or ship a version.
argument-hint: "[version]"
---

# Publish a release

The publish itself runs on GitHub through Trusted Publishing. Nothing here needs an API key, and every
step that acts outside the repository waits for the word of the owner.

## Steps

1. **Version.** Set `<Version>` in `Sources/Main/Main.csproj`. The bump follows behaviour
   (`.claude/rules/release.md`): patch = no observable change, minor = new API or documented edge-case
   behaviour change, major = consumers must change code (ask first). With an argument, use `$ARGUMENTS`.

2. **The package content is current.** `README.md` (packed) describes the surface being released;
   `CLAUDE.md` matches. `CHANGELOG.md` has a section for the version, with today's date in place of
   "unreleased". `dotnet pack Sources/Main/Main.csproj -c Release` succeeds and names the new version in
   the nupkg file name.

3. **Verify:** the `/verify` skill — Release, zero warnings, both frameworks green.

4. **Get it onto `main`.** The publish workflow runs from `main`: commit, push and merge the release
   changes first (each push only after the word of the owner). CI must be green on the release commit.

5. **Run the workflow.** `publish-nuget.yml`, manual dispatch:

   ```powershell
   gh workflow run publish-nuget.yml --repo DevOnBike/LeMonad
   gh run watch --repo DevOnBike/LeMonad
   ```

   It exchanges the job's OIDC token for a short-lived key (`NuGet/login@v1`, secret `NUGET_USER` only)
   and pushes the package. A `403` here usually means the Trusted Publishing policy on nuget.org does not
   match the repo or the workflow file name — say so instead of reaching for an API key.

6. **Confirm the publish.** The web UI indexes late; the flat container is the truth:

   ```powershell
   curl -s https://api.nuget.org/v3-flatcontainer/devonbike.lemonad/index.json
   ```

   The new version in that list means the publish worked, even when nuget.org does not show it yet.

7. **Tag.** On the released commit of `main`:

   ```powershell
   git fetch origin main
   git tag vX.Y.Z <released-commit-sha>
   git push origin vX.Y.Z
   ```

8. **Report:** version, released commit, workflow run result, flat-container confirmation, tag. Offer a
   GitHub Release with notes as the optional next step; do not create one unasked.
