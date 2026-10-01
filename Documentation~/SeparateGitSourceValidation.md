# BigBang 0.3.0 separate Git source validation

The prerequisite check previously also resolved the Git release. A readiness compilation could reload scripts and discard that selection, leaving successful compilation beside an empty source and disabled Install God. The UI now exposes separate local Check prerequisites and Get Latest Git Source actions. Installation resolves the latest stable compatible release again before freezing its commit.

All 105 BigBang Editor tests passed with zero failures/skips in each of three isolated Windows Unity 6000.6.3f1 projects: no vendors or God; licensed Odin 4.0.2.4 and Quantum Console 2.6.7 with existing God 0.27.0; and those licensed vendors without God. All resolved the candidate through Git. Regression coverage verifies local checks start no Git request, repeated clicks coalesce, source discovery after successful compilation/reload enables installation without another compilation, and installation refreshes/freezes the release while preserving existing packages and failing closed on Git errors.

The native source-button fixture passed in a fresh God-absent project. It observed successful vendor compilation, ran the local check, requested an actual script reload, then used GetLatestSource. It selected God 0.30.0 at 7b7e8b973b978f70b95f4f78c99712354cd8d5c2, retained SUCCEEDED compilation and enabled Install God without dispatching installation. Scenes (including dirty/untitled), settings, assets and unrelated packages retained their signatures. This discovered version is evidence from this run, not a future installation target.

Automated evidence is in [SeparateGitSource](../Evidence~/SeparateGitSource/). The native report tested candidate e747ac0d3f0b273cad22812733ccc209b5b044a3. The final 105-test suites tested d71f7419f625cb1aed1f73ac138a6853d7ac1b69, whose Editor production tree is unchanged. Package metadata, Editor dependency independence, theme parity, Unity import GUIDs and CRLF validation passed.

No rendered layout, physical keyboard or live consumer update is claimed. Visual checks remain skipped at the user's request, and the user will update BigBang manually. Existing 0.2.3 compilation fixes and 0.2.4 God-owned Commandments handoff remain preserved. Native installation/recovery/removal evidence for the prior implementation remains in the earlier validation reports; this run exercises the changed eligibility/source path without installing God.

Tested Editor tree: b295d6291aac63f3cc5990e20c21c5f63e6933ad. Tested Tests tree: c6b2e128c80661dc8008d65162828b0200aae31f.
