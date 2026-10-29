# BigBang Editor layout

The primary flow in 0.9.0 is **Start setup → review → Approve setup**, with explicit existing-game adoption and separate owner confirmations. Read [Guided setup and preservation](GuidedSetup.md). The six manual actions below remain available in a collapsed recovery section. Guided setup requires a published manual-only God 0.40.0 or newer; a draft is not substituted. See the matching candidate evidence for unverified acceptance.

**Version:** 0.9.0

## Help

BigBang and BigCrunch use one scrolling content area, including their headers and operation controls, so the 360 by 300 supported minimum retains reachable content. The six setup steps retain their written status and borders. God source lookup, installation and handoff controls sit beside their relevant steps and remain outside collapsed instructions. Long Git source fields stack label and value. Status icons retain a fixed size while their text wraps. The generated theme is maintained from the canonical God source and remains independent of God and vendor assemblies.

Resize or dock the window normally. Expand Help or a step to read its local instructions, and scroll to the related action. Long explanations increase content height rather than covering the next control. Text remains selectable. Opening and changing section expansion does not acquire packages, update content or alter authored values.

Roots already marked with the Forge theme also respond to width changes. Reapplying the theme preserves one stylesheet and the edited values while fields switch between narrow and wide layouts.

## Validation

The release's [current evidence](AIUsabilityValidation.json) records the exact candidate sources, Editor checks, native appearance environments and remaining limits. Prior releases remain historical. The current catalogue selects published installation sources; consumer adoption remains manual.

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
