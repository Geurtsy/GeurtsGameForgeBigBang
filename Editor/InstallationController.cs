// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Owns one serialized install, including reload recovery and explicit retry eligibility.</summary>
    internal sealed class InstallationController
    {
        private InstallationTarget _release;
        private readonly IReleaseResolver _resolver;
        private bool _releaseKnown, _installAfterResolution, _resolutionCancelled;
        internal InstallationTarget SelectedRelease => _releaseKnown ? _release : null;
        private readonly IPackageAdapter _packages;
        private readonly IReadinessProbe _probe;
        private readonly IOperationStore _store;
        private readonly IGodHandoff _handoff;
        private readonly string _session;
        private readonly Func<string> _externalReason;
        private bool _listing, _resumeVerification;
        internal OperationRecord Record { get; private set; }
        internal Readiness Readiness { get; private set; }
        internal InstalledGod Installed { get; private set; }
        internal string StorageError { get; private set; }
        internal bool ResolvingRelease => _resolver?.Busy ?? false;
        internal bool Active => (_resolver?.Busy ?? false) || _packages.Busy || Record.stage == INSTALL_STAGE.INSTALLING || Record.stage == INSTALL_STAGE.VALIDATING;
        internal string InstallReason => !string.IsNullOrEmpty(StorageError) ? StorageError :
            Active ? "Wait for the current operation. Closing the window does not cancel Unity's request." :
            !Record.inventoryKnown ? "Select Check prerequisites to inspect the installed packages first." :
            Installed != null ? "God is already installed. BigBang preserves its version and source." :
            !_releaseKnown ? "Select Get Latest Git Source to find the latest published God release, then install." :
            Readiness?.BlockReason ?? "Select Check prerequisites.";
        internal bool CanInstall => string.IsNullOrEmpty(InstallReason);
        internal string OpenReason => Record.stage != INSTALL_STAGE.READY ? "God must pass installation and compilation verification first." :
            Readiness?.GodBlockReason ?? "Select Check prerequisites.";
        internal bool CanOpen => string.IsNullOrEmpty(OpenReason);

        /// <summary>Restores one manual operation and observes shared guided ownership before any explicit action.</summary>
        internal InstallationController(InstallationTarget release, IPackageAdapter packages, IReadinessProbe probe,
            IOperationStore store, IGodHandoff handoff, string session, IReleaseResolver resolver = null, Func<string> externalReason = null)
        {
            release.Validate(); _release = release.Freeze(); _packages = packages; _probe = probe;
            _store = store; _handoff = handoff; _session = session; _resolver = resolver; _releaseKnown = resolver == null; _externalReason = externalReason;
            try { Record = store.Load(); }
            catch (Exception exception) { StorageError = "Operation state could not be read. " + exception.Message; }
            Record = Record ?? new OperationRecord { stage = INSTALL_STAGE.NOT_CHECKED, session = session };
            if (Record.schemaVersion != 1) StorageError = "Unsupported saved operation schema. Review Library/GeurtsGameForgeBigBang/operation.json manually.";
            if (Record.target != null) try { Record.target.Validate(); } catch (Exception exception) { StorageError = exception.Message; }
            if (Record.session != session)
            {
                Record.inventoryKnown = false;
                if (Record.stage != INSTALL_STAGE.NOT_CHECKED)
                    SetLocal(INSTALL_STAGE.UNKNOWN, "Previous Unity session: select Check prerequisites to reconcile the interrupted or saved outcome.");
            }
            else if (Record.stage == INSTALL_STAGE.CHECKING)
                SetLocal(INSTALL_STAGE.UNKNOWN, "Setup check interrupted by reload. Check prerequisites, then Get Latest Git Source; no installation was dispatched.");
            else if (Record.stage == INSTALL_STAGE.INSTALLING || Record.stage == INSTALL_STAGE.VALIDATING)
            {
                // A reload never re-submits an Add. Only an observed success can resume validation locally.
                _resumeVerification = Record.requestCompleted && Record.requestSucceeded;
                if (!_resumeVerification) SetLocal(INSTALL_STAGE.UNKNOWN, "The request handle was lost during reload. Select Check prerequisites before any retry.");
            }
            Installed = packages.ReadLocal();
        }

        internal void Check()
        {
            if (!PrepareCheck()) return;
            try { ListPackages(); }
            catch (Exception exception) { FailUnknown(exception.Message); }
        }

        /// <summary>Explicitly retrieves the current God release independently of the local prerequisite action.</summary>
        internal void GetLatestSource()
        {
            if (!PrepareCheck()) return;
            try
            {
                if (_resolver != null) { Resolve(false); return; }
                ListPackages();
            }
            catch (Exception exception) { FailUnknown(exception.Message); }
        }

        /// <summary>Requires exclusive local readiness and resets stale session counters before a manual check.</summary>
        private bool PrepareCheck()
        {
            if (!string.IsNullOrEmpty(_externalReason?.Invoke())) return false;
            if (_packages.Busy || ResolvingRelease || !string.IsNullOrEmpty(StorageError)) return false;
            Readiness = _probe.Inspect(Target);
            if (!string.IsNullOrEmpty(Readiness.BusyReason)) { Record.message = Readiness.BusyReason; return false; }
            // Compilation serials belong to one Unity launch; an old session's counter cannot gate this launch.
            // The explicit check still requires successful evidence observed in the current session.
            if (Record.session != _session) Record.compilationAtStart = -1;
            Record.session = _session; Record.compilationRequested = false;
            Record.inventoryKnown = false; _resumeVerification = false;
            return true;
        }

        private void ListPackages()
        { _packages.List(); _listing = true; Set(INSTALL_STAGE.CHECKING, "Checking local Unity Package Manager state."); }

        private void Resolve(bool install)
        {
            _releaseKnown = false; _installAfterResolution = install; _resolutionCancelled = false;
            Set(INSTALL_STAGE.CHECKING, "Checking the latest published compatible God release in its official Git repository.");
            _resolver.Begin();
        }

        /// <summary>Rechecks a manual install without conflicting with an approved guided operation.</summary>
        internal void Install()
        {
            if (!string.IsNullOrEmpty(_externalReason?.Invoke())) return;
            if (!CanInstall) return;
            if (_resolver != null)
            {
                try { Resolve(true); } catch (Exception exception) { FailUnknown(exception.Message); }
                return;
            }
            DispatchInstall();
        }

        private void DispatchInstall()
        {
            Readiness = _probe.Inspect(_release);
            Installed = _packages.ReadLocal();
            if (Installed != null) { Reconcile(); return; }
            if (!string.IsNullOrEmpty(Readiness.BlockReason)) { Set(INSTALL_STAGE.PREREQUISITES, Readiness.BlockReason); return; }
            Record = new OperationRecord
            {
                session = _session, operationId = Guid.NewGuid().ToString("N"), target = _release.Freeze(),
                compilationAtStart = Readiness.CompilationSerial, stage = INSTALL_STAGE.INSTALLING,
                message = "Installing God. Unity Package Manager supplies no numeric progress.", inventoryKnown = true,
                dispatched = true
            };
            // Intent, including the frozen immutable source, must survive before native dispatch.
            if (!Persist()) { Record.dispatched = false; SetLocal(INSTALL_STAGE.INSTALLATION_FAILED, StorageError); return; }
            try { _packages.Add(Record.target.Source); }
            catch (Exception exception) { FailUnknown("Dispatch outcome unknown: " + exception.Message); }
        }

        internal void Tick()
        {
            try { TickCore(); }
            catch (Exception exception) { FailUnknown("Verification could not complete: " + exception.Message); }
        }

        private void TickCore()
        {
            if (_resolver != null && _resolver.Poll(out ReleaseResult release))
            {
                if (_resolutionCancelled) { _resolutionCancelled = false; return; }
                if (!string.IsNullOrEmpty(release.Error) || release.Target == null)
                { _releaseKnown = false; _installAfterResolution = false; FailUnknown(release.Error ?? "No verified God release available."); return; }
                release.Target.Validate(); _release = release.Target.Freeze(); _releaseKnown = true;
                if (_installAfterResolution) { _installAfterResolution = false; DispatchInstall(); }
                else ListPackages();
            }
            if (_packages.Poll(out PackageResult result))
            {
                if (_listing)
                {
                    _listing = false;
                    if (!result.Success) { FailUnknown(result.Error); return; }
                    Record.inventoryKnown = true; Installed = result.God;
                    Readiness = _probe.Inspect(Target);
                    Reconcile();
                }
                else
                {
                    Record.requestCompleted = true; Record.requestSucceeded = result.Success;
                    Record.nativeResult = result.Description; Record.error = result.Error;
                    if (!result.Success) { Record.inventoryKnown = false; Set(INSTALL_STAGE.INSTALLATION_FAILED, "Installation failed. " + result.Error + " Select Check prerequisites before Retry."); return; }
                    _resumeVerification = true;
                    Set(INSTALL_STAGE.VALIDATING, "Installed - validating package identity, source, commit and compilation.");
                }
            }
            if (_resumeVerification)
            {
                Readiness = _probe.Inspect(Target); Installed = _packages.ReadLocal();
                if (!string.IsNullOrEmpty(Readiness.BusyReason)) return;
                Reconcile();
            }
        }

        private InstallationTarget Target => Record.target ?? _release;

        private void Reconcile()
        {
            if (Installed != null && !Installed.Matches(Target))
            {
                _resumeVerification = false;
                Set(INSTALL_STAGE.EXISTING_UNSUPPORTED, "Existing God preserved: " + Installed.Description + ". Selected God release: " + Target.version + ". Reconcile through God or Unity Package Manager manually.");
                return;
            }
            if (Installed == null)
            {
                _resumeVerification = false;
                if (Record.dispatched && Record.requestSucceeded)
                { Record.inventoryKnown = false; Set(INSTALL_STAGE.UNKNOWN, "UPM reported success, but no registered God is available. Select Check prerequisites to reconcile before any retry."); return; }
                if (Record.dispatched && !Record.requestCompleted)
                { Set(INSTALL_STAGE.UNKNOWN, "Outcome unknown - no resolved God found after the explicit local check. Retry is available when prerequisites pass; an active Unity request cannot be cancelled here."); }
                else Set(INSTALL_STAGE.PREREQUISITES, "Prepare the libraries and verify compilation before installing God.");
                RequestReadinessCompilation();
                return;
            }
            if (!Readiness.Steam)
            {
                // Admission must stay idle so the user can acquire the missing prerequisite explicitly.
                _resumeVerification = false;
                Set(INSTALL_STAGE.PREREQUISITES, "Existing God preserved. " + Readiness.GodBlockReason);
                return;
            }
            if (Readiness.Compilation == COMPILE_STATE.FAILED)
            {
                _resumeVerification = false;
                Set(INSTALL_STAGE.COMPILATION_FAILED, "Installed - compilation failed. " + Readiness.CompileDetails);
                return;
            }
            bool fresh = !Record.dispatched || Readiness.CompilationSerial > Record.compilationAtStart;
            if (string.IsNullOrEmpty(Readiness.GodBlockReason) && fresh && Readiness.Entry)
            {
                _resumeVerification = false; Record.inventoryKnown = true;
                Set(INSTALL_STAGE.READY, "God ready: verified " + Installed.Description + ". Open Game Forge God to continue.");
                return;
            }
            _resumeVerification = true;
            Set(INSTALL_STAGE.VALIDATING, "Installed - validating. " +
                (!string.IsNullOrEmpty(Readiness.GodBlockReason) ? Readiness.GodBlockReason : !fresh ? "Waiting for compilation after installation." : Readiness.EntryDetails));
            RequestReadinessCompilation(fresh && Readiness.Compilation == COMPILE_STATE.SUCCEEDED && Readiness.Entry);
        }

        private void RequestReadinessCompilation(bool alreadyReady = false)
        {
            if (alreadyReady || Record.compilationRequested || !Readiness.SupportedHost || !Readiness.SupportedUnity ||
                !Readiness.Odin || !Readiness.Quantum || !Readiness.Steam || !string.IsNullOrEmpty(Readiness.BusyReason) ||
                Readiness.Compilation == COMPILE_STATE.RUNNING || Readiness.Compilation == COMPILE_STATE.FAILED ||
                (Installed == null && Readiness.Compilation == COMPILE_STATE.SUCCEEDED)) return;
            Record.compilationRequested = true;
            if (!Persist()) return;
            try { _probe.RequestCompilation(); Record.message += " One readiness compilation requested; readiness updates when Unity finishes."; Persist(); }
            catch (Exception exception) { _resumeVerification = false; FailUnknown("Readiness compilation could not be requested: " + exception.Message); }
        }

        internal void RefreshLocal()
        {
            Readiness = _probe.Inspect(Target);
            InstalledGod current = _packages.ReadLocal();
            Installed = current;
            if (Record.stage == INSTALL_STAGE.READY && (current == null || !current.Matches(Target) ||
                !string.IsNullOrEmpty(Readiness.GodBlockReason) || !Readiness.Entry))
                Set(INSTALL_STAGE.UNKNOWN, "God readiness changed. Select Check prerequisites to verify the current state.");
        }

        /// <summary>Verifies current readiness before the explicit guarded dashboard handoff.</summary>
        internal void OpenGod()
        {
            if (!string.IsNullOrEmpty(_externalReason?.Invoke())) return;
            RefreshLocal();
            if (!CanOpen) return;
            try
            {
                Record.handoffError = _handoff.Open(Target.menuPath) ? "" : "God is installed, but Unity could not execute its menu. Use Tools > Geurts Game Forge > Game Forge God manually.";
            }
            catch (Exception exception) { Record.handoffError = "God is installed; opening its window failed: " + exception.Message; }
            Persist();
        }

        internal void Cancel()
        {
            if (_resolver?.Busy ?? false)
            {
                _resolver.Cancel(); _resolutionCancelled = true; _installAfterResolution = false; _releaseKnown = false;
                Set(INSTALL_STAGE.CANCELLED, "Release check stopped. No God installation was dispatched."); return;
            }
            if (_packages.Busy || Record.dispatched && !Record.requestCompleted)
            { Record.message = "Unity's active native request cannot be cancelled by BigBang. Select Check prerequisites after it finishes."; Persist(); return; }
            _resumeVerification = false;
            Set(INSTALL_STAGE.CANCELLED, "Undispatched verification stopped. Installed packages and imported assets were preserved.");
        }

        private void FailUnknown(string error)
        { _resumeVerification = false; Record.error = error; Record.inventoryKnown = false; Set(INSTALL_STAGE.UNKNOWN, "Outcome unknown - check required. " + error); }
        private void SetLocal(INSTALL_STAGE stage, string message) { Record.stage = stage; Record.message = message; }
        private void Set(INSTALL_STAGE stage, string message)
        { if (Record.stage == stage && Record.message == message) return; SetLocal(stage, message); Persist(); }
        private bool Persist()
        {
            try { _store.Save(Record); return true; }
            catch (Exception exception) { StorageError = "Operation state could not be saved. No further install is allowed: " + exception.Message; return false; }
        }
    }
}
