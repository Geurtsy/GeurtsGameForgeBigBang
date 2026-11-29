// IMPORTANT: Follow the selected Geurts technical, automation and folder techniques.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Exercises the actual service polling boundary without a native package request, window or expensive source scan.</summary>
    internal sealed class BigBangServicePollingTests
    {
        /// <summary>Creates a controller with the fixture's package and readiness ports.</summary>
        /// <param name="packages">The native package port or fixture recording its requests.</param>
        /// <param name="probe">The port supplying current local prerequisite evidence.</param>
        /// <returns>The isolated installer controller driven by the poll test.</returns>
        private static InstallationController Create(InstallationControllerTests.FakePackages packages, InstallationControllerTests.FakeProbe probe)
        {
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            return new InstallationController(target, packages, probe, new InstallationControllerTests.FakeStore(), new InstallationControllerTests.FakeHandoff(), "poll-test");
        }
        /// <summary>Checks that passive invalidation and idle ticks avoid rereading heavy compilation evidence.</summary>
        [Test] public void RepeatedInactiveTicksAndInvalidationNeverReadHeavyEvidence()
        {
            var packages = new InstallationControllerTests.FakePackages(); var probe = new InstallationControllerTests.FakeProbe();
            var controller = Create(packages, probe); var pump = new BigBangServicePump(); int compilationReads = 0, steamTicks = 0;
            pump.Invalidate(controller);
            for (int i = 0; i < 20; i++) pump.Tick(controller, false, false, () => { compilationReads++; return COMPILE_STATE.SUCCEEDED; }, () => "", () => steamTicks++, null);
            Assert.That(probe.Inspects, Is.Zero); Assert.That(compilationReads, Is.Zero); Assert.That(steamTicks, Is.Zero);
            Assert.That(packages.Adds + packages.Lists, Is.Zero); Assert.That(controller.CanInstall || controller.CanOpen, Is.False);
        }
        /// <summary>Checks that Play Mode defers active work and returning idle resumes it without redispatch.</summary>
        [Test] public void PlayDefersOwnedRequestsWithoutLosingOrRedispatchingThemAndIdleResumes()
        {
            var packages = new InstallationControllerTests.FakePackages(); var probe = new InstallationControllerTests.FakeProbe();
            var controller = Create(packages, probe); var pump = new BigBangServicePump(); controller.Check();
            packages.Complete(new PackageResult { Success = true }); int checkedBefore = probe.Inspects, compilationReads = 0, steamTicks = 0;
            for (int i = 0; i < 8; i++) pump.Tick(controller, true, true, () => { compilationReads++; return COMPILE_STATE.SUCCEEDED; }, () => "Exit Play Mode before setup.", () => steamTicks++, null);
            Assert.That(probe.Inspects, Is.EqualTo(checkedBefore)); Assert.That(compilationReads + steamTicks, Is.Zero); Assert.That(packages.Busy, Is.True);
            pump.Tick(controller, false, false, () => COMPILE_STATE.SUCCEEDED, () => "", () => steamTicks++, null);
            Assert.That(packages.Busy, Is.False); Assert.That(probe.Inspects, Is.GreaterThan(checkedBefore));
            Assert.That(packages.Lists, Is.EqualTo(1)); Assert.That(packages.Adds, Is.Zero);
        }
        /// <summary>Checks that explicit checks use fresh evidence and idle polling retains their results.</summary>
        [Test] public void ExplicitCheckIsFreshAndUnrelatedIdleDoesNotEraseItsReadiness()
        {
            var packages = new InstallationControllerTests.FakePackages(); var probe = new InstallationControllerTests.FakeProbe();
            var controller = Create(packages, probe); controller.Check(); packages.Complete(new PackageResult { Success = true }); controller.Tick();
            Assert.That(controller.CanInstall, Is.True); int before = probe.Inspects; var pump = new BigBangServicePump();
            pump.Tick(controller, false, false, () => throw new InvalidOperationException("Idle compilation scan"), () => "", () => throw new InvalidOperationException("Idle Steam scan"), null);
            Assert.That(controller.CanInstall, Is.True); Assert.That(probe.Inspects, Is.EqualTo(before));
            probe.Value.Compatibility = false; pump.Invalidate(controller); Assert.That(controller.CanInstall, Is.False);
            controller.Check(); Assert.That(probe.Inspects, Is.GreaterThan(before)); Assert.That(controller.Readiness.Compatibility, Is.False); Assert.That(packages.Adds, Is.Zero);
        }
        /// <summary>Checks that passive invalidation preserves failure and starts neither storage nor package work.</summary>
        [Test] public void PassiveInvalidationRetainsFailureAndDoesNotWriteOrAcquirePackages()
        {
            var packages = new InstallationControllerTests.FakePackages(); var probe = new InstallationControllerTests.FakeProbe(); var controller = Create(packages, probe);
            controller.Record.stage = INSTALL_STAGE.INSTALLATION_FAILED; controller.Record.message = "Actual prior failure";
            new BigBangServicePump().Invalidate(controller);
            Assert.That(controller.Record.stage, Is.EqualTo(INSTALL_STAGE.INSTALLATION_FAILED)); Assert.That(controller.Record.message, Is.EqualTo("Actual prior failure"));
            Assert.That(controller.Readiness, Is.Null); Assert.That(probe.Inspects + packages.Adds + packages.Lists, Is.Zero);
        }
        /// <summary>Checks that a busy host does not read the compilation input fingerprint.</summary>
        [Test] public void ActiveBusyHostDoesNotReadCompilationFingerprint()
        {
            var packages = new InstallationControllerTests.FakePackages(); var probe = new InstallationControllerTests.FakeProbe(); var controller = Create(packages, probe); controller.Check();
            probe.Value.BusyReason = "Wait for compilation and script reload to finish.";
            new BigBangServicePump().Tick(controller, false, false, () => throw new InvalidOperationException("Busy compilation hash"), () => probe.Value.BusyReason, null, null);
            Assert.That(packages.Busy, Is.True); Assert.That(packages.Lists, Is.EqualTo(1)); Assert.That(packages.Adds, Is.Zero);
        }
    }
}
