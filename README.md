# Geurts Game Forge BigBang

The Steam API through Steamworks.NET 2025.164.1 is mandatory alongside Odin Inspector and Quantum Console. BigBang verifies it before both installation and existing-God handoff, while preserving existing packages. See [Steam preparation](Documentation~/SteamPreparation.md). Local verification needs no native Steam session or release pipeline.

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

Version **0.8.8**. Independent Windows Editor installer for Unity **6000.6.3f1 or newer**. Its [Commandments handoff](Documentation~/CommandmentsHandoff.md) uses the public API 1.1 in God 0.34.0 or later.

BigBang prepares licensed prerequisites, resolves the latest published compatible God release from its official Git repository and installs its exact commit, verifies package identity and compilation, and offers an explicit God handoff. It compiles before God, Odin Inspector, Quantum Console, Input System, uGUI or TextMesh Pro is installed, including with a stale `ODIN_INSPECTOR` symbol.

**Check prerequisites** checks local libraries and compilation. **Get Latest Git Source** separately reads the official God repository's stable release tags, including after a script reload. **Install God** checks again, verifies package identity/version and Unity compatibility, then freezes the exact commit before installation. Opening/restoration stays offline. Failed resolution blocks installation without falling back to an old bundled target. Existing God installations remain preserved.

The minimum compatibility profile is God **0.27.0**; the Commandments migration native checks installed and handed off published God **0.28.0**, using Odin Inspector **4.0.5.1** and Quantum Console **2.6.7** on Unity **6000.6.3f1**. Future compatible God releases are discovered without updating BigBang. See the [getting-started guide](Documentation~/GettingStarted.md), [architecture](Documentation~/Architecture.md) and [validation evidence](Documentation~/Validation.md).

Open **Tools > Geurts Game Forge > BigBang** and follow the six steps: **1. Install required libraries â†’ 2. Install required Steam API â†’ 3. Verify all prerequisites â†’ 4. Get latest God source â†’ 5. Install and verify God â†’ 6. Continue with God**. Opening displays local state only. Red borders mean action required, Orange means waiting/checking, and Green means verified complete. Each border has a written status; collapsed steps retain their result and explanation.

BigBang owns initial installation and the separately confirmed BigCrunch whole-Forge uninstall. God owns runtime initialization, `SCN_BigBang`, ongoing package management and later project setup. God 0.29.0 includes the Commandments Editor service; the passive Companion adapter is only for existing integrations. BigBang does not configure scenes, Build Profiles, project Git, optional bricks or game design.

The package is at the repository root. In Unity Package Manager's **Install package from git URL**, use the current compatible BigBang release's immutable source from the [Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Git and access to this private repository are required.

This release is a preparation preview. The matching validation record states the exact automated and desktop scope. Earlier appearance evidence retains its historical scope; native Steam, physical-device and untested display environments remain unverified. Commercial assets are acquired separately, and consumer installation remains explicit.

Current Editor adoption gives every step a labelled boxed foldout with written status and an icon even when closed. Required source/installation/handoff/cancellation controls and operation failures remain outside the body scrolling. Rebuilding retains expansion state; reload/shutdown releases only this window's callbacks/schedule. Unexpected explicit-action failures are retained inline independently of Unity logging. Small installer navigation stays one coherent workflow; tabs add no benefit. See the [current acceptance record](Documentation~/AIUsabilityValidation.json) for this release and the [historical authoring record](Documentation~/AuthoringValidation.md) for earlier evidence. No acquisition or installation starts merely by opening. Users install updates manually.

Installed registry and Unity module versions are reviewed as exact retained entries. The confirmed batch writes those entries to Packages/manifest.json; indirect dependencies can become direct entries. This prevents a lower manifest minimum from downgrading a library after God is removed. Existing Git/local source entries remain unchanged, and the dry run and final graph must retain every non-Forge package identity and version.


## Operation-state writes

BigBang saves a complete adjacent temporary record before replacing its committed state. Windows error 1175 can occur briefly while a file watcher holds the previous record. This release rechecks storage paths and retries only that replacement, at most five attempts with 20 ms between attempts. It never deletes the committed record or repeats a package request. Persistent and other errors remain visible and block installation. After adopting this release and its script reload, choose **Check prerequisites**, then **Get Latest Git Source** to reconcile existing God without reinstalling it. See the [storage contract](Documentation~/Architecture.md#operation-state-persistence).

## Unity minimum

Unity **6000.6.3f1 is the minimum**, with newer Editors accepted. Record the exact Editor and dependency graph actually tested; version eligibility alone does not certify untested Unity releases or native services. BigBang compares complete numeric Editor versions and selects God releases against the current Editor, retaining each selected release's stricter minimum for dispatch and reload checks. Release evidence accepts the minimum or newer tested Editors.

## Historical Editor spacing in 0.8.6

BigBang and BigCrunch use one scrolling content area, including their headers and operation controls, so the 360 by 300 supported minimum retains reachable content. The six setup steps retain their written status and borders. God source lookup, installation and handoff controls sit beside their relevant steps and remain outside collapsed instructions. Long Git source fields stack label and value. Status icons retain a fixed size while their text wraps. The generated theme is maintained from the canonical God source and remains independent of God and vendor assemblies. See [Editor layout](Documentation~/EditorLayout.md) and the matching validation receipt.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.bigbang",
  "dependencies": {
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.imgui": "1.0.0"
  },
  "packageVersion": "0.8.8"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

## BigCrunch: uninstall Forge

Open **Tools > Geurts Game Forge > BigCrunch**, or use **Open BigCrunch** in BigBang's Help. Select **Preview removal**, review the complete package/settings list, then select **Uninstall all Forge packages and settings**. The confirmation defaults to keeping Forge; Escape cancels. Opening the window and cancelling never uninstall anything.

BigCrunch targets installed `com.geurts.gameforge.*` packages, including BigBang itself. Unity computes a dry run first. A non-Forge package that still depends on Forge, a change to a retained third-party package, or an embedded/local Forge source blocks removal with an actionable explanation. Re-preview if package inputs change. BigCrunch serializes its native request and blocks BigBang/Steam acquisition while active; other package operations must finish first.

After the confirmed request, BigCrunch verifies Unity's resolved package graph, deletes only each removed package's own `ProjectSettings/GeurtsGameForge/<package-id>.json` settings file, saves the result to `Library/GeurtsGameForgeBigBang/bigcrunch.json`, and releases the assembly reload so BigBang can disappear. Linked project/settings paths are rejected. Failed, interrupted or unknown outcomes are never automatically repeated. A running Unity request cannot be cancelled by closing the window.

Game scenes, assets, scripts, Build Profiles, project documentation, AI guides, Odin Inspector, Quantum Console, Steamworks.NET and other third-party libraries are retained. Files from embedded/local source installations are not deleted. Distributed-player saves are untouched. Removing Forge can leave missing scene/prefab components and game scripts that no longer compile; those project-owned references require manual cleanup. There is no automatic rollback, source-folder deletion or scene migration.
Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.
