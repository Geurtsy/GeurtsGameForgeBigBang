// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Exercises the installer's explicit admission, native request and reload recovery contracts through owned fake ports.</summary>
    internal sealed class InstallationControllerTests
    {
        private FakePackages _packages;
        private FakeProbe _probe;
        private FakeStore _store;
        private FakeHandoff _handoff;
        private InstallationTarget _target;
        private InstallationController _controller;

        /// <summary>Creates isolated operation, package, prerequisite and handoff ports for each case.</summary>
        [SetUp]
        public void Setup()
        {
            _target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            _packages = new FakePackages(); _probe = new FakeProbe(); _store = new FakeStore(); _handoff = new FakeHandoff();
            _controller = Create();
        }
        /// <summary>Creates an installation controller using the selected simulated session.</summary>
        /// <param name="session">The identity of the owning Unity process session.</param>
        /// <returns>The controller bound to the fixture ports.</returns>
        private InstallationController Create(string session = "test_session") => new InstallationController(_target, _packages, _probe, _store, _handoff, session);
        /// <summary>Runs the explicit local check and supplies the observed package inventory.</summary>
        /// <param name="installed">The God package observation supplied by the test.</param>
        private void Check(InstalledGod installed = null)
        {
            _packages.Local = installed; _controller.Check();
            _packages.Complete(new PackageResult { Success = true, God = installed }); _controller.Tick();
        }
        /// <summary>Creates an installed observation matching the exact fixture God source.</summary>
        /// <returns>The compatible installed God fixture.</returns>
        private InstalledGod God() => new InstalledGod { Id = _target.packageId, Version = _target.version, Source = "Git", Repository = _target.repository, Commit = _target.commit };
        /// <summary>Completes native addition while leaving post-install compilation pending.</summary>
        private void InstallSuccess()
        {
            Check(); _controller.Install(); _packages.Local = God();
            _packages.Complete(new PackageResult { Success = true, God = _packages.Local, Description = "Native success" });
            _controller.Tick();
        }

        /// <summary>Verifies that constructing the controller starts neither package work nor compilation.</summary>
        [Test] public void OpeningPerformsNoRequests() { Assert.That(_packages.Adds + _packages.Lists + _probe.Compiles + _handoff.Opens, Is.Zero); Assert.That(_controller.CanInstall, Is.False); }
        /// <summary>Verifies that an explicit check in a new session observes its own compilation counter.</summary>
        [Test] public void NewSessionUsesItsOwnCompilationCounterAfterExplicitCheck()
        {
            _store.Saved = new OperationRecord { session = "previous", stage = INSTALL_STAGE.READY, target = _target.Freeze(),
                dispatched = true, requestCompleted = true, requestSucceeded = true, compilationAtStart = 40 };
            _probe.Value.CompilationSerial = 1; _controller = Create("new_session");
            Assert.That(_controller.CanOpen, Is.False);
            Check(God());
            Assert.That(_controller.CanOpen, Is.True); Assert.That(_packages.Adds, Is.Zero);
        }
        /// <summary>Verifies that repeated local checks share one native request.</summary>
        [Test] public void DuplicateChecksShareNativeRequest() { _controller.Check(); _controller.Check(); Assert.That(_packages.Lists, Is.EqualTo(1)); }
        /// <summary>Verifies that repeated install clicks dispatch the frozen target once.</summary>
        [Test] public void DuplicateInstallClicksDispatchOnce() { Check(); _controller.Install(); _controller.Install(); Assert.That(_packages.Adds, Is.EqualTo(1)); }
        /// <summary>Verifies that the exact target is persisted before Unity receives the add request.</summary>
        [Test] public void IntentIsSavedBeforeDispatchAndTargetIsFrozen()
        {
            Check(); _packages.OnAdd = source => { Assert.That(_store.Saved.dispatched); Assert.That(_store.Saved.target.Source, Is.EqualTo(source)); };
            _controller.Install(); _target.commit = new string('a', 40);
            Assert.That(_controller.Record.target.commit, Is.Not.EqualTo(_target.commit));
        }
        /// <summary>Verifies that a failed intent save prevents native package dispatch.</summary>
        [Test] public void FailedPersistencePreventsDispatch() { Check(); _store.FailSave = true; _controller.Install(); Assert.That(_packages.Adds, Is.Zero); Assert.That(_controller.StorageError, Does.Contain("could not be saved")); }
        /// <summary>Verifies that a failed operation-record read blocks installation.</summary>
        [Test] public void ReadFailureBlocksInstallation() { _store.FailLoad = true; _controller = Create(); Assert.That(_controller.CanInstall, Is.False); Assert.That(_controller.StorageError, Is.Not.Empty); }
        /// <summary>Verifies that successful package addition stays in validation until readiness is established.</summary>
        [Test] public void SuccessfulAddAloneDoesNotMeanReady() { InstallSuccess(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.VALIDATING)); Assert.That(_controller.CanOpen, Is.False); }
        /// <summary>Verifies that fresh successful compilation and the expected menu entry permit handoff.</summary>
        [Test] public void FreshSuccessfulCompileAndEntryAreRequired()
        { InstallSuccess(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_handoff.Opens, Is.Zero); }
        /// <summary>Verifies that missing God menu evidence leaves the operation in validation.</summary>
        [Test] public void MissingEntryRemainsValidation() { _probe.Value.Entry = false; InstallSuccess(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.VALIDATING)); }
        /// <summary>Verifies that pending local readiness requests compilation at most once.</summary>
        [Test] public void ReadinessCompilationRequestedOnlyOnce() { _probe.Value.Compilation = COMPILE_STATE.UNKNOWN; Check(); _controller.Tick(); _controller.Tick(); Assert.That(_probe.Compiles, Is.EqualTo(1)); }
        /// <summary>Verifies that failed compilation prevents readiness from reusing stale loaded assemblies.</summary>
        [Test] public void FailedCompilationBlocksStaleCapabilities()
        { InstallSuccess(); _probe.Value.Compilation = COMPILE_STATE.FAILED; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.COMPILATION_FAILED)); Assert.That(_controller.CanOpen, Is.False); }
        /// <summary>Verifies that a failed native request retains its error until an explicit check.</summary>
        [Test] public void NetworkFailureRetainsErrorUntilExplicitCheck()
        { Check(); _controller.Install(); _packages.Complete(new PackageResult { Success = false, Error = "authentication failed" }); _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.INSTALLATION_FAILED)); Assert.That(_controller.Record.error, Is.EqualTo("authentication failed")); Assert.That(_controller.CanInstall, Is.False); }
        /// <summary>Verifies that a failed installed inventory cannot permit another add request.</summary>
        [Test] public void FailedInventoryDoesNotAuthorizeRetry()
        { _controller.Check(); _packages.Complete(new PackageResult { Success = false, Error = "UPM busy" }); _controller.Tick(); Assert.That(_controller.CanInstall, Is.False); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); }
        /// <summary>Verifies that an uncertain dispatch outcome requires local inspection before retry.</summary>
        [Test] public void UnknownDispatchRequiresInspectionBeforeRetry()
        { Check(); _packages.ThrowOnAdd = true; _controller.Install(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); Assert.That(_controller.CanInstall, Is.False); _packages.ThrowOnAdd = false; Check(); Assert.That(_controller.CanInstall); }
        /// <summary>Verifies that native success without a registered God remains an unknown outcome.</summary>
        [Test] public void NativeSuccessWithoutRegisteredPackageRemainsUnknown()
        { Check(); _controller.Install(); _packages.Complete(new PackageResult { Success = true }); _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); Assert.That(_controller.CanInstall, Is.False); }
        /// <summary>Verifies that a compatible existing God is reused without sending an add request.</summary>
        [Test] public void CompatibleExistingGodIsReused() { Check(God()); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_packages.Adds, Is.Zero); }
        /// <summary>Verifies that an existing God outside the selected version or source remains preserved.</summary>
        /// <param name="field">The installed package identity or source field to vary.</param>
        /// <param name="value">The supplied version text or fixture value to parse or vary.</param>
        [TestCase("Version", "9.0.0")]
        [TestCase("Version", "0.1.0")]
        [TestCase("Source", "Local")]
        [TestCase("Source", "Embedded")]
        [TestCase("Repository", "https://github.com/other/god.git")]
        [TestCase("Commit", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        public void DifferentInstallationIsPreserved(string field, string value)
        { var god = God(); typeof(InstalledGod).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(god, value); Check(god); _controller.Install(); Assert.That(_packages.Adds, Is.Zero); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.EXISTING_UNSUPPORTED)); }
        /// <summary>Verifies that an installed package found during final admission prevents dispatch.</summary>
        [Test] public void InstalledPackageAppearingBeforeDispatchIsPreserved() { Check(); _packages.Local = God(); _controller.Install(); Assert.That(_packages.Adds, Is.Zero); }
        /// <summary>Verifies that a prerequisite lost after review blocks the install request at final admission.</summary>
        /// <param name="condition">The prerequisite made unavailable for this admission case.</param>
        [TestCase("host")][TestCase("unity")][TestCase("odin")][TestCase("quantum")][TestCase("compatibility")][TestCase("busy")][TestCase("compile")]
        public void PrerequisiteLossImmediatelyBeforeDispatchBlocksMutation(string condition)
        {
            Check();
            switch (condition)
            {
                case "host": _probe.Value.SupportedHost = false; break;
                case "unity": _probe.Value.SupportedUnity = false; break;
                case "compatibility": _probe.Value.Compatibility = false; break;
                case "odin": _probe.Value.Odin = false; break;
                case "quantum": _probe.Value.Quantum = false; break;
                case "busy": _probe.Value.BusyReason = "Importing"; break;
                case "compile": _probe.Value.Compilation = COMPILE_STATE.UNKNOWN; break;
            }
            _controller.Install(); Assert.That(_packages.Adds, Is.Zero);
        }
        /// <summary>Verifies that a reload with an active install record does not repeat its native request.</summary>
        [Test] public void ReloadNeverDuplicatesAdd() { Check(); _controller.Install(); _packages = new FakePackages(); _controller = Create(); _controller.Tick(); Assert.That(_packages.Adds + _packages.Lists + _probe.Compiles, Is.Zero); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); }
        /// <summary>Verifies that a same-session reload can resume observed-success verification.</summary>
        [Test] public void SameSessionReloadResumesObservedSuccess() { InstallSuccess(); _packages = new FakePackages { Local = God() }; _controller = Create(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_packages.Adds, Is.Zero); }
        /// <summary>Verifies that a new Editor session requires an explicit local check before resuming.</summary>
        [Test] public void NewSessionRequiresExplicitCheck() { InstallSuccess(); _probe.Value.CompilationSerial++; _packages = new FakePackages { Local = God() }; _controller = Create("new_session"); _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); Assert.That(_packages.Adds + _packages.Lists, Is.Zero); }
        /// <summary>Verifies that cancellation leaves already-dispatched Unity work active.</summary>
        [Test] public void CancellationDoesNotClaimNativeCancellation() { Check(); _controller.Install(); _controller.Cancel(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.INSTALLING)); Assert.That(_controller.Record.message, Does.Contain("cannot be cancelled")); }
        /// <summary>Verifies that readiness can finish and be retained without a window.</summary>
        [Test] public void ClosingAWindowDoesNotLoseControllerOutcome() { InstallSuccess(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_store.Saved.stage, Is.EqualTo(INSTALL_STAGE.READY)); }
        /// <summary>Verifies that stopping post-install verification preserves the installed package.</summary>
        [Test] public void VerificationCanStopWithoutRemovingGod() { InstallSuccess(); _controller.Cancel(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.CANCELLED)); Assert.That(_packages.Local, Is.Not.Null); }
        /// <summary>Verifies that a handoff failure does not invalidate an already verified installation.</summary>
        [Test] public void HandoffFailureIsSeparateFromInstallationSuccess() { Check(God()); _handoff.Success = false; _controller.OpenGod(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_controller.Record.handoffError, Is.Not.Empty); }
        /// <summary>Verifies that the handoff rechecks the currently registered God package.</summary>
        [Test] public void HandoffRechecksCurrentGod() { Check(God()); _packages.Local = null; _controller.OpenGod(); Assert.That(_handoff.Opens, Is.Zero); }
        /// <summary>Verifies that the handoff rechecks compilation and rejects a fresh failure.</summary>
        [Test] public void HandoffRechecksCompilationEvidence() { Check(God()); _probe.Value.Compilation = COMPILE_STATE.FAILED; _controller.OpenGod(); Assert.That(_handoff.Opens, Is.Zero); }
        /// <summary>Verifies that an unsupported frozen repository is rejected during recovery.</summary>
        [Test] public void UnsupportedFrozenDefinitionBlocksRecovery() { Check(); _controller.Install(); _store.Saved.target.repository = "https://example.invalid/god.git"; _packages = new FakePackages(); _controller = Create(); Assert.That(_controller.CanInstall, Is.False); }
        /// <summary>Verifies that missing licensed libraries prevent a readiness compilation request.</summary>
        [Test] public void ReadinessChecksDoNotRequestCompilationWithoutLibraries() { _probe.Value.Odin = false; _probe.Value.Compilation = COMPILE_STATE.UNKNOWN; Check(); Assert.That(_probe.Compiles, Is.Zero); }
        /// <summary>Verifies that an already verified compatible God needs no new compilation.</summary>
        [Test] public void ExistingCompiledGodDoesNotRequestCompilation() { Check(God()); Assert.That(_probe.Compiles, Is.Zero); }
        /// <summary>Verifies that a busy host prevents the native inventory request.</summary>
        [Test] public void BusyCheckDoesNotSubmitUPM() { _probe.Value.BusyReason = "Build in progress"; _controller.Check(); Assert.That(_packages.Lists, Is.Zero); }

        /// <summary>Captures install and inventory requests and controls the observed package outcome.</summary>
        internal sealed class FakePackages : IPackageAdapter
        {
            internal int Adds, Lists; internal bool ThrowOnAdd; internal Action<string> OnAdd; internal InstalledGod Local;
            private PackageResult _result;
            public bool Busy { get; private set; }
            /// <summary>Records and holds an active fixture inventory request.</summary>
            public void List() { Lists++; Busy = true; }
            /// <summary>Records the selected add source and can simulate an uncertain native dispatch.</summary>
            /// <param name="source">The exact package source used by the request or fixture.</param>
            public void Add(string source) { Adds++; OnAdd?.Invoke(source); if (ThrowOnAdd) throw new IOException("lost request"); Busy = true; }
            /// <summary>Queues the terminal result that the controller may consume on its next tick.</summary>
            /// <param name="result">The terminal package result supplied by the fixture.</param>
            internal void Complete(PackageResult result) { _result = result; }
            /// <summary>Releases the active request when the fixture has supplied a terminal result.</summary>
            /// <param name="result">Receives the completed package result, or null while pending.</param>
            /// <returns>True when the queued fixture result was consumed.</returns>
            public bool Poll(out PackageResult result) { result = _result; if (result == null) return false; _result = null; Busy = false; return true; }
            /// <summary>Returns the fixture's current registered God observation.</summary>
            /// <returns>The configured local package or null when absent.</returns>
            public InstalledGod ReadLocal() => Local;
        }
        /// <summary>Supplies mutable prerequisite evidence and counts how it was requested.</summary>
        internal sealed class FakeProbe : IReadinessProbe
        {
            internal int Compiles, Inspects;
            internal Readiness Value = new Readiness { SupportedHost = true, SupportedUnity = true, Compatibility = true, Odin = true, Quantum = true, Steam = true, Entry = true, Compilation = COMPILE_STATE.SUCCEEDED, CompilationSerial = 7, OdinDetails = "Odin missing", QuantumDetails = "Quantum missing", SteamDetails = "Steam missing", CompileDetails = "Compilation unknown", EntryDetails = "Entry unavailable" };
            /// <summary>Returns the current authored readiness evidence and records the observation.</summary>
            /// <param name="target">The exact God source and compatibility profile to inspect.</param>
            /// <returns>The fixture's current readiness state.</returns>
            public Readiness Inspect(InstallationTarget target) { Inspects++; return Value; }
            /// <summary>Counts a requested readiness compilation without invoking Unity compilation.</summary>
            public void RequestCompilation() { Compiles++; }
        }
        /// <summary>Stores independent copies of the operation record and can simulate denied reads or writes.</summary>
        internal sealed class FakeStore : IOperationStore
        {
            internal OperationRecord Saved; internal bool FailSave, FailLoad;
            /// <summary>Returns an independent copy of the retained operation or simulates a read failure.</summary>
            /// <returns>The retained fixture operation, or null when absent.</returns>
            public OperationRecord Load() { if (FailLoad) throw new IOException("denied"); return Saved == null ? null : JsonUtility.FromJson<OperationRecord>(JsonUtility.ToJson(Saved)); }
            /// <summary>Stores an independent copy of the operation or simulates a denied save.</summary>
            /// <param name="record">The installer or removal state maintained by the owning controller.</param>
            public void Save(OperationRecord record) { if (FailSave) throw new IOException("denied"); Saved = JsonUtility.FromJson<OperationRecord>(JsonUtility.ToJson(record)); }
        }
        /// <summary>Records handoff attempts and returns the fixture's menu outcome.</summary>
        internal sealed class FakeHandoff : IGodHandoff
        { internal int Opens; internal bool Success = true;
            /// <summary>Records the requested handoff without opening a native Editor window.</summary>
            /// <param name="menuPath">The supported Editor menu path for the verified owner.</param>
            /// <returns>The configured fixture handoff result.</returns>
            public bool Open(string menuPath) { Opens++; return Success; } }
    }
}
