# AI usability in Geurts Game Forge BigBang

Release 0.8.5. `ForgeCapabilities.json` is this release's machine-readable declaration. Read installed package metadata and discovered owner providers separately; declaration alone never proves readiness. Planned features remain unavailable. Consumers update manually from Git.

This independent package declares metadata without acquiring a God dependency. Its existing owner APIs remain authoritative; God automation operations are not advertised.

`ForgeProjectReport.Capture()` in God reads owned assets and loaded scenes. Pass an explicit target collection to restrict scope. It never opens other scenes, runs deep checks, repairs assets or reads game-design files. Object/property identity remains unknown when it cannot be resolved. Metadata/owner-running observations do not certify runtime behavior.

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
  "packageVersion": "0.8.5"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

## BigCrunch: uninstall Forge

Open **Tools > Geurts Game Forge > BigCrunch**, or use **Open BigCrunch** in BigBang's Help. Select **Preview removal**, review the complete package/settings list, then select **Uninstall all Forge packages and settings**. The confirmation defaults to keeping Forge; Escape cancels. Opening the window and cancelling never uninstall anything.

BigCrunch targets installed `com.geurts.gameforge.*` packages, including BigBang itself. Unity computes a dry run first. A non-Forge package that still depends on Forge, a change to a retained third-party package, or an embedded/local Forge source blocks removal with an actionable explanation. Re-preview if package inputs change. BigCrunch serializes its native request and blocks BigBang/Steam acquisition while active; other package operations must finish first.

Confirming removal writes exact installed Registry/BuiltIn dependency pins to Packages/manifest.json, preserving their current versions even when God supplied the version constraint. Indirect dependencies may become direct; the same pins are reviewed in the dry run and reused during removal. Existing Git/local source entries are preserved.

After the confirmed request, BigCrunch verifies Unity's resolved package graph, deletes only each removed package's own `ProjectSettings/GeurtsGameForge/<package-id>.json` settings file, saves the result to `Library/GeurtsGameForgeBigBang/bigcrunch.json`, and releases the assembly reload so BigBang can disappear. Linked project/settings paths are rejected. Failed, interrupted or unknown outcomes are never automatically repeated. A running Unity request cannot be cancelled by closing the window.

Game scenes, assets, scripts, Build Profiles, project documentation, AI guides, Odin Inspector, Quantum Console, Steamworks.NET and other third-party libraries are retained. Files from embedded/local source installations are not deleted. Distributed-player saves are untouched. Removing Forge can leave missing scene/prefab components and game scripts that no longer compile; those project-owned references require manual cleanup. There is no automatic rollback, source-folder deletion or scene migration.
## Compliance boundary

BigBang remains exempt from dependency-compliance checks and dependency-driven rework in this delivery. Its independent installer/uninstaller behavior and existing prerequisites are preserved. This package does not write a God module settings payload.

Continue to the [checked practical integration](GameIntegration.md) when implementing game behavior; source inspection alone is not a successful integration.
