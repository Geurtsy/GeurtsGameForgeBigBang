# Practical BigBang setup and God handoff

The primary flow in 0.9.0 is **Start setup → review → Approve setup**, with explicit existing-game adoption and separate owner confirmations. Read [Guided setup and preservation](GuidedSetup.md). The six manual actions below remain available in a collapsed recovery section. Guided setup requires a published manual-only God 0.40.0 or newer; a draft is not substituted. See the matching candidate evidence for unverified acceptance.

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

Use BigBang's supported no-code six-step workflow; it intentionally exposes no public unattended installation controller. Do not automate internal state or add a runtime reference to this Editor-only package.

1. In a disposable or deliberately chosen game project on Windows/Unity 6000.6.3f1, install Git, then acquire/import licensed Odin Inspector and Quantum Console through their native vendor workflows.
2. Select **Install required Steam API** and explicitly add/reconcile the supported Steamworks.NET source. Existing imports are preserved; conflicting sources require manual reconciliation.
3. Select **Verify all prerequisites**, wait for actual successful compilation and inspect the current findings. Steamworks.NET verification is required for every handoff, including an existing God installation. Opening remains offline and dispatches no work.
4. Select **Get latest God source**. The owner verifies a stable released tag, exact commit and root package metadata. This reads metadata and does not install God.
5. Select **Install and verify God** only after review. Wait for Unity's actual package operation, resolved Git identity and compilation. A closed window cannot cancel an already dispatched native request. Unknown/lost results require explicit reconciliation, never automatic repeat.
6. Select **Continue with God** once all prerequisite/God evidence permits it. God then owns separately confirmed Commandments/bootstrap and package actions. The manual route does not edit scenes or game design; the guided route delegates explicitly selected starting scenes to God. An existing differing/newer God source is preserved for deliberate reconciliation.

Expected result: verified prerequisite/God handoff, with God independently usable afterward. Missing or stale Steam evidence blocks both fresh and existing handoffs. Use [Getting Started](GettingStarted.md) for exact recovery and [Steam preparation](SteamPreparation.md) for prerequisites. BigCrunch is a separate confirmed uninstall and is never a cleanup step for this integration recipe.

The existing checked [metadata example](../Tools~/Examples/AutomationExample.cs) is read-only. Release checks execute the owner's installation/readiness/consent tests in an isolated Unity project; controlled installation test doubles are logic evidence, not a real download, vendor licence, native Steam or interactive desktop acceptance. No new unattended automation API is implied.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.bigbang",
  "packageVersion": "0.9.0",
  "dependencies": {
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.imgui": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
