# Getting started with BigBang 0.9.6
Install the published **Geurts Game Forge Compatibility 0.1.0** prerequisite explicitly before this package. Compatibility is independent of God and licensed vendor assemblies. Its `Documentation~/AIUsability.md` owns exact profiles, the pre-compile host route, validation, private source preparation and separately confirmed native API-profile changes. Select prepared private Git source through the vendor's supported import or Unity Package Manager flow; then compile and validate the complete dependency graph. Opening tools never updates packages or rewrites vendor files. In BigBang, use **Set up Compatibility** in the first setup step; it runs the central read-only preflight and opens the explicit preparation UI before library imports or God installation.

Use Windows and Unity **6000.6.3f1**. BigBang is an Editor-only initial installer. God is usable without BigBang afterward.

## Install BigBang

The first installation must select the independent Compatibility source before dependent assemblies can compile. The BigBang window becomes available after that prerequisite is resolved.

1. Install [Git for Windows](https://git-scm.com/downloads/win), restart Unity, and ensure Git is on PATH. Authenticate access to the private Core, BigBang and God repositories through your Git credential manager.
2. Close the target project in Unity. From this published BigBang source archive or checkout, run the independent host preview using Python3.10 or newer:

   ```powershell
   python "Tools~/bootstrap.py" --project "C:/MyUnityProject"
   ```

3. Review the physical project path, exact Core and BigBang versions/Git commits and the `planSha256`. Apply only that reviewed plan explicitly:

   ```powershell
   python "Tools~/bootstrap.py" --project "C:/MyUnityProject" --apply --approve-plan "<reviewed planSha256>"
   ```

The host verifies the actually published immutable stable Core0.1.0 and BigBang0.9.0 releases through the [GitHub release API](https://docs.github.com/en/rest/releases/releases#get-a-release-by-tag-name), resolves their protected tags to exact commits, and validates package identities and the independent Editor assembly graph. It adds both direct Git entries to the selected project manifest in one atomic write, with Compatibility first. This satisfies Git UPM's required-source boundary before Unity compiles BigBang; it does not assume a missing-Core window can open. A complete original manifest backup is retained in `Library/GeurtsGameForgeBigBang/BootstrapBackups/`. Existing other dependencies, registries and settings are retained. A different existing Core/BigBang source, changed review context, embedded owner or open project is preserved and blocks this first-install action; use the normal explicit update/reconciliation workflow for an existing installation.

As a manual alternative, copy the exact published Compatibility Git source from the current Commandments catalogue into Unity Package Manager first. Wait for successful compilation, then add the catalogue's published BigBang Git source. Verify Compatibility0.1.0 and BigBang0.9.0 or later compatible stable releases, with their published immutable commit pins. Both packages remain Git installations; no registry identifier or transitive Git dependency is invented.

Open the project in Unity, then **Tools > Geurts Game Forge > BigBang**. Start with **Set up Compatibility** in step1. This runs central read-only preflight and opens the central explicit preparation UI before vendor imports or God installation. If existing broken vendor code prevents the Editor from compiling, use Compatibility's standalone host preparation route from its own source archive. Package source selection does not authorize vendor rewriting, project-profile migration, later updates or God installation.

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

Historical BigBang0.8.8 used God0.34.0/API1.1. BigBang0.9.0 requires God0.44.0/API1.3 and the Compatibility prerequisite for foundation handoff. Select the explicit local foundation check, open God's Commandments interface, or request its separately confirmed content update. God owns the content engine and its four reviewed targets; BigBang calls only the public API. Older God installations remain accessible through Open God and receive an explicit upgrade explanation for foundation actions. The passive Companion 0.15.1 adapter is optional for legacy integrations. Runtime bootstrap and SCN_BigBang remain later God-owned actions; Diagnostics and Angels own their optional workflows.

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
  "packageVersion": "0.9.6"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

## BigCrunch: uninstall Forge

Open **Tools > Geurts Game Forge > BigCrunch**, or use **Open BigCrunch** in BigBang's Help. Select **Preview removal**, review the complete package/settings list, then select **Uninstall all Forge packages and settings**. The confirmation defaults to keeping Forge; Escape cancels. Opening the window and cancelling never uninstall anything.

BigCrunch targets installed `com.geurts.gameforge.*` packages, including BigBang itself. Unity computes a dry run first. A non-Forge package that still depends on Forge, a change to a retained third-party package, or an embedded/local Forge source blocks removal with an actionable explanation. Re-preview if package inputs change. BigCrunch serializes its native request and blocks BigBang/Steam acquisition while active; other package operations must finish first.

After the confirmed request, BigCrunch verifies Unity's resolved package graph, deletes only each removed package's own `ProjectSettings/GeurtsGameForge/<package-id>.json` settings file, saves the result to `Library/GeurtsGameForgeBigBang/bigcrunch.json`, and releases the assembly reload so BigBang can disappear. Linked project/settings paths are rejected. Failed, interrupted or unknown outcomes are never automatically repeated. A running Unity request cannot be cancelled by closing the window.

Game scenes, assets, scripts, Build Profiles, project documentation, AI guides, Odin Inspector, Quantum Console, Steamworks.NET and other third-party libraries are retained. Files from embedded/local source installations are not deleted. Distributed-player saves are untouched. Removing Forge can leave missing scene/prefab components and game scripts that no longer compile; those project-owned references require manual cleanup. There is no automatic rollback, source-folder deletion or scene migration.

An idle prerequisite check uses one loaded assembly inventory for Odin, Quantum Console, Steam and God's entry route. BigBang verifies current participation for each required vendor assembly and checks every required API. Each new check observes the current Editor.
