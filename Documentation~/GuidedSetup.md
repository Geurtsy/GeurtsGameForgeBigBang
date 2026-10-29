# Guided initial setup and existing-game adoption

BigBang 0.9.0 adds **Start setup** to the existing BigBang window. Opening or restoring the window only displays local state. Start setup explicitly inspects local package identities and stable God tags, then presents a concrete review. **Approve setup** authorizes that frozen initial operation. It is never consent for future updates.

## Choose the intended scope

For an empty project, clear **Adopt into an existing game**. Complete documentation and basic starting scenes become selected. Existing scenes or scripts require adoption mode, where starting scenes are unselected by default. Documentation acquisition and Screen Capture remain explicit choices. The proposal explains each effect and the exact package additions appear in Technical details.

Guided setup requires a published stable **God 0.40.0 or newer**, because that owner removes automatic updates. If that release is still a candidate, setup stops with an explanation; it never substitutes a draft branch. The public foundation API itself is version 1.1, introduced in God 0.34.0. This API minimum alone does not establish manual-only update behavior. Installed older or incompatible packages are retained and require a separately reviewed update.

## Follow the approved run

1. Prepare missing Input System 1.20.0, uGUI 2.6.0 and the exact supported Steamworks.NET source. Screen Capture 1.0.0 is included only when selected. Existing compatible packages are retained; an incompatible version or source blocks the review instead of being upgraded silently.
2. Import your licensed Odin Inspector and Quantum Console through Unity My Assets or **Choose licensed package to import**. Unity controls account access, download, file selection and confirmation. BigBang waits for actual supported APIs and clean compilation. It never assumes that files prove ownership or that an import completed successfully.
3. Install and verify the exact reviewed stable God commit, or verify and preserve existing God. A successful native request is followed by exact package readback, compilation and actual owner capability checks.
4. If selected, request **CommandmentsIntegration.UpdateCommandments()**. God shows its separate cancel-default confirmation before acquisition. Accepting replaces the complete `GeurtsGameForgeCommandments/` folder and its three named Copilot routing files without backup or rollback. BigBang observes the owner's outcome and rechecks `InspectLocalFoundation()`. Cancellation pauses the run. `AGENTS.md`, game-design documents and the optional Codex guide are outside this action.
5. If selected and the foundation is ready, use God's public `BuildForgeSetup.SetupScenesAsync()` and verify `InspectBootstrap()`. God owns `Assets/_Project/Scenes/Boot/SCN_BigBang.unity`, `Assets/_Project/Scenes/Test/SCN_DevPlayground.unity` and their first/second build order. BigBang adds no second content, scene, save or networking engine.

Progress reports five real stages; it does not invent download percentages. Missing licensed imports and confirmations remain visible pauses. Warnings or errors prevent a clean-readiness claim. Optional bricks, the developer console, game design and project Git are separate actions. Use Build Forge or Commandments to inspect their results after setup. The manual dashboard handoff refuses older God versions whose saved opening preferences could trigger updates.

## Existing games

Keep adoption mode and select only the tools/content you want. Without starting scenes selected, BigBang does not change scene contents or build order. When starting scenes are selected, an existing `SCN_BigBang` with authored startup but no Forge bootstrap blocks the mutation and explains that a project-specific integration is needed. Dirty target scenes must be resolved by the user. Existing scene bytes, GUIDs and unrelated dirty or untitled scenes are not disposable setup inputs.

Unity eligibility, matching scene names, a ready foundation and successful tool installation do **not** certify gameplay startup, existing save formats, multiplayer transports or optional modules. Review these contracts separately before adoption into a production game. No live Dreadvault installation or modification is part of this release's validation.

## Stop, reload and restart

Closing the window leaves the approved operation running. **Stop future steps** prevents later stages and retains completed changes. A dispatched native operation cannot be cancelled or rolled back by this UI; its eventual observed result is recorded. No request is automatically repeated.

A same-session script reload continues only from durable known state. A new Unity launch shows an interruption and requires **Resume / inspect interrupted setup**. Resume checks the saved scope, exact installed packages and current-session compilation. Unknown package outcomes can be reconciled locally without another native dispatch. Unknown documentation or scene effects require inspection in the owning tool and a new reviewed operation; they are never inferred successful or retried on startup. Changed package or scene inputs invalidate approval.

## Maintainer validation and central documentation impact

Read [the matching candidate evidence](AIUsabilityValidation.json). Controller simulations demonstrate decisions, not native vendor compatibility. The independent Git-resolved Editor suite checks compilation and preservation; full licensed-import, owner-content, bootstrap, visual and input acceptance must be recorded separately before release.

The central documentation owner must update the BigBang technique, Forge Setup route and catalogue only when this candidate is accepted: replace the six-action-only/no-combined-setup limitation with this explicit review flow, document manual-only God 0.40.0 separately from foundation API 1.1, retain the existing-game boundary and the exact four-target content confirmation. The user's approval authorizes this scoped extension; this package does not rewrite installed managed reference content. Authoritative guidance read for this change: Commandments 0.63.0, commit `681813498e7878c68c0b7f191528ce9f0cd29938`.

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
