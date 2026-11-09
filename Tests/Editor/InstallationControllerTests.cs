// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    internal sealed class InstallationControllerTests
    {
        private FakePackages _packages;
        private FakeProbe _probe;
        private FakeStore _store;
        private FakeHandoff _handoff;
        private InstallationTarget _target;
        private InstallationController _controller;

        [SetUp]
        public void Setup()
        {
            _target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            _packages = new FakePackages(); _probe = new FakeProbe(); _store = new FakeStore(); _handoff = new FakeHandoff();
            _controller = Create();
        }
        private InstallationController Create(string session = "test_session") => new InstallationController(_target, _packages, _probe, _store, _handoff, session);
        private void Check(InstalledGod installed = null)
        {
            _packages.Local = installed; _controller.Check();
            _packages.Complete(new PackageResult { Success = true, God = installed }); _controller.Tick();
        }
        private InstalledGod God() => new InstalledGod { Id = _target.packageId, Version = _target.version, Source = "Git", Repository = _target.repository, Commit = _target.commit };
        private void InstallSuccess()
        {
            Check(); _controller.Install(); _packages.Local = God();
            _packages.Complete(new PackageResult { Success = true, God = _packages.Local, Description = "Native success" });
            _controller.Tick();
        }

        [Test] public void OpeningPerformsNoRequests() { Assert.That(_packages.Adds + _packages.Lists + _probe.Compiles + _handoff.Opens, Is.Zero); Assert.That(_controller.CanInstall, Is.False); }
        [Test] public void NewSessionUsesItsOwnCompilationCounterAfterExplicitCheck()
        {
            _store.Saved = new OperationRecord { session = "previous", stage = INSTALL_STAGE.READY, target = _target.Freeze(),
                dispatched = true, requestCompleted = true, requestSucceeded = true, compilationAtStart = 40 };
            _probe.Value.CompilationSerial = 1; _controller = Create("new_session");
            Assert.That(_controller.CanOpen, Is.False);
            Check(God());
            Assert.That(_controller.CanOpen, Is.True); Assert.That(_packages.Adds, Is.Zero);
        }
        [Test] public void DuplicateChecksShareNativeRequest() { _controller.Check(); _controller.Check(); Assert.That(_packages.Lists, Is.EqualTo(1)); }
        [Test] public void DuplicateInstallClicksDispatchOnce() { Check(); _controller.Install(); _controller.Install(); Assert.That(_packages.Adds, Is.EqualTo(1)); }
        [Test] public void IntentIsSavedBeforeDispatchAndTargetIsFrozen()
        {
            Check(); _packages.OnAdd = source => { Assert.That(_store.Saved.dispatched); Assert.That(_store.Saved.target.Source, Is.EqualTo(source)); };
            _controller.Install(); _target.commit = new string('a', 40);
            Assert.That(_controller.Record.target.commit, Is.Not.EqualTo(_target.commit));
        }
        [Test] public void FailedPersistencePreventsDispatch() { Check(); _store.FailSave = true; _controller.Install(); Assert.That(_packages.Adds, Is.Zero); Assert.That(_controller.StorageError, Does.Contain("could not be saved")); }
        [Test] public void ReadFailureBlocksInstallation() { _store.FailLoad = true; _controller = Create(); Assert.That(_controller.CanInstall, Is.False); Assert.That(_controller.StorageError, Is.Not.Empty); }
        [Test] public void SuccessfulAddAloneDoesNotMeanReady() { InstallSuccess(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.VALIDATING)); Assert.That(_controller.CanOpen, Is.False); }
        [Test] public void FreshSuccessfulCompileAndEntryAreRequired()
        { InstallSuccess(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_handoff.Opens, Is.Zero); }
        [Test] public void MissingEntryRemainsValidation() { _probe.Value.Entry = false; InstallSuccess(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.VALIDATING)); }
        [Test] public void ReadinessCompilationRequestedOnlyOnce() { _probe.Value.Compilation = COMPILE_STATE.UNKNOWN; Check(); _controller.Tick(); _controller.Tick(); Assert.That(_probe.Compiles, Is.EqualTo(1)); }
        [Test] public void FailedCompilationBlocksStaleCapabilities()
        { InstallSuccess(); _probe.Value.Compilation = COMPILE_STATE.FAILED; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.COMPILATION_FAILED)); Assert.That(_controller.CanOpen, Is.False); }
        [Test] public void NetworkFailureRetainsErrorUntilExplicitCheck()
        { Check(); _controller.Install(); _packages.Complete(new PackageResult { Success = false, Error = "authentication failed" }); _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.INSTALLATION_FAILED)); Assert.That(_controller.Record.error, Is.EqualTo("authentication failed")); Assert.That(_controller.CanInstall, Is.False); }
        [Test] public void FailedInventoryDoesNotAuthorizeRetry()
        { _controller.Check(); _packages.Complete(new PackageResult { Success = false, Error = "UPM busy" }); _controller.Tick(); Assert.That(_controller.CanInstall, Is.False); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); }
        [Test] public void UnknownDispatchRequiresInspectionBeforeRetry()
        { Check(); _packages.ThrowOnAdd = true; _controller.Install(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); Assert.That(_controller.CanInstall, Is.False); _packages.ThrowOnAdd = false; Check(); Assert.That(_controller.CanInstall); }
        [Test] public void NativeSuccessWithoutRegisteredPackageRemainsUnknown()
        { Check(); _controller.Install(); _packages.Complete(new PackageResult { Success = true }); _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); Assert.That(_controller.CanInstall, Is.False); }
        [Test] public void CompatibleExistingGodIsReused() { Check(God()); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_packages.Adds, Is.Zero); }
        [TestCase("Version", "9.0.0")]
        [TestCase("Version", "0.1.0")]
        [TestCase("Source", "Local")]
        [TestCase("Source", "Embedded")]
        [TestCase("Repository", "https://github.com/other/god.git")]
        [TestCase("Commit", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        public void DifferentInstallationIsPreserved(string field, string value)
        { var god = God(); typeof(InstalledGod).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(god, value); Check(god); _controller.Install(); Assert.That(_packages.Adds, Is.Zero); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.EXISTING_UNSUPPORTED)); }
        [Test] public void InstalledPackageAppearingBeforeDispatchIsPreserved() { Check(); _packages.Local = God(); _controller.Install(); Assert.That(_packages.Adds, Is.Zero); }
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
        [Test] public void ReloadNeverDuplicatesAdd() { Check(); _controller.Install(); _packages = new FakePackages(); _controller = Create(); _controller.Tick(); Assert.That(_packages.Adds + _packages.Lists + _probe.Compiles, Is.Zero); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); }
        [Test] public void SameSessionReloadResumesObservedSuccess() { InstallSuccess(); _packages = new FakePackages { Local = God() }; _controller = Create(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_packages.Adds, Is.Zero); }
        [Test] public void NewSessionRequiresExplicitCheck() { InstallSuccess(); _probe.Value.CompilationSerial++; _packages = new FakePackages { Local = God() }; _controller = Create("new_session"); _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); Assert.That(_packages.Adds + _packages.Lists, Is.Zero); }
        [Test] public void CancellationDoesNotClaimNativeCancellation() { Check(); _controller.Install(); _controller.Cancel(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.INSTALLING)); Assert.That(_controller.Record.message, Does.Contain("cannot be cancelled")); }
        [Test] public void ClosingAWindowDoesNotLoseControllerOutcome() { InstallSuccess(); _probe.Value.CompilationSerial++; _controller.Tick(); Assert.That(_store.Saved.stage, Is.EqualTo(INSTALL_STAGE.READY)); }
        [Test] public void VerificationCanStopWithoutRemovingGod() { InstallSuccess(); _controller.Cancel(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.CANCELLED)); Assert.That(_packages.Local, Is.Not.Null); }
        [Test] public void HandoffFailureIsSeparateFromInstallationSuccess() { Check(God()); _handoff.Success = false; _controller.OpenGod(); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.READY)); Assert.That(_controller.Record.handoffError, Is.Not.Empty); }
        [Test] public void HandoffRechecksCurrentGod() { Check(God()); _packages.Local = null; _controller.OpenGod(); Assert.That(_handoff.Opens, Is.Zero); }
        [Test] public void HandoffRechecksCompilationEvidence() { Check(God()); _probe.Value.Compilation = COMPILE_STATE.FAILED; _controller.OpenGod(); Assert.That(_handoff.Opens, Is.Zero); }
        [Test] public void UnsupportedFrozenDefinitionBlocksRecovery() { Check(); _controller.Install(); _store.Saved.target.repository = "https://example.invalid/god.git"; _packages = new FakePackages(); _controller = Create(); Assert.That(_controller.CanInstall, Is.False); }
        [Test] public void ReadinessChecksDoNotRequestCompilationWithoutLibraries() { _probe.Value.Odin = false; _probe.Value.Compilation = COMPILE_STATE.UNKNOWN; Check(); Assert.That(_probe.Compiles, Is.Zero); }
        [Test] public void ExistingCompiledGodDoesNotRequestCompilation() { Check(God()); Assert.That(_probe.Compiles, Is.Zero); }
        [Test] public void BusyCheckDoesNotSubmitUPM() { _probe.Value.BusyReason = "Build in progress"; _controller.Check(); Assert.That(_packages.Lists, Is.Zero); }

        internal sealed class FakePackages : IPackageAdapter
        {
            internal int Adds, Lists; internal bool ThrowOnAdd; internal Action<string> OnAdd; internal InstalledGod Local;
            private PackageResult _result;
            public bool Busy { get; private set; }
            public void List() { Lists++; Busy = true; }
            public void Add(string source) { Adds++; OnAdd?.Invoke(source); if (ThrowOnAdd) throw new IOException("lost request"); Busy = true; }
            internal void Complete(PackageResult result) { _result = result; }
            public bool Poll(out PackageResult result) { result = _result; if (result == null) return false; _result = null; Busy = false; return true; }
            public InstalledGod ReadLocal() => Local;
        }
        internal sealed class FakeProbe : IReadinessProbe
        {
            internal int Compiles, Inspects;
            internal Readiness Value = new Readiness { SupportedHost = true, SupportedUnity = true, Compatibility = true, Odin = true, Quantum = true, Steam = true, Entry = true, Compilation = COMPILE_STATE.SUCCEEDED, CompilationSerial = 7, OdinDetails = "Odin missing", QuantumDetails = "Quantum missing", SteamDetails = "Steam missing", CompileDetails = "Compilation unknown", EntryDetails = "Entry unavailable" };
            public Readiness Inspect(InstallationTarget target) { Inspects++; return Value; }
            public void RequestCompilation() { Compiles++; }
        }
        internal sealed class FakeStore : IOperationStore
        {
            internal OperationRecord Saved; internal bool FailSave, FailLoad;
            public OperationRecord Load() { if (FailLoad) throw new IOException("denied"); return Saved == null ? null : JsonUtility.FromJson<OperationRecord>(JsonUtility.ToJson(Saved)); }
            public void Save(OperationRecord record) { if (FailSave) throw new IOException("denied"); Saved = JsonUtility.FromJson<OperationRecord>(JsonUtility.ToJson(record)); }
        }
        internal sealed class FakeHandoff : IGodHandoff
        { internal int Opens; internal bool Success = true; public bool Open(string menuPath) { Opens++; return Success; } }
    }
}
