# BigCrunch 0.8.1 full installed-Forge preservation

Both complete prerequisite fixtures passed 145/145 Editor tests. The separate real Unity 6000.6.3f1 check removed all twelve catalogue packages, including God 0.38.0 and BigBang itself, then observed the actual assembly reload and verified both providers had unloaded. All twelve exact owned settings files were removed. All 53 retained package identities/versions/sources and all 1,102 protected files remained unchanged, including Odin 4.0.2.4, Quantum Console 2.6.7, Steamworks.NET 2025.164.1 and 61 copied game files plus their root metadata. See the [complete scoped acceptance record](../Evidence~/BigCrunch/FullNative-acceptance.json) and [durable operation](../Evidence~/BigCrunch/FullNative-operation.json).

The published 0.8.0 dry run safely blocked removal because God required Input System 1.20.0 while the root manifest requested 1.19.0. Version 0.8.1 uses the same exact installed non-Forge Registry/BuiltIn pins in preview and confirmed removal, retaining all dependency versions. The preview remained write-free. The review explains that confirmed removal updates manifest pins and may make indirect dependencies direct.

The disposable fixture copied the saved consumer vendor imports, ProjectSettings and whole Assets/_Project tree. Unrelated experimental Unity pipeline/AI/tutorial hooks were excluded after broad suite prebuild stalls; baseline hashing began after initial vendor import. Initial incomplete/failed attempts remain described in the acceptance record. The copied game tree contained no authored C# scripts. This verifies content preservation and package removal, not compilation of games that still reference Forge, interactive appearance/input, native Steam or player behavior. Live consumer packages/documentation/assets remain untouched and updates remain manual. Licensed files, private file names and game content are not published.

# Current validation — BigBang0.4

Final110/110nativeEditor and25/25actualnative source-action checks passedexit0. The dependency-compliance assertion is excluded. Exact sources/hashes/scope, unchanged installer behavior and remaining rendered/physical acceptance are in the [current Editor acceptance record](AuthoringValidation.md) and [evidence](AuthoringValidationEvidence.json). The following records are historical; users install updates manually.

# BigBang 0.2.3 long-path compilation validation

The live Unity project reproduced the reported failure: the 0.2.2 checker observed 174 assemblies and a completed reload without compiler errors, but returned Unknown because reading an existing URP source at exactly 260 path characters threw DirectoryNotFoundException. The error had been swallowed into an empty input fingerprint. [Live diagnosis](../Evidence~/LiveCompilation/live-diagnosis.json).

Version 0.2.3 separates normalized path identity from extended-length Windows file access, streams input hashes, reports unreadable inputs with a path and reason, and requests normal incremental compilation without clearing Unity build caches. Cached-only success requires no reload; changed assemblies still require reload, and compiler errors continue to block readiness.

- **101 passed, zero failures/skips** in each Git-resolved Unity 6000.6.3f1 environment: [clean](../Evidence~/LiveCompilation/clean-tests.xml), [stale Odin symbol](../Evidence~/LiveCompilation/stale-tests.xml), and [real Odin/Quantum Console/God imports](../Evidence~/LiveCompilation/vendor-tests.xml). Real-file tests cover 260/320-character paths, changed contents, missing inputs, held file locks and path normalization.
- [Native compiler failure and recovery](../Evidence~/LiveCompilation/native-compiler-failure.json) confirms errors block stale loaded assemblies and a subsequent successful compilation restores readiness, with scenes, settings, assets and unrelated packages preserved.
- [Real Git release discovery](../Evidence~/LiveCompilation/latest-god-discovery.json) fetched God **0.28.1**, commit `0aade4123361066dec8b0438af453354963462a0`. Existing God 0.27.0 was preserved by that fixture. The bundled minimum profile is not an install fallback; each new Install performs a fresh release lookup.
- [Live project preservation](../Evidence~/LiveCompilation/live-preservation.json): all 765 pre-existing project files, including package manifests/locks and settings, retained their hashes. The temporary diagnostic was removed. The user explicitly chose manual BigBang installation; fixed-version verification in the open project remains unperformed. No God installation or visual/keyboard acceptance is claimed.

The [evidence manifest](../Evidence~/LiveCompilation/validation-manifest.json) records tested commits and Editor/Tests tree identities. Final source `bbea59668eb0afc39827b7cf7d01097055d34303` includes a readiness-message wording correction after native testing at `02d10785ebfd1e28c83259d93d9b84d74f5c579a`; all three 101-test reports use the final source. Package/theme validation and CRLF/diff checks also pass.

