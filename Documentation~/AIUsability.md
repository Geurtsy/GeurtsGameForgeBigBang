# AI usability in Geurts Game Forge BigBang

The primary flow in 0.9.0 is **Start setup → review → Approve setup**, with explicit existing-game adoption and separate owner confirmations. Read [Guided setup and preservation](GuidedSetup.md). The six manual actions below remain available in a collapsed recovery section. Guided setup requires a published manual-only God 0.40.0 or newer; a draft is not substituted. See the matching candidate evidence for unverified acceptance.

Release 0.9.0. `ForgeCapabilities.json` is this release's machine-readable declaration. Read installed package metadata and discovered owner providers separately; declaration alone never proves readiness. Planned features remain unavailable. Consumers update manually from Git.

This independent package declares metadata without acquiring a God dependency. Its existing owner APIs remain authoritative; God automation operations are not advertised.

`ForgeProjectReport.Capture()` in God reads owned assets and loaded scenes. Pass an explicit target collection to restrict scope. It never opens other scenes, runs deep checks, repairs assets or reads game-design files. Object/property identity remains unknown when it cannot be resolved. Metadata/owner-running observations do not certify runtime behavior.

## Read only for the task

After the current Commandments entry and manifest, select the row matching the task. Follow additional links only when that work needs them. Release evidence and history are optional during game integration.

| Task | Minimum package reading |
|---|---|
| Prepare libraries and install God | [Read this section](GettingStarted.md) |
| Verify Steam prerequisites | [Read this section](SteamPreparation.md) |
| Understand installation ownership | [Read this section](Architecture.md) |
| Remove Forge with confirmation | [Read this section](GettingStarted.md#bigcrunch-uninstall-forge) |
| Validate this owner (maintainers) | [Release gate](../Tools~/Validate-Release.ps1) and [recorded evidence](AIUsabilityValidation.json) |

## Supported operations

No God automation provider is supplied by this independent package.

## Compile-checked example

The source below is copied into the isolated Unity Editor fixture and compiled before release.

<!-- GEURTS-EXAMPLE: Tools~/Examples/AutomationExample.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using UnityEditor.PackageManager;

/// <summary>Independent release-metadata example; no God or optional peer assembly is required.</summary>
public static class GeurtsGameForgeBigBangAutomationExample
{
    /// <summary>Reads actual installed package metadata without installation or remote access.</summary>
    /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
    public static string InstalledVersion() => PackageInfo.GetAllRegisteredPackages().SingleOrDefault(value => value.name == "com.geurts.gameforge.bigbang")?.version ?? "unknown";
}
```

## Release validation

Run `Tools~/Validate-Release.ps1 -RequireUnityEvidence` before publication. The check rejects stale identity/version/dependencies, unsupported operation claims, unclassified documentation, broken local links and source fingerprints that do not match Unity evidence. `ReleaseDocumentation.json` identifies current guides and historical records. See `AIUsabilityValidation.json` for actual results and limits; a plan is not validation evidence.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.bigbang",
  "dependencies": {
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.imgui": "1.0.0"
  },
  "packageVersion": "0.9.0"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

## BigCrunch: uninstall Forge

Removal needs a fresh preview and cancel-default confirmation. It can leave game-owned missing references; no rollback is implied. Follow the [complete BigCrunch workflow](GettingStarted.md#bigcrunch-uninstall-forge).

## Compliance boundary

BigBang remains exempt from dependency-compliance checks and dependency-driven rework in this delivery. Its independent installer/uninstaller behavior and existing prerequisites are preserved. This package does not write a God module settings payload.

Continue to the [checked practical integration](GameIntegration.md) when implementing game behavior; source inspection alone is not a successful integration.
