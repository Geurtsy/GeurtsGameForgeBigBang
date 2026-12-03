# Steam preparation

## Help

The Steam API through Steamworks.NET is mandatory for BigBang installation readiness and its existing-God handoff. BigBang itself has no God, Steamworks.NET or licensed-library assembly dependency. Opening its window or Help does not install packages or start Steam. Step 2 contains the required Steam API action; step 3 verifies all required APIs and successful project compilation.

1. Open Tools > Geurts Game Forge > BigBang and check prerequisites.
2. Acquire licensed Odin Inspector and Quantum Console through their supported distributions.
3. Read the displayed Steamworks.NET source and choose Add Steamworks.NET, or add the same URL through Package Manager's Git URL control.
4. Finish import and successful compilation. Check prerequisites and Check Steamworks.NET. Resolve the latest God source separately, then Install God.

The tested wrapper is 2025.164.1, commit `c21a8f0e31c56ae8707130967faf491f7dd7c0d8`, SDK 1.64, native API version 10.51.08.25. Its supported project package source is:

```text
https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#c21a8f0e31c56ae8707130967faf491f7dd7c0d8
```

The exact maintained `2025.164.2-geurts.1` wrapper is also admitted after the independent Compatibility owner validates its exact prepared source and freshly verifies a Windows x64 target in a 64-bit Windows Editor. Use the central explicit Prepare/install flow; BigBang preserves existing sources and never installs a maintained wrapper automatically. Its SDK 1.64 origin, binary and managed API constants remain unchanged. Unknown versions fail closed. Detailed patch definitions and target limits belong only to Compatibility.

The vendor may write `steam_appid.txt` containing sample 480 and add `STEAMWORKS_NET` during import. File presence and symbols grant no native activation consent. BigBang calls no Steam API, loads no Steam native DLL and needs no client, App ID, account or network for local readiness. Acquisition uses the network only when explicitly requested.

Checks inspect the official Git resolution, exact version/commit, current Editor assembly participation and actual managed signatures, native binary PE architecture/hash, importer settings, duplicates and current compilation inputs. A name, stale loaded assembly or symbol alone cannot pass. Unknown evidence is actionable. The tested profile is intentionally exact; a different installation requires deliberate manual reconciliation and a newer compatibility profile after testing.

An active UPM request continues when the window closes. After interrupted reload, use Check Steamworks.NET to inspect the actual local result before another Add. Stop undispatched Steam validation stops polling readiness; it cannot undo Unity's dispatched request. Existing or differing imports and installed God are preserved. BigBang's Open Game Forge God action waits for the same mandatory Steam API verification; it never reinstalls God to enforce this requirement.

For a project unable to compile, use Package Manager directly, repair imports and Console errors, then recheck. Importing the wrapper prepares local dependencies; it does not verify a native session, identity, overlay, game App ID or customer release. Steam distribution and the game's release pipeline remain deferred.

Supported BigBang code remains its independent owner API; initial installation and wrapper acquisition use the same controller as the window. No provider-owned Steam runtime is installed automatically. Consumers update published packages manually.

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

## Checksum-free SDK admission (0.9.2)

Steam native binaries are checked for readable x64 PE headers and supported plugin settings without binary checksums or fixed byte lengths. Package identity/version and Git source selection remain required. Release evidence does not use source/content checksum equality; native tests and zero-warning compiler qualification remain mandatory. These checks do not establish native Steam acceptance.

Compilation input observations also use readable normalized paths, lengths and modification times instead of content digests. Unreadable or exclusively locked inputs remain Unknown, and failed/incomplete compiler cycles remain blockers. These observations do not establish byte integrity.