The reports below are historical evidence for earlier releases.

# BigBang 0.2.2 compilation recovery validation

Fixes interrupted compilation tracking and stale local readiness after Unity finishes a compile/reload. Running/requested flags no longer persist indefinitely across a domain reload. An incomplete cycle returns to Unknown; fresh compilation evidence remains required. Equal boxed contexts finish the same cycle, while unmatched completion clears activity without granting success. Local idle transitions refresh readiness without a remote query or package installation.

Tested production revision: `ed1dc82aba73eafb5a651063a4151841b3ccfdb0`. [The evidence manifest](../Evidence~/CompilationRecovery/validation-manifest.json) binds reports to its Editor/Tests trees. Release documentation/evidence does not change those trees.

- **90 passed, zero failures/skips**, in each of three Git-resolved Unity 6000.6.3f1 environments: [clean dependencies absent](../Evidence~/CompilationRecovery/recovery-90-clean-tests.xml), [absent with stale Odin symbol](../Evidence~/CompilationRecovery/recovery-90-stale-tests.xml), and [real vendor/God imports](../Evidence~/CompilationRecovery/recovery-90-vendor-tests.xml).
- [Actual domain reload recovery](../Evidence~/CompilationRecovery/native-compilation-recovery.json): an injected interrupted running/requested journal survived an actual script reload; the service refreshed local readiness without an explicit check. A new successful compile and explicit check restored verified God readiness without an Add.
- [Actual compiler failure and recovery](../Evidence~/CompilationRecovery/recovery-native-compiler-failure.json): the owned temporary `#error` script blocked actions while stale God/vendor assemblies remained loaded. AssetDatabase cleanup, successful compilation and explicit verification restored readiness.
- Both native runs preserve scenes, settings, asset bytes and unrelated packages, and confirm BigBang is excluded from player compilation. The existing frozen God 0.27.0 commit was preserved even though the official repository now publishes God 0.28.0.
- Package identity, metadata, Editor/module boundaries, authored CRLF and generated theme parity against the upstream God 0.28.0 source passed.

Real libraries: Odin 4.0.2.4 and Quantum Console 2.6.7; Test Framework 1.8.0. The upstream 0.2.1 Commandments rename and theme provenance are preserved. No new acquisition-dialog, visual, keyboard, docking or scaling acceptance is claimed; the user-directed visual gap remains. The user's live test project, package choices and open Editor were not changed. Consumers update through Unity Package Manager manually; restart once after upgrading an affected old session, then select Check prerequisites.

## Earlier release evidence

# BigBang 0.2.1 Commandments migration validation

The rename preserves the published latest-God discovery workflow and minimum capability profile. The [evidence manifest](../Evidence~/CommandmentsMigration/manifest.json) binds the tested candidate and Editor/Tests trees. Later release edits contain documentation and evidence only.

- [86 tests](../Evidence~/CommandmentsMigration/tests.xml) passed, zero failures/skips, in isolated Windows Unity 6000.6.3f1 with licensed Odin 4.0.2.4 and Quantum Console 2.6.7. All coordinated peer packages and the optional FMOD backend also compiled in that fixture.
- [Fresh native installation](../Evidence~/CommandmentsMigration/native-install.json) resolved the published God 0.28.0 tag, froze commit `237996d4a48462ccc577c2b29a81b524fb63be20`, installed through UPM and verified successful compilation and entry availability.
- [Restart/handoff](../Evidence~/CommandmentsMigration/native-handoff.json) opened the verified God through the supported Unity menu API in a new Editor session. Scenes, settings, assets and unrelated package selections were preserved; BigBang remains excluded from player compilation.
- Static identity, dependency independence, generated theme parity, CRLF and existing Unity GUID preservation checks passed. No commercial libraries are redistributed.

These API checks do not prove rendered UI, physical keyboard, light-skin, scaling or docking acceptance. The previous explicitly waived visual coverage remains a recorded limitation. The live consumer project was not changed; installation is manual.

## Previous latest-God release evidence

# BigBang 0.2.0 validation

This preview adds fresh official-Git release discovery on each explicit Check and again before Install. Opening remains offline; a resolved version and commit are frozen before native UPM dispatch. Existing God installations are preserved. The user's instruction to skip visual checks continues to apply to this implementation; visual and keyboard acceptance remains incomplete.

