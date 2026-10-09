# Geurts Game Forge BigBang

The initial installer now requires locally verified Steamworks.NET 2025.164.1. Use the explicit acquisition and check controls described in [Steam preparation](Documentation~/SteamPreparation.md). BigBang remains independent; existing verified God handoff is preserved, and no native Steam session or release pipeline is required.

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

Version **0.6.1**. Independent Windows Editor installer for Unity **6000.6.3f1**. Its [Commandments handoff](Documentation~/CommandmentsHandoff.md) uses the public API 1.1 in God 0.34.0 or later.

BigBang prepares licensed prerequisites, resolves the latest published compatible God release from its official Git repository and installs its exact commit, verifies package identity and compilation, and offers an explicit God handoff. It compiles before God, Odin Inspector, Quantum Console, Input System, uGUI or TextMesh Pro is installed, including with a stale `ODIN_INSPECTOR` symbol.

**Check prerequisites** checks local libraries and compilation. **Get Latest Git Source** separately reads the official God repository's stable release tags, including after a script reload. **Install God** checks again, verifies package identity/version and Unity compatibility, then freezes the exact commit before installation. Opening/restoration stays offline. Failed resolution blocks installation without falling back to an old bundled target. Existing God installations remain preserved.

The minimum compatibility profile is God **0.27.0**; the Commandments migration native checks installed and handed off published God **0.28.0**, using Odin Inspector **4.0.5.1** and Quantum Console **2.6.7** on Unity **6000.6.3f1**. Future compatible God releases are discovered without updating BigBang. See the [getting-started guide](Documentation~/GettingStarted.md), [architecture](Documentation~/Architecture.md) and [validation evidence](Documentation~/Validation.md).

Open **Tools > Geurts Game Forge > BigBang**. Opening the window displays local state only. Use **Check prerequisites**, native library acquisition/import, **Install God**, then **Open Game Forge God**.

BigBang owns initial installation only. God owns runtime initialization, `SCN_BigBang`, ongoing package management and later project setup. God 0.29.0 includes the Commandments Editor service; the passive Companion adapter is only for existing integrations. BigBang does not configure scenes, Build Profiles, project Git, optional bricks or game design.

The package is at the repository root. In Unity Package Manager's **Install package from git URL**, use `https://github.com/Geurtsy/GeurtsGameForgeBigBang.git#v0.6.1`. The [release page](https://github.com/Geurtsy/GeurtsGameForgeBigBang/releases/tag/v0.6.1) includes the exact immutable commit URL. Git and access to this private repository are required.

This release is a preparation preview. Graphics-backed Editor regression and isolated interactive normal/narrow layout, Help, scrolling, disabled-reason and focus checks are recorded in the current release evidence. Earlier installation/handoff records retain their historical scope. Alternate host skins, high DPI, physical-device and native Steam acceptance remain unverified. Commercial assets are acquired separately, and consumer installation remains manual.

Current Editor adoption gives every step a labelled boxed foldout with written status and an icon even when closed. Required source/installation/handoff/cancellation controls and operation failures remain outside the body scrolling. Rebuilding retains expansion state; reload/shutdown releases only this window's callbacks/schedule. Unexpected explicit-action failures are retained inline independently of Unity logging. Small installer navigation stays one coherent workflow; tabs add no benefit. See the [current acceptance record](Documentation~/AIUsabilityValidation.json) for this release and the [historical authoring record](Documentation~/AuthoringValidation.md) for earlier evidence. No acquisition or installation starts merely by opening. Users install updates manually.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.bigbang",
  "dependencies": {
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.imgui": "1.0.0"
  },
  "packageVersion": "0.6.1"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
