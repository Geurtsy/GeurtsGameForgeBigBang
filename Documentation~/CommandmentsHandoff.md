# Commandments handoff after God installation

Applies to BigBang **0.2.4**, God **0.29.0** and Companion compatibility adapter **0.15.0**.

BigBang remains an independent initial installer. Resolve and freeze the compatible published God release, finish native UPM installation, and require fresh successful compilation/readback before enabling the existing **Open Game Forge God** menu handoff. Opening is explicit; failure to open God does not undo a successful installation.

God now includes the Commandments viewer, acquisition, explicit version checks, confirmed content updates and status. Point the user to **View Commandments** in God. First acquisition still needs God's one cancel-default confirmation for the exact managed content folder and three AI routes. BigBang must not acquire content, install the legacy adapter, set content consent, write AI routes or edit game design.

An existing older God is preserved; its ongoing update belongs to God or explicit Unity Package Manager action. Existing Companion users update God to 0.29.0 and Companion to the passive 0.15.0 adapter in either order. Package updates do not acquire content. Custom Editor references migrate to God's public API before adapter removal.

The supported future Editor boundary is `Geurts.GameForge.God.Editor.CommandmentsIntegration` API 1.0.0 and `CommandmentsSetupIntegration`, in God's Editor assembly. Angels can use these shared interfaces when implemented. BigBang keeps its current menu handoff and compile independence; it must not add a God/runtime documentation assembly reference or a second updater. No Angels implementation, runtime bootstrap, scene or Diagnostics change belongs to this handoff.

The authoritative [Commandments source](https://github.com/Geurtsy/GeurtsGameForge_Commandments) remains independent. Local Markdown remains readable without God. See its [0.41.0 migration](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/v0.41.0/Migrations/v0.41.0.md) for content boundaries and manual guide/code transition instructions.