Baseline: Windows, Unity **6000.6.3f1**, Test Framework **1.8.0**, real licensed Odin **4.0.2.4** and Quantum Console **2.6.7**. The real repository currently selects God **0.27.0**, commit `3f3c7795ecf01202ec97fcb91ec0db910adbeb2b`.

## Current release evidence

The tested production revision is `513211a870cd7bbbcedeb428d643b96bfdad405c`. The [evidence manifest](../Evidence~/LatestGod/validation-manifest.json) binds reports to revisions and Editor/Tests tree hashes. Subsequent release edits contain documentation and evidence only.

- **86 tests**, zero failures/skips in each of three isolated projects: clean absent dependencies, absent dependencies with stale `ODIN_INSPECTOR`, and real God/vendor imports. [Clean](../Evidence~/LatestGod/latest-86-clean-tests.xml), [stale symbol](../Evidence~/LatestGod/latest-86-stale-tests.xml), [populated](../Evidence~/LatestGod/latest-86-vendor-tests.xml).
- [Real Git discovery and native installation](../Evidence~/LatestGod/latest-native-install-fixed.json) verified the current official tag's package manifest and exact commit, native UPM installation, reload recovery, successful compilation and the God entry point.
- [Restart and handoff](../Evidence~/LatestGod/latest-native-handoff.json) verified the saved frozen target in a new Editor session and invoked Unity's supported menu API. This proves API execution, not rendered UI acceptance.
- [Real Git launch failure](../Evidence~/LatestGod/latest-native-release-failure.json) at revision `a7d4cfd44a60a7c911fadb8544945bf0b1763038` blocked installation without falling back to the bundled profile. Only that isolated Editor process's PATH was temporarily changed and restored; credentials were preserved.
- Native positive reports confirm scenes, settings, asset bytes and unrelated package selections were preserved, and BigBang is excluded from player compilation.
- Package identity, module-only dependencies, Editor assembly independence, canonical theme parity, Unity-generated metadata and CRLF validation passed.

The decision tests cover semantic tag ordering, annotated tags, malformed/prerelease tags, manifest identity/version checks, rejection of newer Unity requirements, simulated discovery of God 0.28.0, lookup failure after prior success, re-resolution before install, late cancellation, prerequisites/package changes during lookup and frozen target recovery. Real persistence tests cover Unity's inline-null serialization after checks/cancellation and preserve dispatched targets. An initial positive native attempt exposed that storage issue and failed before installation; it is not counted as a pass.

The bundled 0.27.0 definition is a minimum capability/handoff profile, never an offline installation fallback. Later tags must pass metadata compatibility checks; successful compilation and the selected release's actual vendor APIs and supported entry point still gate readiness. Tests do not prove arbitrary future God/vendor releases or real authentication denial. No interactive acquisition, keyboard, visual, light-skin, scaling or docking checks were completed. The live consumer project and installed documentation remain unchanged; the user updates manually.

## Previous release evidence

# BigBang 0.1.0 validation

The initial release is a preview. Automated and native API checks passed. The user explicitly instructed **"Skip the visual checks and continue"** on 1 October 2026. Visual and keyboard acceptance remains incomplete; this exception applies to 0.1.0 and does not relax future Forge UI standards.

Baseline: Windows, Unity **6000.6.3f1**, Unity Test Framework **1.8.0**, God **0.27.0** at `3f3c7795ecf01202ec97fcb91ec0db910adbeb2b`, licensed Odin Inspector **4.0.2.4**, Quantum Console **2.6.7**. Quantum Console's native source-import prerequisites used Input System **1.20.0**, uGUI **2.6.0** (including TextMesh Pro) and Screen Capture module **1.0.0**. Those are vendor/project setup, not BigBang dependencies.

## Completed evidence

All projects resolve BigBang from its real private Git repository. The final tested production revision is `eca5722987d396e07ee25ac40737599978449fbc`; the release adds documentation, evidence and maintenance fixtures without changing its `Editor/` or `Tests/` trees. [The evidence manifest](../Evidence~/validation-manifest.json) binds reports to tested revisions and tree hashes.

