// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;

namespace Geurts.GameForge.BigBang.Editor
{
    internal enum CRUNCH_STAGE { IDLE, INSPECTING, PREVIEWING, REVIEW, REMOVING, VERIFYING, SUCCEEDED, FAILED, UNKNOWN }
    /// <summary>Stores the reviewed removal intent, frozen target identities and its current operation status.</summary>
    [Serializable] internal sealed class CrunchRecord
    {
        public int schemaVersion = 1;
        public CRUNCH_STAGE stage;
        public string message = "Select Preview removal. Opening BigCrunch changes nothing.";
        public string[] targets = Array.Empty<string>();
        public string[] retainedPins = Array.Empty<string>();
    }
    /// <summary>Carries the resolved identity and source of one package during a removal review.</summary>
    internal sealed class CrunchPackage
    {
        internal string Id, Version, Identity, Source;
        internal string[] Dependencies = Array.Empty<string>();
        internal bool Forge => IsForge(Id);
        /// <summary>Checks whether an identity belongs to the package namespace BigCrunch owns.</summary>
        /// <param name="id">The stable identity of the selected step or package.</param>
        /// <returns>True when the package has an eligible Forge identifier.</returns>
        internal static bool IsForge(string id) => id != null && System.Text.RegularExpressions.Regex.IsMatch(id, @"^com\.geurts\.gameforge\.[a-z0-9][a-z0-9._-]*$");
        internal string Key => Id + "|" + Version + "|" + Identity + "|" + Source;
    }
    /// <summary>Carries the terminal Unity package result and the observed package inventory.</summary>
    internal sealed class CrunchResult
    {
        internal bool Success;
        internal string Error;
        internal CrunchPackage[] Packages;
    }
    internal interface ICrunchPackages
    {
        /// <summary>Starts an explicit installed package inventory request.</summary>
        void List();
        /// <summary>Starts either the dry run or the confirmed grouped removal using frozen keep pins.</summary>
        /// <param name="ids">The exact reviewed Forge package identities for this request.</param>
        /// <param name="retainedPins">Exact versions of non-Forge packages to preserve through Unity’s operation.</param>
        /// <param name="dryRun">Whether Unity should only return its proposed package changes.</param>
        void Change(string[] ids, string[] retainedPins, bool dryRun);
        /// <summary>Retrieves a terminal result when the owned request is complete.</summary>
        /// <param name="result">Receives the completed package result, or null while pending.</param>
        /// <returns>True when a result is available.</returns>
        bool Poll(out CrunchResult result);
        /// <summary>Releases any request-owned assembly reload hold.</summary>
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
        /// <summary>Retains the narrow removal ports and restores recorded operation state.</summary>
        /// <param name="packages">The native package port or fixture recording its requests.</param>
        /// <param name="busy">The callback reporting the current host admission blocker.</param>
        /// <param name="stamp">The callback returning the current local review inputs.</param>
        /// <param name="save">The callback persisting the retained operation state.</param>
        /// <param name="cleanup">The callback deleting only verified removed packages’ owned settings files.</param>
        /// <param name="record">The installer or removal state maintained by the owning controller.</param>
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
        /// <summary>Begins explicit package inventory and removal planning when admission allows it.</summary>
        internal void Preview()
        {
            if (Reason.Length != 0) return;
            try { _reviewStamp = _stamp(); _before = null; Record.targets = Array.Empty<string>(); Record.retainedPins = Array.Empty<string>(); Set(CRUNCH_STAGE.INSPECTING, "Reading installed packages locally."); _packages.List(); }
            catch (Exception error) { Fail(error.Message); }
        }
        /// <summary>Accepts a confirmed review only while its recorded package inputs still match.</summary>
        /// <param name="confirmed">Whether the user explicitly accepted the recorded removal review.</param>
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
        /// <summary>Advances preview, native removal and resolved-graph verification through their recorded phases.</summary>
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
        /// <summary>Requires every target gone and every retained package identity preserved before cleanup.</summary>
        /// <param name="after">The installed inventory observed after the completed removal.</param>
        private void Verify(CrunchPackage[] after)
        {
            if (after == null) throw new InvalidOperationException("Resolved package graph is unavailable.");
            if (after.Any(p => p.Forge)) throw new InvalidOperationException("Forge packages remain in the resolved graph. No saved settings were deleted; preview again.");
            foreach (var kept in _before.Where(p => !p.Forge))
                if (!after.Any(p => p.Key == kept.Key)) throw new InvalidOperationException("Removal would also change " + kept.Id + ". Reconcile its dependency manually. No saved settings were deleted.");
        }
        /// <summary>Records the displayed removal stage and its actual result text.</summary>
        /// <param name="stage">The current operation stage.</param>
        /// <param name="message">The current operation explanation for the user.</param>
        private void Set(CRUNCH_STAGE stage, string message) { Record.stage = stage; Record.message = message; }
        /// <summary>Reports a failed operation and requires a fresh review before retry.</summary>
        /// <param name="message">The current operation explanation for the user.</param>
        private void Fail(string message)
        {
            Set(CRUNCH_STAGE.FAILED, message + " Preview current packages before another removal. An already dispatched Unity request may have changed packages.");
            try { _save(Record); } catch (Exception error) { Record.message += " Result could not be saved: " + error.Message; }
            finally { _packages.Release(); }
        }
    }
}
