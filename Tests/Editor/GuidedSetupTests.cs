// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Focused regressions for approval, duplicate dispatch, reload, cancellation and preservation boundaries.</summary>
    internal sealed class GuidedSetupTests
    {
        private SetupHost _host;
        private GuidedSetupController _controller;
        private GuidedSetupRecord _saved;

        /// <summary>Creates a deterministic owner boundary without invoking network, native packages or licensed APIs.</summary>
        [SetUp]
        public void Prepare()
        {
            _host = new SetupHost(); _controller = Create(null, "session_one");
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            _controller.Review(new GuidedSetupPlan { god = target, documentation = true, scenes = true, additions = new[] { "reviewed_dependency@1.0.0" } });
        }

        /// <summary>Restores through actual serialized state rather than sharing an in-memory plan.</summary>
        private GuidedSetupController Create(GuidedSetupRecord record, string session) => new GuidedSetupController(record, _host,
            value => _saved = JsonUtility.FromJson<GuidedSetupRecord>(JsonUtility.ToJson(value)), session);

        /// <summary>Exercises the full approved path with separate native, compilation, content and scene evidence.</summary>
        [Test]
        public void ReviewedFreshSetupFinishesEveryOwnerStageWithoutDuplicateDispatch()
        {
            _controller.Tick(); Assert.That(_host.Dispatches, Is.Zero);
            _controller.Approve(); _controller.Approve(); _controller.Tick(); _controller.Tick();
            Assert.That(_saved.dispatched, Is.True); Assert.That(_host.Dispatches, Is.EqualTo(1));
            _host.CompletePackages(); _controller.Tick(); _controller.Tick(); _controller.Tick();
            Assert.That(_host.Dispatches, Is.EqualTo(2));
            _host.CompletePackages(); _controller.Tick(); _controller.Tick();
            Assert.That(_host.ContentCalls, Is.EqualTo(1)); Assert.That(_host.SceneCalls, Is.Zero);
            _host.ContentBusy = false; _host.Foundation = true; _controller.Tick();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.COMPLETE));
            Assert.That(_host.SceneCalls, Is.EqualTo(1)); Assert.That(_controller.Record.completedStages, Is.EqualTo(5));
            Assert.That(_host.CompilationRequests, Is.Zero);
        }

        /// <summary>Shows missing licensed imports remain a user-choice pause instead of a package retry loop.</summary>
        [Test]
        public void MissingLibrariesWaitUntilRealReadinessChanges()
        {
            _controller.Record.plan.additions = Array.Empty<string>(); _host.Readiness.Odin = false;
            _controller.Approve(); _controller.Tick(); _controller.Tick(); _controller.Tick();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.WAITING)); Assert.That(_host.Dispatches, Is.Zero);
            _host.Readiness.Odin = true; _controller.Tick(); _controller.Tick(); Assert.That(_host.Dispatches, Is.EqualTo(1));
        }

        /// <summary>Requires new-launch reconciliation and never repeats an unknown native request.</summary>
        [Test]
        public void ReloadAndRestartRetainExactPlanWithoutRedispatch()
        {
            _controller.Approve(); _controller.Tick();
            _host.NativeBusy = false;
            _controller = Create(_saved, "session_one"); _controller.Tick();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.INTERRUPTED)); Assert.That(_host.Dispatches, Is.EqualTo(1));
            _controller.Resume(); _controller.Tick();
            Assert.That(_controller.Record.stage, Is.EqualTo(GUIDED_SETUP_STAGE.LIBRARIES));
            _controller.Tick(); Assert.That(_host.CompilationRequests, Is.EqualTo(1));
            _host.Readiness.CompilationSerial++;
            _controller = Create(_saved, "session_two"); _controller.Tick();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.INTERRUPTED)); Assert.That(_host.Dispatches, Is.EqualTo(1));
            _controller.Resume(); _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(GUIDED_SETUP_STAGE.GOD));
        }

        /// <summary>Keeps a terminal native result from reusing compilation observed before the package change.</summary>
        [Test]
        public void NativePreparationRequiresFreshCompilationAcrossStageTransition()
        {
            _controller.Approve(); _controller.Tick(); _host.PackageFinished = true;
            _controller.Tick(); _controller.Tick();
            Assert.That(_controller.Record.stage, Is.EqualTo(GUIDED_SETUP_STAGE.LIBRARIES));
            Assert.That(_host.Dispatches, Is.EqualTo(1)); Assert.That(_host.CompilationRequests, Is.EqualTo(1));
            _controller = Create(_saved, "session_one"); _host.Readiness.CompilationSerial++;
            _controller.Tick(); Assert.That(_controller.Record.stage, Is.EqualTo(GUIDED_SETUP_STAGE.GOD));
        }

        /// <summary>Stops future effects but persists a dispatched request's real terminal outcome.</summary>
        [Test]
        public void StopDoesNotClaimNativeCancellationOrStartLaterStages()
        {
            _controller.Approve(); _controller.Tick(); _controller.Stop();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.RUNNING));
            _host.CompletePackages(); _controller.Tick(); _controller.Tick();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.STOPPED));
            Assert.That(_saved.nativeSucceeded, Is.True); Assert.That(_host.Dispatches, Is.EqualTo(1)); Assert.That(_host.ContentCalls, Is.Zero);
        }

        /// <summary>Retains cancelled and unknown documentation outcomes without silent reacquisition.</summary>
        [Test]
        public void ContentCancellationAndInterruptedResultNeedExplicitAction()
        {
            ReadyForContent(); _host.AcceptContent = false; _controller.Tick(); _controller.Tick();
            Assert.That(_host.ContentCalls, Is.EqualTo(1)); Assert.That(_host.SceneCalls, Is.Zero);
            _controller.Resume(); _host.AcceptContent = true; _controller.Tick();
            _controller = Create(_saved, "session_one"); _host.ContentBusy = false; _controller.Tick(); _controller.Resume();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.FAILED)); Assert.That(_host.ContentCalls, Is.EqualTo(2));
        }

        /// <summary>Preserves existing-game architecture when optional scene/content actions were not selected.</summary>
        [Test]
        public void ExistingGameAdoptionDoesNotAcquireContentOrMutateScenes()
        {
            _controller.Record.plan.existingGame = true; _controller.Record.plan.godAlreadyInstalled = true;
            _controller.Record.plan.documentation = _controller.Record.plan.scenes = false; _controller.Record.plan.additions = Array.Empty<string>();
            _controller.Approve(); for (int index = 0; index < 7; index++) _controller.Tick();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.COMPLETE));
            Assert.That(_host.Dispatches + _host.ContentCalls + _host.SceneCalls, Is.Zero);
        }

        /// <summary>Rejects stale approval and persistence failure before any native dispatch.</summary>
        [Test]
        public void ChangedInputsAndFailedStateWritesBlockMutation()
        {
            _host.Drift = "Packages changed"; _controller.Approve(); Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.FAILED));
            _host.Drift = null; Prepare(); _controller.Approve();
            var failing = new GuidedSetupController(_saved, _host, value => throw new IOException("locked state"), "session_one");
            Assert.Throws<IOException>(() => failing.Tick()); Assert.That(_host.Dispatches, Is.Zero);
        }

        /// <summary>Keeps failed compilation and missing foundation from becoming scene setup success.</summary>
        [Test]
        public void FailedCompilerAndFoundationStopLaterMutations()
        {
            _controller.Record.plan.additions = Array.Empty<string>(); _host.Readiness.Compilation = COMPILE_STATE.FAILED;
            _controller.Approve(); _controller.Tick(); _controller.Tick(); Assert.That(_host.Dispatches, Is.Zero);
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.FAILED));
            Prepare(); ReadyForContent(); _controller.Tick(); _host.ContentBusy = false; _host.ContentFailed = true; _controller.Tick();
            Assert.That(_host.SceneCalls, Is.Zero); Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.FAILED));
        }

        /// <summary>Waits for the actual scene task and retains its result when future steps are stopped.</summary>
        [Test]
        public void PendingSceneTaskIsNeverDispatchedTwiceAndStopWaitsForItsOutcome()
        {
            ReadyForContent(); _controller.Tick(); _host.ContentBusy = false; _host.Foundation = true; _host.SceneBusy = true;
            _controller.Tick(); _controller.Tick(); Assert.That(_host.SceneCalls, Is.EqualTo(1));
            Assert.That(_saved.sceneStarted, Is.True); _controller.Stop();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.RUNNING));
            _host.SceneBusy = false; _controller.Tick();
            Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.STOPPED));
            Assert.That(_saved.sceneStarted, Is.False); Assert.That(_host.SceneCalls, Is.EqualTo(1));
        }

        /// <summary>Revalidates current compilation after a new launch before offering content confirmation.</summary>
        [Test]
        public void RestartBeforeContentRequiresCurrentSessionReadiness()
        {
            ReadyForContent(); _controller = Create(_saved, "session_two");
            _host.Readiness.Compilation = COMPILE_STATE.UNKNOWN; _controller.Resume(); _controller.Tick();
            Assert.That(_host.ContentCalls, Is.Zero); Assert.That(_host.CompilationRequests, Is.EqualTo(1));
            _host.Readiness.Compilation = COMPILE_STATE.SUCCEEDED; _controller.Tick();
            Assert.That(_host.ContentCalls, Is.EqualTo(1));
        }

        /// <summary>Allows a failed local reconciliation to be replaced only by a fresh explicitly approved review.</summary>
        [Test]
        public void UnknownPackageOutcomeCannotRedispatchWithoutFreshApproval()
        {
            _controller.Approve(); _controller.Tick(); _host.NativeBusy = false;
            _controller = Create(_saved, "session_two"); _host.Verification = "Reviewed package is absent";
            Assert.Throws<InvalidOperationException>(() => _controller.Review(_controller.Record.plan));
            _controller.Resume(); Assert.That(_controller.Record.state, Is.EqualTo(GUIDED_SETUP_STATE.FAILED));
            _host.Verification = null; _controller.Review(_controller.Record.plan); _controller.Tick();
            Assert.That(_controller.Record.approved, Is.False); Assert.That(_host.Dispatches, Is.EqualTo(1));
        }

        /// <summary>Advances an already installed, verified package to the separate content action.</summary>
        private void ReadyForContent()
        {
            _controller.Record.plan.additions = Array.Empty<string>(); _controller.Record.plan.godAlreadyInstalled = true;
            _controller.Approve(); _controller.Tick(); _controller.Tick(); _controller.Tick();
        }

        /// <summary>Controlled boundary used only to exercise orchestration; it is not native compatibility evidence.</summary>
        private sealed class SetupHost : IGuidedSetupHost
        {
            internal int Dispatches, ContentCalls, SceneCalls, CompilationRequests;
            internal bool Foundation, Bootstrap, AcceptContent = true, PackageFinished;
            internal string Drift, Verification;
            internal readonly Readiness Readiness = new Readiness { SupportedHost = true, SupportedUnity = true, Odin = true, Quantum = true, Steam = true, Entry = true, Compilation = COMPILE_STATE.SUCCEEDED, CompilationSerial = 1 };
            public string BusyReason => null;
            public bool NativeBusy { get; set; }
            public bool ContentBusy { get; set; }
            public bool SceneBusy { get; set; }
            public bool ContentFailed { get; set; }
            public string ContentMessage => "Controlled owner result";
            /// <summary>Returns the explicitly controlled current compilation/API evidence.</summary>
            public Readiness Inspect(InstallationTarget target) => Readiness;
            /// <summary>Returns controlled approval drift.</summary>
            public string ValidatePlan(GuidedSetupPlan plan, bool scenes) => Drift;
            /// <summary>Supplies matching native readback for orchestration-only tests.</summary>
            public string VerifyPackages(GuidedSetupPlan plan, bool god) => Verification;
            /// <summary>Records no physical files in this controlled boundary.</summary>
            public void CapturePackageFingerprint(GuidedSetupPlan plan) { }
            /// <summary>Counts actual controller dispatches.</summary>
            public void BeginPackages(GuidedSetupPlan plan, string[] additions) { Dispatches++; NativeBusy = true; }
            /// <summary>Returns a result only after explicit simulated native completion.</summary>
            public bool PollPackages(out GuidedNativeResult result)
            { result = PackageFinished ? new GuidedNativeResult { success = true, detail = "Observed success" } : null; if (PackageFinished) { NativeBusy = false; PackageFinished = false; } return result != null; }
            /// <summary>Advances successful compilation after the fake native request.</summary>
            internal void CompletePackages() { PackageFinished = true; Readiness.CompilationSerial++; }
            /// <summary>Has no native reload lock.</summary>
            public void ReleasePackages() { }
            /// <summary>Has no independent native preview; real preview cancellation is separately validated.</summary>
            public void CancelUndispatchedPackages() { }
            /// <summary>Counts readiness compilation requests.</summary>
            public void RequestCompilation() => CompilationRequests++;
            /// <summary>Returns independent local foundation evidence.</summary>
            public bool FoundationReady(out string reason) { reason = "Foundation state"; return Foundation; }
            /// <summary>Models the owner's immediate confirmation result.</summary>
            public bool BeginDocumentation() { ContentCalls++; ContentBusy = AcceptContent; return AcceptContent; }
            /// <summary>Returns actual fake scene completion independently of directories.</summary>
            public bool BootstrapReady(out string reason) { reason = "Bootstrap state"; return Bootstrap; }
            /// <summary>Counts owner mutations only after the controller's guards.</summary>
            public void SetupBootstrap() { SceneCalls++; Bootstrap = true; }
            /// <summary>Reports completion independently from the bootstrap readiness observation.</summary>
            public bool PollBootstrap() => !SceneBusy;
        }
    }
}