| Check | Actual result | Evidence |
|---|---|---|
| Clean project without God, Odin, Quantum Console, Input System, uGUI or TMP | 58 passed, 0 failed, 0 skipped | [XML](../Evidence~/clean-nosymbol58-tests.xml) |
| Same absent dependencies with stale `ODIN_INSPECTOR` symbol | 58 passed, 0 failed, 0 skipped | [XML](../Evidence~/clean-final58-tests.xml) |
| Populated isolated project with real licensed libraries and God | 58 passed, 0 failed, 0 skipped | [XML](../Evidence~/vendor-final58-tests.xml) |
| Fresh native installation using the final production revision | God identity, version, official Git source and resolved commit verified; successful compile and correct entry point establish God ready | [Report](../Evidence~/native-install-release.json) |
| Actual compiler failure with stale God/vendor assemblies still loaded | Install and handoff blocked; removing the owned failure fixture, successful compilation and an explicit check restored readiness | [Report](../Evidence~/native-compiler-recovery.json) |
| Unity restart, existing God reuse and explicit handoff | Current-session verification passed and Unity's supported menu API created the God Editor window | [Report](../Evidence~/native-handoff.json) |
| Native UPM network failure and invalid Git commit | Unity returned actual errors and no God package was installed | [Network](../Evidence~/native-network-failure.json), [invalid source](../Evidence~/invalid-source.json) |
| Removing BigBang through native UPM | God version, source, commit and compiled Editor assembly retained | [Report](../Evidence~/native-removal.json) |
| Preservation and Editor boundary | Native reports confirm dirty saved/untitled scene signatures, settings, asset bytes and existing package selections were preserved; BigBang is absent from Unity's player compilation graph | Native reports above |
| Package and theme maintenance | Closed target, dependency independence, Editor-only assembly, Unity-generated unique metadata, authored CRLF and canonical theme parity passed | `Tools~/ValidatePackage.ps1`, `Tools~/SyncEditorTheme.ps1 -Check` |

The 58 decision tests cover missing/partial/incompatible prerequisites, activity blockers, failed/unknown compilation, duplicate clicks, frozen intent, storage failure, unknown native outcomes, retry, reload/restart, window-independent ownership, newer/unsupported existing God, malformed definitions and handoff errors. Simulated decisions supplement the real imports and native requests; they do not prove arbitrary commercial-library versions or a real authentication-denial scenario. Authentication failures were covered as simulated native errors without changing the user's credentials.

The native projects passed preservation checks with newly resolved God dependencies allowed, while every previously selected unrelated package retained its original version/source/commit. Project settings and Assets are hashed around each operation; dirty and untitled scene state is compared through Unity APIs. The intentional `#error` fixture was removed through AssetDatabase and recovery was verified. No BigBang compiler errors or deprecation warnings remain. Existing third-party Quantum Console warnings are recorded separately in local logs. An earlier fresh-project attempt exited unexpectedly without a report and was not counted as a pass; the completed runs above exited successfully.

## Unverified coverage

Normal and narrow dark-host screenshots at 100% scaling were captured before the user stopped visual testing. [Normal](../Evidence~/UI/normal-dark-100.png) and [narrow](../Evidence~/UI/narrow-dark-100.png) are representative evidence only. Docked behavior, scrolling/expanded messages, light host skin, high scaling, all interaction states, keyboard navigation/activation and text selection/copy have no completed acceptance result. The batch handoff proves supported API execution, not rendered God UI acceptance. Native My Assets login/download and interactive `.unitypackage` selection were not exercised. No Windows player build or runtime God migration was required or claimed for this Editor-only installer.

The live Unity project, scenes, installed packages and managed documentation snapshot were not changed by this implementation. The user installs released packages and updates documentation manually.

## Repeatable maintenance

Run `Tools~/ValidatePackage.ps1 -GodRoot <checkout-at-the-recorded-God-commit>`. Run Edit Mode tests in isolated Git-resolved projects with `-runTests -testPlatform EditMode -assemblyNames Geurts.GameForge.BigBang.Editor.Tests -testResults <xml> -logFile <log>`; do not add `-quit` to asynchronous test runs.

For native checks, copy `Tools~/UnityNativeValidation.cs` into an explicitly isolated project's `Assets/Editor`, create its required `Assets/BigBangValidationMarker.txt`, and invoke `Geurts.GameForge.BigBang.Validation.UnityNativeValidation.Run` with `-bigbangValidationMode install|reuse|handoff|compiler-failure|network-failure|invalid-source|remove` and an absolute `-bigbangValidationReport` path. Each invocation selects one mode. The fixture owns its temporary scenes/failure asset and exits only after a report. It must never run in the user's live project. Keep commercial imports private and use their licensed supported paths. The current native fixture keeps original files and full logs in the isolated validation project. It compares the complete asset and settings inventories and their file bytes with those originals. The current release carries structured results. Earlier visual reports in this document are historical.
