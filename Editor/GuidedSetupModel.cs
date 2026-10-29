// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Ordered owned phases of a reviewed initial operation.</summary>
    internal enum GUIDED_SETUP_STAGE { IDLE, REVIEW, PACKAGES, LIBRARIES, GOD, DOCUMENTATION, SCENES, COMPLETE }
    /// <summary>Written operation states independent of download or installation percentages.</summary>
    internal enum GUIDED_SETUP_STATE { IDLE, REVIEWING, RUNNING, WAITING, STOPPED, FAILED, INTERRUPTED, COMPLETE }

    /// <summary>Exact installed package identity retained across a reviewed setup operation.</summary>
    [Serializable]
    internal sealed class GuidedPackageIdentity
    {
        public string name, version, source, commit, packageIdentifier;
    }

    /// <summary>Bounded initial-setup choices and evidence, never consent for future updates.</summary>
    [Serializable]
    internal sealed class GuidedSetupPlan
    {
        public InstallationTarget god;
        public GuidedPackageIdentity[] retainedPackages = Array.Empty<GuidedPackageIdentity>();
        public string[] additions = Array.Empty<string>();
        public bool existingGame, documentation, scenes, godAlreadyInstalled;
        public string projectIdentity, packageFingerprint, sceneFingerprint, review, compatibility;
    }

    /// <summary>One persisted operation with its reviewed plan, current stage and actual outcomes.</summary>
    [Serializable]
    internal sealed class GuidedSetupRecord
    {
        public int schemaVersion = 1, completedStages, compilationBeforeDispatch;
        public string session, operationIdentifier, message = "Choose Start setup to inspect this project.", nativeResult;
        public GUIDED_SETUP_STAGE stage;
        public GUIDED_SETUP_STATE state;
        public GuidedSetupPlan plan;
        public bool approved, dispatched, nativeCompleted, nativeSucceeded, reconciled, compilationRequested, compilationRequired, stopRequested, contentStarted, sceneStarted;
    }

    /// <summary>Observable native result; absence never implies successful installation.</summary>
    internal sealed class GuidedNativeResult
    {
        internal bool success;
        internal string detail;
    }

    /// <summary>Unity boundaries used by the guided controller and focused lifecycle regressions.</summary>
    internal interface IGuidedSetupHost
    {
        string BusyReason { get; }
        bool NativeBusy { get; }
        bool ContentBusy { get; }
        bool SceneBusy { get; }
        bool ContentFailed { get; }
        string ContentMessage { get; }
        Readiness Inspect(InstallationTarget target);
        string ValidatePlan(GuidedSetupPlan plan, bool scenes);
        string VerifyPackages(GuidedSetupPlan plan, bool god);
        void CapturePackageFingerprint(GuidedSetupPlan plan);
        void BeginPackages(GuidedSetupPlan plan, string[] additions);
        bool PollPackages(out GuidedNativeResult result);
        void CancelUndispatchedPackages();
        void ReleasePackages();
        void RequestCompilation();
        bool FoundationReady(out string reason);
        bool BeginDocumentation();
        bool BootstrapReady(out string reason);
        void SetupBootstrap();
        bool PollBootstrap();
    }

    /// <summary>Advances one approved setup without retries, duplicate native dispatch or startup consent.</summary>
    internal sealed class GuidedSetupController
    {
        private readonly IGuidedSetupHost _host;
        private readonly Action<GuidedSetupRecord> _save;
        private readonly string _session;
        private bool _checking;
        internal GuidedSetupRecord Record { get; }
        internal bool OwnsOperation => Record.approved && Record.state != GUIDED_SETUP_STATE.COMPLETE &&
            Record.state != GUIDED_SETUP_STATE.STOPPED && Record.state != GUIDED_SETUP_STATE.FAILED && Record.state != GUIDED_SETUP_STATE.INTERRUPTED;

        /// <summary>Restores same-session continuation; a new launch or uncertain side effect requires explicit reconciliation.</summary>
        internal GuidedSetupController(GuidedSetupRecord record, IGuidedSetupHost host, Action<GuidedSetupRecord> save, string session)
        {
            Record = record ?? new GuidedSetupRecord(); _host = host; _save = save; _session = session;
            if (Record.schemaVersion != 1 || !Enum.IsDefined(typeof(GUIDED_SETUP_STAGE), Record.stage) || !Enum.IsDefined(typeof(GUIDED_SETUP_STATE), Record.state))
                throw new InvalidDataException("Unsupported guided setup state. Preserve and inspect Library/GeurtsGameForgeBigBang/guided_setup.json.");
            if (Record.approved && Record.plan?.god == null) throw new InvalidDataException("The saved approval has no exact God target.");
            if (Record.approved) Record.plan.god.Validate();
            if (Record.approved && Record.state != GUIDED_SETUP_STATE.COMPLETE && Record.state != GUIDED_SETUP_STATE.STOPPED &&
                (Record.session != session || Record.dispatched && !Record.nativeCompleted || Record.contentStarted || Record.sceneStarted))
            {
                Record.state = GUIDED_SETUP_STATE.INTERRUPTED;
                Record.message = "Setup was interrupted. Resume inspects the saved exact plan and outcomes before any further work. No action is repeated automatically.";
            }
        }

        /// <summary>Stores the concrete review without authorizing any installation or content changes.</summary>
        internal void Review(GuidedSetupPlan plan)
        {
            if (OwnsOperation || _host.NativeBusy) throw new InvalidOperationException("Stop or finish the current setup first.");
            if (Record.approved && Record.dispatched && !Record.nativeCompleted && !Record.reconciled) throw new InvalidOperationException("Resume and inspect the unknown native outcome before replacing its reviewed plan.");
            plan.god.Validate();
            Record.plan = plan; Record.session = _session; Record.operationIdentifier = Guid.NewGuid().ToString("N");
            Record.approved = Record.dispatched = Record.nativeCompleted = Record.nativeSucceeded = Record.stopRequested = Record.contentStarted = Record.sceneStarted = Record.compilationRequested = Record.compilationRequired = false;
            Record.completedStages = 0; Record.nativeResult = null; Record.stage = GUIDED_SETUP_STAGE.REVIEW;
            Record.reconciled = false;
            Set(GUIDED_SETUP_STATE.REVIEWING, "Review the proposed effects, then choose Approve setup. Nothing has been installed.");
        }

        /// <summary>Accepts only the displayed unchanged plan for this initial operation.</summary>
        internal void Approve()
        {
            if (Record.state != GUIDED_SETUP_STATE.REVIEWING) return;
            string reason = _host.ValidatePlan(Record.plan, true);
            if (!string.IsNullOrEmpty(reason)) { Set(GUIDED_SETUP_STATE.FAILED, reason + " Start setup again to review the changed inputs."); return; }
            Record.approved = true; Record.stage = GUIDED_SETUP_STAGE.PACKAGES;
            Set(GUIDED_SETUP_STATE.RUNNING, "Approved initial setup. Preparing the reviewed prerequisites.");
        }

        /// <summary>Stops future steps; an already dispatched native or content action retains its actual result.</summary>
        internal void Stop()
        {
            Record.stopRequested = true;
            _host.CancelUndispatchedPackages();
            bool active = _host.NativeBusy || _host.ContentBusy || _host.SceneBusy;
            Set(active ? GUIDED_SETUP_STATE.RUNNING : GUIDED_SETUP_STATE.STOPPED,
                active ? "Stopping after the active owner finishes. Its dispatched changes cannot be cancelled or rolled back here." : "Setup stopped. Completed changes are retained; no future step will run.");
        }

        /// <summary>Reconciles saved package outcomes explicitly and never repeats an unknown content or scene mutation.</summary>
        internal void Resume()
        {
            if (!Record.approved || _host.NativeBusy || _host.ContentBusy || _host.SceneBusy) return;
            if (Record.contentStarted || Record.sceneStarted)
            { Set(GUIDED_SETUP_STATE.FAILED, "The previous content or scene result is unknown. Inspect it in the owning tool, then Start setup for a new review and confirmation. No mutation was repeated."); return; }
            Record.reconciled = true;
            string reason = Record.dispatched ? _host.VerifyPackages(Record.plan, Record.stage == GUIDED_SETUP_STAGE.GOD) : _host.ValidatePlan(Record.plan, false);
            if (!string.IsNullOrEmpty(reason)) { Set(GUIDED_SETUP_STATE.FAILED, reason + " Start setup for a fresh review; existing content is retained."); return; }
            if (Record.dispatched)
            {
                Record.nativeCompleted = Record.nativeSucceeded = true;
                Record.nativeResult = "Explicit reconciliation verified the exact installed packages; the original native result was not observed.";
                _host.CapturePackageFingerprint(Record.plan);
            }
            // Compilation serials belong to one Editor launch. Readiness still requires evidence from this launch.
            if (Record.session != _session) { Record.compilationBeforeDispatch = -1; Record.compilationRequired = true; }
            Record.session = _session; Record.stopRequested = false; Record.compilationRequested = false;
            Set(GUIDED_SETUP_STATE.RUNNING, "Resuming the approved scope after explicit local reconciliation.");
        }

        /// <summary>Runs at most one stage transition, using native completion and current readiness evidence.</summary>
        internal void Tick()
        {
            if (_checking || !OwnsOperation && !_host.NativeBusy && !_host.SceneBusy) return;
            _checking = true;
            try { Advance(); }
            catch (Exception error) { Set(GUIDED_SETUP_STATE.FAILED, "Setup failed: " + error.GetBaseException().Message + " Completed changes are retained. Inspect the result before starting another review."); }
            finally { _checking = false; }
        }

        /// <summary>Serializes stage dispatch and records completion before releasing any held script reload.</summary>
        private void Advance()
        {
            if (_host.NativeBusy)
            {
                if (!_host.PollPackages(out GuidedNativeResult result)) return;
                try
                {
                    Record.nativeCompleted = true; Record.nativeSucceeded = result.success; Record.nativeResult = result.detail;
                    Save();
                    if (!result.success) { Set(Record.stopRequested ? GUIDED_SETUP_STATE.STOPPED : GUIDED_SETUP_STATE.FAILED, "Package preparation did not complete: " + result.detail); return; }
                    string verification = _host.VerifyPackages(Record.plan, Record.stage == GUIDED_SETUP_STAGE.GOD);
                    if (!string.IsNullOrEmpty(verification)) { Set(GUIDED_SETUP_STATE.FAILED, "Package result needs inspection: " + verification); return; }
                    _host.CapturePackageFingerprint(Record.plan); Save();
                }
                finally { _host.ReleasePackages(); }
            }
            if (Record.sceneStarted)
            {
                if (!_host.PollBootstrap()) return;
                if (!_host.BootstrapReady(out string sceneReason)) { Set(GUIDED_SETUP_STATE.FAILED, "Scene setup is incomplete: " + sceneReason); return; }
                Record.sceneStarted = false; Save();
            }
            if (Record.contentStarted)
            {
                if (_host.ContentBusy) { Record.message = _host.ContentMessage; return; }
                Record.contentStarted = false;
                if (_host.ContentFailed || !_host.FoundationReady(out _)) { Set(GUIDED_SETUP_STATE.FAILED, "Documentation did not complete: " + _host.ContentMessage); return; }
                Next(GUIDED_SETUP_STAGE.SCENES, "Documentation owner completed and local foundation is ready.");
            }
            if (Record.stopRequested) { Set(GUIDED_SETUP_STATE.STOPPED, "Setup stopped. Completed changes and the native outcome are retained."); return; }
            if (!OwnsOperation) return;
            if (!string.IsNullOrEmpty(_host.BusyReason)) { Record.message = _host.BusyReason; return; }
            if (Record.state != GUIDED_SETUP_STATE.RUNNING && !(Record.state == GUIDED_SETUP_STATE.WAITING && Record.stage == GUIDED_SETUP_STAGE.LIBRARIES)) return;
            if (Record.stage == GUIDED_SETUP_STAGE.DOCUMENTATION || Record.stage == GUIDED_SETUP_STAGE.SCENES)
            {
                string reason = _host.VerifyPackages(Record.plan, true);
                if (!string.IsNullOrEmpty(reason)) { Set(GUIDED_SETUP_STATE.FAILED, reason); return; }
                Readiness current = _host.Inspect(Record.plan.god);
                if (!RequireCompilation(current)) return;
                if (!current.Entry || !string.IsNullOrEmpty(current.GodBlockReason))
                { Set(GUIDED_SETUP_STATE.FAILED, current.EntryDetails + " " + current.GodBlockReason); return; }
            }
            switch (Record.stage)
            {
                case GUIDED_SETUP_STAGE.PACKAGES:
                    if (!Record.dispatched && Record.plan.additions.Length > 0) { Dispatch(Record.plan.additions); return; }
                    Next(GUIDED_SETUP_STAGE.LIBRARIES, "Required package preparation is complete. Checking licensed libraries."); break;
                case GUIDED_SETUP_STAGE.LIBRARIES:
                    Readiness libraries = _host.Inspect(Record.plan.god);
                    if (!libraries.Odin || !libraries.Quantum)
                    { Set(GUIDED_SETUP_STATE.WAITING, "Your input is needed: import your licensed Odin Inspector and Quantum Console with Unity's native import selection. Setup continues after a successful import. " + (!libraries.Odin ? libraries.OdinDetails : libraries.QuantumDetails)); return; }
                    if (!RequireCompilation(libraries)) return;
                    if (!libraries.Steam) { Set(GUIDED_SETUP_STATE.FAILED, libraries.SteamDetails); return; }
                    Next(GUIDED_SETUP_STAGE.GOD, "Prerequisites verified. Preparing the exact reviewed God release."); break;
                case GUIDED_SETUP_STAGE.GOD:
                    if (!Record.plan.godAlreadyInstalled && !Record.dispatched) { Dispatch(new[] { Record.plan.god.Source }); return; }
                    string packageReason = _host.VerifyPackages(Record.plan, true);
                    if (!string.IsNullOrEmpty(packageReason)) { Set(GUIDED_SETUP_STATE.FAILED, packageReason); return; }
                    Readiness god = _host.Inspect(Record.plan.god);
                    if (!RequireCompilation(god)) return;
                    if (!god.Entry || !string.IsNullOrEmpty(god.GodBlockReason)) { Set(GUIDED_SETUP_STATE.FAILED, god.EntryDetails + " " + god.GodBlockReason); return; }
                    Next(GUIDED_SETUP_STAGE.DOCUMENTATION, "God's exact source and successful compilation are verified."); break;
                case GUIDED_SETUP_STAGE.DOCUMENTATION:
                    if (!Record.plan.documentation) { Next(GUIDED_SETUP_STAGE.SCENES, "Documentation acquisition was not selected."); return; }
                    string contentDrift = _host.ValidatePlan(Record.plan, false);
                    if (!string.IsNullOrEmpty(contentDrift)) { Set(GUIDED_SETUP_STATE.FAILED, contentDrift + " Start setup to review the changed inputs."); return; }
                    // The content owner shows its own one cancel-default confirmation now, before acquisition.
                    Record.contentStarted = true; Save();
                    if (!_host.BeginDocumentation())
                    { Record.contentStarted = false; Set(GUIDED_SETUP_STATE.WAITING, "Documentation was not started. Resume offers the owner's confirmation again; cancellation changed no managed content."); }
                    else Set(GUIDED_SETUP_STATE.RUNNING, "Waiting for God's documentation operation. " + _host.ContentMessage);
                    break;
                case GUIDED_SETUP_STAGE.SCENES:
                    if (Record.plan.scenes)
                    {
                        string drift = _host.ValidatePlan(Record.plan, true);
                        if (!string.IsNullOrEmpty(drift)) { Set(GUIDED_SETUP_STATE.FAILED, drift + " Review again before scene changes."); return; }
                        if (!_host.FoundationReady(out string foundationReason)) { Set(GUIDED_SETUP_STATE.FAILED, foundationReason); return; }
                        if (!_host.BootstrapReady(out _))
                        {
                            // Save intent first. A reload here cannot repeat an unknown scene mutation.
                            Record.sceneStarted = true; Save(); _host.SetupBootstrap();
                            if (!_host.PollBootstrap()) return;
                            if (!_host.BootstrapReady(out string bootstrapReason)) { Set(GUIDED_SETUP_STATE.FAILED, "Scene setup is incomplete: " + bootstrapReason); return; }
                            Record.sceneStarted = false;
                        }
                    }
                    Next(GUIDED_SETUP_STAGE.COMPLETE, Record.plan.scenes ? "Basic setup complete: prerequisites, God, documentation and starting scenes verified. Future updates require a separate explicit action." : "Selected Forge tools prepared. Existing game startup, saves and networking were not integrated or certified. Future updates require a separate explicit action.");
                    Record.state = GUIDED_SETUP_STATE.COMPLETE; Save(); break;
            }
        }

        /// <summary>Requires one observed clean compilation and does not loop after a failure or unknown cycle.</summary>
        private bool RequireCompilation(Readiness readiness)
        {
            if (readiness.Compilation == COMPILE_STATE.FAILED) { Set(GUIDED_SETUP_STATE.FAILED, readiness.CompileDetails); return false; }
            bool fresh = !Record.compilationRequired || readiness.CompilationSerial > Record.compilationBeforeDispatch;
            if (readiness.Compilation == COMPILE_STATE.SUCCEEDED && fresh) { Record.compilationRequired = false; return true; }
            if (readiness.Compilation == COMPILE_STATE.RUNNING) return false;
            if (Record.compilationRequested) { Set(GUIDED_SETUP_STATE.WAITING, "Compilation evidence is still unknown. Resolve the reported input problem, then Resume. " + readiness.CompileDetails); return false; }
            Record.compilationRequested = true; Save(); _host.RequestCompilation();
            Record.message = "Waiting for one successful compilation and script reload."; return false;
        }

        /// <summary>Persists exact intent before a single supported native request.</summary>
        private void Dispatch(string[] additions)
        {
            string reason = _host.ValidatePlan(Record.plan, false);
            if (!string.IsNullOrEmpty(reason)) { Set(GUIDED_SETUP_STATE.FAILED, reason + " Start setup to review the changed inputs."); return; }
            Record.dispatched = true; Record.nativeCompleted = Record.nativeSucceeded = false;
            Record.compilationRequired = true;
            Record.compilationBeforeDispatch = _host.Inspect(Record.plan.god).CompilationSerial;
            Record.message = Record.stage == GUIDED_SETUP_STAGE.GOD ? "Installing reviewed God. Unity supplies no numeric progress." : "Preparing reviewed Unity packages and Steamworks.NET. Unity supplies no numeric progress.";
            Save(); _host.BeginPackages(Record.plan, additions);
        }

        /// <summary>Records a verified stage and clears only that completed stage's dispatch flags.</summary>
        private void Next(GUIDED_SETUP_STAGE stage, string message)
        {
            Record.completedStages++; Record.stage = stage; Record.dispatched = Record.nativeCompleted = Record.nativeSucceeded = Record.compilationRequested = false;
            Set(GUIDED_SETUP_STATE.RUNNING, message);
        }

        /// <summary>Persists changed status before another side effect can be attempted.</summary>
        private void Set(GUIDED_SETUP_STATE state, string message)
        { if (Record.state == state && Record.message == message) return; Record.state = state; Record.message = message; Save(); }

        /// <summary>Fails closed if the approved operation cannot be durably recorded.</summary>
        private void Save()
        {
            try { _save(Record); }
            catch { Record.state = GUIDED_SETUP_STATE.FAILED; Record.message = "Setup state could not be saved. No further step is authorized; inspect the storage error."; throw; }
        }
    }
}
