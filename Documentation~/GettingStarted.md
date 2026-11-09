# Getting started with BigBang 0.9.0

Install the published **Geurts Game Forge Compatibility 0.1.0** prerequisite explicitly before this package. Compatibility is independent of God and licensed vendor assemblies. Its `Documentation~/AIUsability.md` owns exact profiles, the pre-compile host route, validation, private source preparation and separately confirmed native API-profile changes. Select prepared private Git source through the vendor's supported import or Unity Package Manager flow; then compile and validate the complete dependency graph. Opening tools never updates packages or rewrites vendor files. In BigBang, use **Set up Compatibility** in the first setup step; it runs the central read-only preflight and opens the explicit preparation UI before library imports or God installation.

Use Windows and Unity **6000.6.3f1**. BigBang is an Editor-only initial installer. God is usable without BigBang afterward.

## Install BigBang

1. Install [Git for Windows](https://git-scm.com/downloads/win), restart Unity, and ensure Unity can find Git on PATH. [Unity Git prerequisites](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/managing-packages-window/upm-ui-actions/upm-ui-giturl) apply.
2. Authenticate Git access to `Geurtsy/GeurtsGameForgeBigBang` and `Geurtsy/com.geurts.gameforge.god`. These are private repositories. Use your Git credential manager and an account with access; do not place tokens in a Git URL or project manifest. Unity Package Manager uses your Git credentials rather than your Asset Store login.
3. In **Window > Package Management > Package Manager**, select **Install package from git URL**. Copy the current compatible BigBang release's immutable commit source from the [Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). The package lives at the repository root and needs no `?path=` suffix. Keep the immutable source; do not use `main` or a development branch.
4. Open **Tools > Geurts Game Forge > BigBang**. Opening/restoration starts no downloads, purchases, imports, package requests or compilation.

This release presents six numbered setup steps and makes Steam API verification mandatory for installation and BigBang handoff. Its tested scope is recorded in the matching release evidence. Interactive visual checks are skipped at the user's direction and are not recorded as passed.

Follow the window's steps: **1. Install required libraries; 2. Install required Steam API; 3. Verify all prerequisites; 4. Get latest God source; 5. Install and verify God; 6. Continue with God.** If Odin Inspector and Quantum Console are already installed, verify them in step 3. Steamworks.NET is required even when God is already installed. Red borders mean action required, Orange means not checked/waiting/checking, and Green means that step is verified complete. The written status remains visible when a step is collapsed; unknown compilation never counts as complete.

The prerequisite form and bottom operation controls scroll independently. In a short or narrow window, scroll the form to reach Steam preparation and Help; scroll the bottom area when an expanded operation message needs more room. Disabled actions keep their current recovery reason beside them.

## Prepare prerequisites

Select **Check prerequisites** to inspect the local environment, compilation and installed packages. This check requires no remote Git lookup. Opening the window remains offline. This release requires Unity 6000.6.3f1 or newer on Windows. Newer patches and Unity series satisfy version admission; the exact installed Editor and dependencies still need the affected checks. Exit Play Mode and wait for imports, compilation or builds before setup.

Use **Get Odin Inspector** and **Get Quantum Console** to open their supported acquisition pages. Your vendor and Unity manage licensing, account login and download. BigBang checks technical API availability separately and does not infer licence ownership from files.

Complete the vendor's prerequisite setup before importing its source. The tested Quantum Console 2.6.7 assembly references Input System and TextMesh Pro. In Unity Package Manager install compatible **Input System 1.20.0** and **uGUI 2.6.0** (which includes TextMesh Pro) if missing, then import Quantum Console. Its bundled **Extras** also require the **Screen Capture** built-in module (`com.unity.modules.screencapture` 1.0.0); enable that module in Package Manager when importing those extras into a minimal project. Preserve the vendor's supported import selection. This explicit native vendor setup avoids importing source with unresolved references. BigBang does not implement a dependency planner; God's verified manifest still declares and resolves its own dependencies through UPM. If those vendor prerequisites are missing in an already imported project, use Package Manager manually, resolve the compilation errors and recheck.

**Open Package Manager** opens Unity's supported window. Choose **My Assets**, select your licensed assets, then use **Download** and **Import**. Alternatively, **Import licensed .unitypackage…** opens a file picker and Unity's native import selection. Preserve the vendor-supported installation paths. BigBang never copies or redistributes commercial assets, selects native import contents, purchases anything or invokes reflected internal Asset Store APIs. See [Unity's import workflow](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/managing-packages-window/upm-ui-actions-ap/upm-ui-import).

After relevant imports, require successful compilation and any reload needed for changed assemblies. Recheck. If compilation evidence is Unknown and both required API sets are available, one explicit check may request one incremental readiness compilation without clearing Unity build caches. Unchanged cached assemblies need no additional reload. Long Windows package paths are supported; unreadable inputs show the affected file and reason. The checker does not keep requesting compilation or retry failures. It requires current Editor-compatible assemblies and actual API surfaces; a define, folder, DLL or stale loaded assembly is insufficient.

The Stage 2 fixture compatibility profile is Odin Inspector **4.0.2.4** and Quantum Console **2.6.7**. These are validation versions, not a licence detector or a promise about arbitrary future vendor releases. Imported vendor versions are not displayed unless reliable metadata is available. Missing APIs produce a specific explanation.

Before initial **Install God**, add Steamworks.NET **2025.164.1** through BigBang's explicit **Add Steamworks.NET** action or the exact project Git source in [Steam preparation](SteamPreparation.md). Wait for successful compilation, then check prerequisites. Source/API/plugin checks are passive and do not require a Steam client or App ID. An existing differing integration is preserved and requires manual reconciliation. **Check Steamworks.NET** reconciles an interrupted request; no request is automatically repeated after a lost handle. Steamworks.NET verification is required before every BigBang handoff, including when God is already installed. This is local preparation evidence; it does not certify native Steam startup.

## Install and continue

Once compilation succeeds, select **Get Latest Git Source** in step 4. This separate action retrieves and displays the latest published compatible God release and its verified Git source. Repeat it after a script reload if the source says Not checked. It does not install a package or request another compilation when current evidence has succeeded. Select **Install God** once prerequisites pass, the source is verified and the explicit local package check confirms God is absent. BigBang checks the official repository again, selects the newest compatible stable `vMAJOR.MINOR.PATCH` release tag, resolves it to its exact commit and verifies the root God package manifest. It displays the selected version/source, persists the fixed operation target, then adds that exact Git source through Unity Package Manager. A release published during installation does not change the operation.

The existing-installation compatibility fixture uses **God 0.27.0**, commit `3f3c7795ecf01202ec97fcb91ec0db910adbeb2b`. This historical fixture is not the latest-release selection or an install fallback. Every new installation selects the latest compatible stable release from Git at that time. God 0.27.0 declares Input System 1.20.0, uGUI 2.6.0, JSON serialization and UnityWebRequest modules. UPM resolves the selected God's own dependencies normally; BigBang does not patch God or rewrite your manifest/lockfile.

Only stable release tags with a matching package identity/version and compatible Unity minimum are eligible. Branches and prerelease tags are excluded. Tags that move while being fetched, malformed manifests and failed Git/authentication checks block installation with an explanation; no bundled or previously cached target is silently installed. Resolve Git access and select **Get Latest Git Source** again. BigBang preserves every existing God installation and does not act as its updater.

Watch the actual state: **Installing God**, **Installed - validating**, **Installed - compilation failed**, **Installation failed**, **Outcome unknown - check required**, or **God ready**. Package request success alone is insufficient. Readback must match the expected package ID, version, official Git repository and resolved commit, followed by fresh successful compilation and the verified Editor entry point.

Select **Open Game Forge God** when ready. It executes `Tools/Geurts Game Forge/Game Forge God`. Opening is deliberate: God's normal layout and saved opening preferences can apply. BigBang never opens God automatically. Handoff errors are reported separately and retain the installation result.

God 0.34.0/API 1.1 provides the foundation handoff used by BigBang 0.8.8. Select the explicit local foundation check, open God's Commandments interface, or request its separately confirmed content update. God owns the content engine and its four reviewed targets; BigBang calls only the public API. Older God installations remain accessible through Open God and receive an explicit upgrade explanation for foundation actions. The passive Companion 0.15.1 adapter is optional for legacy integrations. Runtime bootstrap and SCN_BigBang remain later God-owned actions; Diagnostics and Angels own their optional workflows.

## Recovery and existing installations

- A compatible God at the supported exact pin is reused after verification. Different/newer releases and local, embedded or unsupported sources are preserved and explained. Use God's own package management or Unity Package Manager for a deliberate reconciliation; BigBang never silently replaces or downgrades them.
- Closing BigBang leaves an already dispatched UPM request running. All windows share one controller. Stop undispatched verification does not claim to cancel an active native request.
- Same-session script reloads reconcile an existing intent and may continue validation after observed UPM success. A lost request handle remains Unknown and never dispatches again automatically.
- After a Unity restart, select **Check prerequisites** to reconcile. An unknown request result must be inspected before **Retry God installation** becomes available. Resolve network or authentication errors using your Git credentials, then check and retry explicitly.
- Fix compilation errors in Unity Console and compile successfully before rechecking. An already broken project may obstruct Editor tools: use **Assets > Import Package > Custom Package** or Unity's **My Assets** workflow manually, resolve incompatible/incomplete imports through vendor guidance, then reopen BigBang.
- The operation record is written to `Library/GeurtsGameForgeBigBang/operation.json`. Private read-only Git metadata is cached beside it in `ReleaseCache/`; it supplies no executable setup instructions and is never an offline installation fallback. If storage is unreadable or has an unsupported schema, inspect that exact record manually after ensuring no UPM operation is active. BigBang does not perform automatic rollback, delete imports, remove God or introduce a recovery framework.

If compilation was interrupted, BigBang returns to **Unknown** and allows **Check prerequisites** to request fresh evidence once Unity is idle. Update older BigBang versions through Package Manager, restart Unity once to clear the old session, then check again. Actual compiler errors still require fixes in Unity Console; this recovery does not bypass them.

## Remove BigBang

Remove `com.geurts.gameforge.bigbang` through Unity Package Manager. God and imported libraries have independent ownership and remain installed. BigBang has no runtime code, brick registration, player settings or generated project assets. Its disposable Library operation record may remain; deleting it is optional manual housekeeping after native work has finished. Removing BigBang does not remove God, libraries, documentation, scenes or project content.

Installed registry and Unity module versions are reviewed as exact retained entries. The confirmed batch writes those entries to Packages/manifest.json; indirect dependencies can become direct entries. This prevents a lower manifest minimum from downgrading a library after God is removed. Existing Git/local source entries remain unchanged, and the dry run and final graph must retain every non-Forge package identity and version.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.bigbang",
  "dependencies": {
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.geurts.gameforge.compatibility": "0.1.0"
  },
  "packageVersion": "0.9.0"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

## BigCrunch: uninstall Forge

Open **Tools > Geurts Game Forge > BigCrunch**, or use **Open BigCrunch** in BigBang's Help. Select **Preview removal**, review the complete package/settings list, then select **Uninstall all Forge packages and settings**. The confirmation defaults to keeping Forge; Escape cancels. Opening the window and cancelling never uninstall anything.

BigCrunch targets installed `com.geurts.gameforge.*` packages, including BigBang itself. Unity computes a dry run first. A non-Forge package that still depends on Forge, a change to a retained third-party package, or an embedded/local Forge source blocks removal with an actionable explanation. Re-preview if package inputs change. BigCrunch serializes its native request and blocks BigBang/Steam acquisition while active; other package operations must finish first.

After the confirmed request, BigCrunch verifies Unity's resolved package graph, deletes only each removed package's own `ProjectSettings/GeurtsGameForge/<package-id>.json` settings file, saves the result to `Library/GeurtsGameForgeBigBang/bigcrunch.json`, and releases the assembly reload so BigBang can disappear. Linked project/settings paths are rejected. Failed, interrupted or unknown outcomes are never automatically repeated. A running Unity request cannot be cancelled by closing the window.

Game scenes, assets, scripts, Build Profiles, project documentation, AI guides, Odin Inspector, Quantum Console, Steamworks.NET and other third-party libraries are retained. Files from embedded/local source installations are not deleted. Distributed-player saves are untouched. Removing Forge can leave missing scene/prefab components and game scripts that no longer compile; those project-owned references require manual cleanup. There is no automatic rollback, source-folder deletion or scene migration.
