// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    internal sealed class ReleaseResolutionTests
    {
        private InstallationTarget _profile;
        private InstallationControllerTests.FakePackages _packages;
        private InstallationControllerTests.FakeProbe _probe;
        private InstallationControllerTests.FakeStore _store;
        private FakeResolver _resolver;
        private InstallationController _controller;
        [SetUp] public void Setup()
        {
            _profile = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            _packages = new InstallationControllerTests.FakePackages(); _probe = new InstallationControllerTests.FakeProbe();
            _store = new InstallationControllerTests.FakeStore(); _resolver = new FakeResolver();
            _controller = Create();
        }
        private InstallationController Create(IOperationStore store = null) => new InstallationController(_profile, _packages, _probe, store ?? _store,
            new InstallationControllerTests.FakeHandoff(), "test_session", _resolver);
        private InstallationTarget Release(string version = "0.45.0")
        { var target = _profile.Freeze(); target.version = version; target.commit = new string('a', 40); return target; }
        private void Checked()
        {
            _controller.GetLatestSource(); _resolver.Complete(new ReleaseResult { Target = _profile.Freeze() }); _controller.Tick();
            _packages.Complete(new PackageResult { Success = true }); _controller.Tick();
        }
        [Test] public void OpeningDoesNotResolveOrAuthorizeBundledTarget()
        { Assert.That(_resolver.Starts, Is.Zero); Assert.That(_controller.SelectedRelease, Is.Null); Assert.That(_controller.CanInstall, Is.False); }
        [Test] public void LocalPrerequisitesDoNotStartGitResolution()
        {
            _controller.Check(); _packages.Complete(new PackageResult { Success = true }); _controller.Tick();
            Assert.That(_resolver.Starts, Is.Zero); Assert.That(_packages.Lists, Is.EqualTo(1));
            Assert.That(_controller.Readiness.Compilation, Is.EqualTo(COMPILE_STATE.SUCCEEDED));
            Assert.That(_controller.CanInstall, Is.False);
            Assert.That(_controller.InstallReason, Does.Contain("Get Latest Git Source"));
        }
        [Test] public void LatestSourceResolvesBeforeInventoryAndCoalescesClicks()
        {
            _controller.GetLatestSource(); _controller.GetLatestSource(); Assert.That(_resolver.Starts, Is.EqualTo(1)); Assert.That(_packages.Lists, Is.Zero);
            _resolver.Complete(new ReleaseResult { Target = Release() }); _controller.Tick();
            Assert.That(_packages.Lists, Is.EqualTo(1)); Assert.That(_controller.SelectedRelease.version, Is.EqualTo("0.45.0"));
        }
        [Test] public void FailedCheckCannotFallBackToBundledOrPreviouslyResolvedTarget()
        {
            Checked(); _controller.GetLatestSource(); _resolver.Complete(new ReleaseResult { Error = "Authentication unavailable" }); _controller.Tick();
            _controller.Install(); Assert.That(_packages.Adds, Is.Zero); Assert.That(_controller.CanInstall, Is.False);
            Assert.That(_controller.SelectedRelease, Is.Null); Assert.That(_controller.Record.error, Does.Contain("Authentication"));
        }
        [Test] public void InstallResolvesAgainAndFreezesNewReleaseBeforeDispatch()
        {
            Checked(); _controller.Install(); _controller.Install(); Assert.That(_resolver.Starts, Is.EqualTo(2)); Assert.That(_packages.Adds, Is.Zero);
            var latest = Release(); _packages.OnAdd = source => Assert.That(_store.Saved.target.Source, Is.EqualTo(source));
            _resolver.Complete(new ReleaseResult { Target = latest }); _controller.Tick(); latest.commit = new string('b', 40);
            Assert.That(_packages.Adds, Is.EqualTo(1)); Assert.That(_controller.Record.target.version, Is.EqualTo("0.45.0"));
            Assert.That(_controller.Record.target.commit, Is.EqualTo(new string('a', 40)));
        }
        [Test] public void InstallReleaseFailureDispatchesNothing()
        { Checked(); _controller.Install(); _resolver.Complete(new ReleaseResult { Error = "Offline" }); _controller.Tick(); Assert.That(_packages.Adds, Is.Zero); Assert.That(_controller.CanInstall, Is.False); }
        [Test] public void PackageAppearingDuringRemoteCheckIsPreserved()
        {
            Checked(); _controller.Install(); _packages.Local = new InstalledGod { Id = _profile.packageId, Version = "9.0.0", Source = "Git" };
            _resolver.Complete(new ReleaseResult { Target = Release() }); _controller.Tick(); Assert.That(_packages.Adds, Is.Zero);
        }
        [Test] public void PrerequisiteLossDuringResolutionPreventsDispatch()
        { Checked(); _controller.Install(); _probe.Value.Odin = false; _resolver.Complete(new ReleaseResult { Target = Release() }); _controller.Tick(); Assert.That(_packages.Adds, Is.Zero); }
        [Test] public void CancelledSuccessfulResolutionCannotDispatchOrStartInventory()
        { _controller.GetLatestSource(); _controller.Cancel(); _resolver.Complete(new ReleaseResult { Target = Release() }); _controller.Tick(); Assert.That(_packages.Adds + _packages.Lists, Is.Zero); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.CANCELLED)); }
        [Test] public void CancelDuringInstallResolutionCannotDispatch()
        { Checked(); _controller.Install(); _controller.Cancel(); _resolver.Complete(new ReleaseResult { Target = Release() }); _controller.Tick(); Assert.That(_packages.Adds, Is.Zero); }
        [Test] public void ReloadCannotRestartReleaseResolutionOrAdd()
        { _controller.GetLatestSource(); _resolver = new FakeResolver(); _controller = Create(); _controller.Tick(); Assert.That(_resolver.Starts + _packages.Adds, Is.Zero); Assert.That(_controller.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN)); }
        [Test] public void LatestSourceAfterCompileReloadEnablesInstallWithoutAnotherCompile()
        {
            string root = Path.Combine(Path.GetTempPath(), "BigBangReloadTest-" + Guid.NewGuid().ToString("N"));
            var store = new OperationStore(root);
            try
            {
                _controller = Create(store);
                _probe.Value.Compilation = COMPILE_STATE.UNKNOWN;
                _controller.Check(); _packages.Complete(new PackageResult { Success = true }); _controller.Tick();
                Assert.That(_probe.Compiles, Is.EqualTo(1));
                _probe.Value.Compilation = COMPILE_STATE.SUCCEEDED; _probe.Value.CompilationSerial++;
                _packages = new InstallationControllerTests.FakePackages(); _resolver = new FakeResolver(); _controller = Create(store);
                _controller.RefreshLocal(); Assert.That(_controller.CanInstall, Is.False);
                _controller.GetLatestSource(); _resolver.Complete(new ReleaseResult { Target = Release() }); _controller.Tick();
                _packages.Complete(new PackageResult { Success = true }); _controller.Tick();
                Assert.That(_controller.CanInstall, Is.True); Assert.That(_probe.Compiles, Is.EqualTo(1));
                Assert.That(_packages.Adds, Is.Zero); Assert.That(_controller.SelectedRelease.version, Is.EqualTo("0.45.0"));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        [Test] public void LocalRecheckKeepsVerifiedSourceWithoutGitRequests()
        {
            Checked(); _controller.Check(); _packages.Complete(new PackageResult { Success = true }); _controller.Tick();
            Assert.That(_resolver.Starts, Is.EqualTo(1)); Assert.That(_controller.CanInstall, Is.True);
        }
        [Test] public void BusyLatestSourceDoesNotStartGitOrPackageRequests()
        {
            _probe.Value.BusyReason = "Wait for Unity compilation."; _controller.GetLatestSource();
            Assert.That(_resolver.Starts + _packages.Lists + _packages.Adds, Is.Zero);
        }
        [Test] public void ReloadKeepsTheActuallyInstalledFrozenRelease()
        {
            Checked(); _controller.Install(); var latest = Release(); _resolver.Complete(new ReleaseResult { Target = latest }); _controller.Tick();
            _packages.Local = new InstalledGod { Id=latest.packageId, Version=latest.version, Source="Git", Repository=latest.repository, Commit=latest.commit };
            _packages.Complete(new PackageResult { Success=true, God=_packages.Local }); _controller.Tick();
            _packages = new InstallationControllerTests.FakePackages { Local=_packages.Local }; _resolver = new FakeResolver(); _probe.Value.CompilationSerial++;
            _controller = Create(); _controller.Tick(); Assert.That(_controller.CanOpen, Is.True); Assert.That(_resolver.Starts, Is.Zero);
            Assert.That(_controller.Record.target.version, Is.EqualTo("0.45.0"));
        }
        [Test] public void TagsSortSemanticallyAndUsePeeledCommit()
        {
            var tags = GitReleaseResolver.ParseTags(new string('b',40)+"\trefs/tags/v0.9.0\n"+new string('c',40)+"\trefs/tags/v0.10.0\n"+new string('a',40)+"\trefs/tags/v0.10.0^{}\n"+new string('d',40)+"\trefs/tags/v9.0.0-beta\n");
            Assert.That(tags.Length, Is.EqualTo(2)); Assert.That(tags[0].Version.ToString(), Is.EqualTo("0.10.0")); Assert.That(tags[0].Commit, Is.EqualTo(new string('a',40)));
        }
        [Test] public void PeeledCommitSurvivesReorderedRefOutput()
        { var tags = GitReleaseResolver.ParseTags(new string('a',40)+" refs/tags/v1.0.0^{}\n"+new string('b',40)+" refs/tags/v1.0.0\n"); Assert.That(tags[0].Commit, Is.EqualTo(new string('a',40))); }
        [TestCase("main")][TestCase("v1.0")][TestCase("v1.0.0-rc.1")][TestCase("v9999999999999999.0.0")]
        public void UnreleasedOrMalformedRefsCannotBecomeTargets(string name)
        { Assert.That(GitReleaseResolver.ParseTags(new string('a',40)+" refs/tags/"+name), Is.Empty); }
        private string Manifest(string version="0.45.0", string unity="6000.6", string patch="3f1", string id="com.geurts.gameforge.god") =>
            "{\"name\":\""+id+"\",\"version\":\""+version+"\",\"unity\":\""+unity+"\",\"unityRelease\":\""+patch+"\"}";
        private GitReleaseResolver.ReleaseTag Tag() => new GitReleaseResolver.ReleaseTag {Name="v0.45.0",Version=new Version(0,45,0),Commit=new string('a',40)};
        [Test] public void RemoteManifestSelectsExactCommitAndRetainsCapabilityProfile()
        { Assert.That(GitReleaseResolver.TryTarget(Tag(),Manifest(),_profile,out var target), Is.True); Assert.That(target.Source, Does.EndWith(new string('a',40))); Assert.That(_profile.version, Is.EqualTo("0.44.0")); Assert.That(target.capabilities.Length, Is.EqualTo(_profile.capabilities.Length)); }
        [TestCase("6000.7","1f1")][TestCase("6000.6","4f1")][TestCase("6000.6","3f2")]
        public void ReleaseAboveCurrentEditorIsNotSelected(string unity,string patch)
        { Assert.That(GitReleaseResolver.TryTarget(Tag(),Manifest(unity:unity,patch:patch),_profile,"6000.6.3f1",out _), Is.False); }
        [TestCase("6000.6","3f1","6000.6.5f1")]
        [TestCase("6000.6","4f1","6000.6.5f1")]
        [TestCase("6000.6","5f1","6000.6.5f1")]
        [TestCase("6000.7","1f1","6000.7.1f1")]
        public void CurrentEditorCanSelectReleaseAboveOriginalBaseline(string unity,string patch,string current)
        {
            Assert.That(GitReleaseResolver.TryTarget(Tag(),Manifest(unity:unity,patch:patch),_profile,current,out var target), Is.True);
            Assert.That(target.unity, Is.EqualTo(unity + "." + patch));
            Assert.That(_profile.unity, Is.EqualTo("6000.6.3f1"));
        }
        [TestCase("6000.6","6f1")][TestCase("6000.7","0f1")]
        public void NewerEditorStillRejectsReleaseItCannotRun(string unity,string patch)
        { Assert.That(GitReleaseResolver.TryTarget(Tag(),Manifest(unity:unity,patch:patch),_profile,"6000.6.5f1",out _), Is.False); }
        [Test] public void MissingManifestPatchUsesSeriesMinimumWithoutLoweringForgeFloor()
        {
            Assert.That(GitReleaseResolver.TryTarget(Tag(),Manifest(patch:""),_profile,"6000.6.5f1",out var target), Is.True);
            Assert.That(target.unity, Is.EqualTo("6000.6.3f1"));
        }
        [TestCase("6000.6.3","f1")][TestCase("6000.7","garbage")][TestCase("6000.6","3f1junk")]
        public void MalformedMinimumFailsBeforeCompatibilityFiltering(string unity,string patch)
        { Assert.Throws<IOException>(() => GitReleaseResolver.TryTarget(Tag(),Manifest(unity:unity,patch:patch),_profile,"6000.6.5f1",out _)); }
        /// <summary>Rejects an otherwise valid published release below the required Compatibility-aware God cohort.</summary>
        [Test] public void OlderGodReleaseCannotBypassTheRequiredCompatibilityCohort()
        {
            var older = new GitReleaseResolver.ReleaseTag { Name = "v0.43.1", Version = new Version(0, 43, 1), Commit = new string('a', 40) };
            Assert.That(GitReleaseResolver.TryTarget(older, Manifest(version: "0.43.1"), _profile, out _), Is.False);
        }
        [Test] public void TagVersionMismatchFailsClosed() => Assert.Throws<IOException>(() => GitReleaseResolver.TryTarget(Tag(),Manifest(version:"0.29.0"),_profile,out _));
        [Test] public void WrongPackageFailsClosed() => Assert.Throws<IOException>(() => GitReleaseResolver.TryTarget(Tag(),Manifest(id:"com.other.god"),_profile,out _));
        [Test] public void MissingUnityBaselineFailsClosed() => Assert.Throws<IOException>(() => GitReleaseResolver.TryTarget(Tag(),Manifest(unity:""),_profile,out _));
        private sealed class FakeResolver : IReleaseResolver
        {
            internal int Starts;
            private ReleaseResult _result;
            public bool Busy { get; private set; }
            public void Begin() { Starts++; Busy=true; }
            internal void Complete(ReleaseResult result) { _result=result; }
            public bool Poll(out ReleaseResult result) { result=_result; if(result==null)return false; _result=null; Busy=false; return true; }
            public void Cancel() { }
            public void Dispose() { }
        }
    }
}
