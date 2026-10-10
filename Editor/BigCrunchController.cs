// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;

namespace Geurts.GameForge.BigBang.Editor
{
    internal enum CRUNCH_STAGE { IDLE, INSPECTING, PREVIEWING, REVIEW, REMOVING, VERIFYING, SUCCEEDED, FAILED, UNKNOWN }
    [Serializable] internal sealed class CrunchRecord
    {
        public int schemaVersion = 1;
        public CRUNCH_STAGE stage;
        public string message = "Select Preview removal. Opening BigCrunch changes nothing.";
        public string[] targets = Array.Empty<string>();
        public string[] retainedPins = Array.Empty<string>();
    }
    internal sealed class CrunchPackage
    {
        internal string Id, Version, Identity, Source;
        internal string[] Dependencies = Array.Empty<string>();
        internal bool Forge => IsForge(Id);
        internal static bool IsForge(string id) => id != null && System.Text.RegularExpressions.Regex.IsMatch(id, @"^com\.geurts\.gameforge\.[a-z0-9][a-z0-9._-]*$");
        internal string Key => Id + "|" + Version + "|" + Identity + "|" + Source;
    }
    internal sealed class CrunchResult
    {
        internal bool Success;
        internal string Error;
        internal CrunchPackage[] Packages;
    }
    internal interface ICrunchPackages
    {
        void List();
        void Change(string[] ids, string[] retainedPins, bool dryRun);
        bool Poll(out CrunchResult result);
        void Release();
    }
    /// <summary>Explicit whole-Forge removal, with dry-run review, immutable intent and verified settings cleanup.</summary>
    internal sealed class BigCrunchController
    {
        private readonly ICrunchPackages _packages;
        private readonly Func<string> _busy, _stamp;
        private readonly Action<CrunchRecord> _save;
        private readonly Action<string[]> _cleanup;
        private CrunchPackage[] _before;
        private string _reviewStamp;
        internal CrunchRecord Record { get; }
        internal bool Active => Record.stage == CRUNCH_STAGE.INSPECTING || Record.stage == CRUNCH_STAGE.PREVIEWING || Record.stage == CRUNCH_STAGE.REMOVING || Record.stage == CRUNCH_STAGE.VERIFYING;
        internal string Reason => Active ? "Wait for the active Unity request; it cannot be cancelled." : _busy() ?? "";
        internal bool CanRemove => Record.stage == CRUNCH_STAGE.REVIEW && Reason.Length == 0;
        internal BigCrunchController(ICrunchPackages packages, Func<string> busy, Func<string> stamp, Action<CrunchRecord> save, Action<string[]> cleanup, CrunchRecord record = null)
        {
            _packages = packages; _busy = busy; _stamp = stamp; _save = save; _cleanup = cleanup;
            Record = record ?? new CrunchRecord();
            Record.retainedPins = Record.retainedPins ?? Array.Empty<string>();
            if (Record.schemaVersion != 1 || !Enum.IsDefined(typeof(CRUNCH_STAGE), Record.stage) || Record.targets == null || Record.targets.Any(id => !CrunchPackage.IsForge(id)))
                throw new InvalidOperationException("Invalid BigCrunch operation record. Inspect Library/GeurtsGameForgeBigBang/bigcrunch.json.");
            if (Record.stage != CRUNCH_STAGE.IDLE && Record.stage != CRUNCH_STAGE.SUCCEEDED && Record.stage != CRUNCH_STAGE.FAILED)
                Set(CRUNCH_STAGE.UNKNOWN, "Previous removal or review was interrupted. Preview current packages explicitly; no removal is repeated automatically.");
        }
        internal void Preview()
        {
            if (Reason.Length != 0) return;
            try { _reviewStamp = _stamp(); _before = null; Record.targets = Array.Empty<string>(); Record.retainedPins = Array.Empty<string>(); Set(CRUNCH_STAGE.INSPECTING, "Reading installed packages locally."); _packages.List(); }
            catch (Exception error) { Fail(error.Message); }
        }
        internal void Remove(bool confirmed)
        {
            if (!confirmed) { if (!Active) Set(CRUNCH_STAGE.IDLE, "Cancelled. Packages and settings are unchanged. Preview again to review removal."); return; }
            if (!CanRemove) return;
            try
            {
                if (_stamp() != _reviewStamp) throw new InvalidOperationException("Project package inputs changed. Preview again before uninstalling.");
                Set(CRUNCH_STAGE.REMOVING, "Removing all reviewed Forge packages, including BigBang. Unity supplies no numeric progress.");
                _save(Record); // Intent must be durable before self-removal can unload this assembly.
                _packages.Change(Record.targets.ToArray(), Record.retainedPins.ToArray(), false);
            }
            catch (Exception error) { Fail("Removal was not verified: " + error.Message); }
        }
        internal void Tick()
        {
            if (!Active) return;
            try
            {
                if (!_packages.Poll(out var result)) return;
                if (!result.Success) throw new InvalidOperationException(result.Error ?? "Unity request failed. Preview current packages before retrying.");
                if (Record.stage == CRUNCH_STAGE.INSPECTING)
                {
                    _before = result.Packages ?? throw new InvalidOperationException("Package inventory is unavailable.");
                    if (_stamp() != _reviewStamp) throw new InvalidOperationException("Package inputs changed during inspection. Preview again.");
                    Record.targets = _before.Where(p => p.Forge).Select(p => p.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
                    if (Record.targets.Length == 0) throw new InvalidOperationException("No Forge packages are installed.");
                    if (_before.Where(p => p.Forge).Any(p => p.Source != "Git" && p.Source != "Registry"))
                        throw new InvalidOperationException("An embedded or local Forge source is installed. Remove or reconcile it manually; BigCrunch never deletes source folders.");
                    var dependent = _before.FirstOrDefault(p => !p.Forge && p.Dependencies.Intersect(Record.targets, StringComparer.Ordinal).Any());
                    if (dependent != null) throw new InvalidOperationException(dependent.Id + " still depends on Forge. Remove that dependency manually before BigCrunch.");
                    // Removing God can lower registry constraints. Keep the actually installed versions,
                    // including indirect dependencies and Unity modules, in the same reviewed transaction.
                    Record.retainedPins = _before.Where(p => !p.Forge && (p.Source == "Registry" || p.Source == "BuiltIn"))
                        .Select(p => p.Id + "@" + p.Version).OrderBy(id => id, StringComparer.Ordinal).ToArray();
                    Set(CRUNCH_STAGE.PREVIEWING, "Unity is calculating removal with retained installed dependency versions, without changing the project.");
                    _packages.Change(Record.targets.ToArray(), Record.retainedPins.ToArray(), true);
                }
                else if (Record.stage == CRUNCH_STAGE.PREVIEWING)
                {
                    Verify(result.Packages);
                    if (_stamp() != _reviewStamp) throw new InvalidOperationException("Package inputs changed during preview. Preview again.");
                    Set(CRUNCH_STAGE.REVIEW, "Ready for review. " + Record.targets.Length + " Forge packages and their own saved settings will be removed. Installed registry/module versions will be pinned in the package manifest; indirect dependencies may become direct entries. BigBang closes after removal.");
                }
                else if (Record.stage == CRUNCH_STAGE.REMOVING)
                {
                    Set(CRUNCH_STAGE.VERIFYING, "Unity completed removal. Verifying the resolved package graph before deleting owned settings.");
                    _packages.List();
                }
                else if (Record.stage == CRUNCH_STAGE.VERIFYING)
                {
                    Verify(result.Packages); _cleanup(Record.targets.ToArray());
                    Set(CRUNCH_STAGE.SUCCEEDED, "All reviewed Forge packages and their owned saved settings were removed. Game assets, project documentation and third-party libraries were preserved. This does not certify project compilation after removal.");
                    _save(Record); _packages.Release();
                }
            }
            catch (Exception error) { Fail(error.Message); }
        }
        private void Verify(CrunchPackage[] after)
        {
            if (after == null) throw new InvalidOperationException("Resolved package graph is unavailable.");
            if (after.Any(p => p.Forge)) throw new InvalidOperationException("Forge packages remain in the resolved graph. No saved settings were deleted; preview again.");
            foreach (var kept in _before.Where(p => !p.Forge))
                if (!after.Any(p => p.Key == kept.Key)) throw new InvalidOperationException("Removal would also change " + kept.Id + ". Reconcile its dependency manually. No saved settings were deleted.");
        }
        private void Set(CRUNCH_STAGE stage, string message) { Record.stage = stage; Record.message = message; }
        private void Fail(string message)
        {
            Set(CRUNCH_STAGE.FAILED, message + " Preview current packages before another removal. An already dispatched Unity request may have changed packages.");
            try { _save(Record); } catch (Exception error) { Record.message += " Result could not be saved: " + error.Message; }
            finally { _packages.Release(); }
        }
    }
}
