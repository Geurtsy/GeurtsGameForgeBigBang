# Geurts Game Forge BigBang

Version **0.1.0**. Independent Windows Editor installer for Unity **6000.6.3f1**.

BigBang prepares licensed prerequisites, installs one immutable God release, verifies package identity and compilation, and offers an explicit God handoff. It compiles before God, Odin Inspector, Quantum Console, Input System, uGUI or TextMesh Pro is installed, including with a stale `ODIN_INSPECTOR` symbol.

Supported target: **God 0.27.0**, commit `3f3c7795ecf01202ec97fcb91ec0db910adbeb2b` in `Geurtsy/com.geurts.gameforge.god`. Compatibility validation uses Odin Inspector **4.0.2.4** and Quantum Console **2.6.7**. See the [getting-started guide](Documentation~/GettingStarted.md), [architecture](Documentation~/Architecture.md), and [validation evidence](Documentation~/Validation.md) for actual coverage and remaining acceptance gates.

Open **Tools > Geurts Game Forge > BigBang**. Opening the window displays local state only. Use **Check prerequisites**, native library acquisition/import, **Install God**, then **Open Game Forge God**.

BigBang owns initial installation only. God owns runtime initialization, `SCN_BigBang`, ongoing package management and later project setup. Documentation Companion remains optional and owns documentation acquisition. BigBang does not configure scenes, Build Profiles, project Git, optional bricks or game design.

The package is at the repository root. Install an immutable released commit using Unity Package Manager's **Install package from git URL**. Git and access to this private repository are required. Candidate branches are development artifacts and are not released packages.
