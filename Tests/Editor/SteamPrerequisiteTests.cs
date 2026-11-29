// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Exercises local Steam wrapper admission and its explicit acquisition state machine.</summary>
    internal sealed class SteamPrerequisiteTests
    {
        /// <summary>Checks native architecture without requiring an exact SDK binary digest or length.</summary>
        [TestCase((ushort)0x8664, true), TestCase((ushort)0x014c, false)]
        public void NativeBinaryUsesArchitectureWithoutChecksum(ushort architecture, bool expected)
        {
            string path = Path.Combine(Path.GetTempPath(), "ggfb_pe_" + Guid.NewGuid().ToString("N") + ".dll");
            try
            {
                using (var stream = new FileStream(path, FileMode.CreateNew))
                using (var writer = new BinaryWriter(stream))
                {
                    writer.Write((ushort)0x5a4d); stream.Position = 0x3c; writer.Write(64);
                    stream.Position = 64; writer.Write((uint)0x4550); writer.Write(architecture); writer.Write(new byte[37]);
                }
                Assert.That(SteamPrerequisite.NativeMatches(path), Is.EqualTo(expected));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        /// <summary>Verifies that missing Steam evidence blocks admission even with an empty diagnostic.</summary>
        /// <param name="detail">The supplied diagnostic text for the missing Steam evidence.</param>
        [TestCase(null)] [TestCase("")]
        public void MissingSteamAlwaysBlocksEvenWithoutDiagnosticText(string detail)
        {
            var probe = new InstallationControllerTests.FakeProbe(); probe.Value.Steam = false; probe.Value.SteamDetails = detail;
            Assert.That(probe.Value.BlockReason, Does.Contain("Steam API is required"));
            Assert.That(probe.Value.GodBlockReason, Is.EqualTo(probe.Value.BlockReason));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void MandatoryWrapperBlocksInstallAndExistingGodHandoffUntilVerified()
        {
            var readiness = new InstallationControllerTests.FakeProbe(); readiness.Value.Steam = false;
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            var packages = new InstallationControllerTests.FakePackages();
            var controller = new InstallationController(target, packages, readiness, new InstallationControllerTests.FakeStore(), new InstallationControllerTests.FakeHandoff(), "test");
            controller.Check(); packages.Complete(new PackageResult { Success = true }); controller.Tick();
            Assert.That(controller.CanInstall, Is.False); Assert.That(controller.InstallReason, Does.Contain("Steam missing"));
            packages.Local = new InstalledGod { Id = target.packageId, Version = target.version, Source = "Git", Repository = target.repository, Commit = target.commit };
            controller.Check(); packages.Complete(new PackageResult { Success = true, God = packages.Local }); controller.Tick();
            Assert.That(controller.CanOpen, Is.False); Assert.That(packages.Adds, Is.Zero);
            Assert.That(controller.Active, Is.False, "Missing Steam must leave acquisition controls available.");
            Assert.That(packages.Local.Version, Is.EqualTo(target.version), "Existing God remains installed.");
            readiness.Value.Steam = true;
            controller.Check(); packages.Complete(new PackageResult { Success = true, God = packages.Local }); controller.Tick();
            Assert.That(controller.CanOpen, Is.True); Assert.That(packages.Adds, Is.Zero);
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void WrapperRemovalBetweenReviewAndDispatchPreventsGodAdd()
        {
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            var probe = new InstallationControllerTests.FakeProbe(); var packages = new InstallationControllerTests.FakePackages();
            var controller = new InstallationController(target, packages, probe, new InstallationControllerTests.FakeStore(), new InstallationControllerTests.FakeHandoff(), "test");
            controller.Check(); packages.Complete(new PackageResult { Success = true }); controller.Tick(); Assert.That(controller.CanInstall, Is.True);
            probe.Value.Steam = false; controller.Install(); Assert.That(packages.Adds, Is.Zero);
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void AcquisitionPersistsIntentBeforeOneDispatchAndNeedsFreshCompilation()
        {
            var state = new SteamAcquisitionState { Serial = 3, Compilation = COMPILE_STATE.SUCCEEDED };
            SteamAcquisitionRecord saved = null; int dispatches = 0;
            var controller = new SteamAcquisitionController(null, () => state, list => { Assert.That(saved.dispatched, Is.True); dispatches++; }, record => saved = record);
            controller.Add(""); controller.Add(""); Assert.That(dispatches, Is.EqualTo(1));
            state.Present = state.Compatible = true; controller.Complete(true, "");
            Assert.That(controller.Record.stage, Is.EqualTo(STEAM_ACQUISITION_STAGE.VALIDATING));
            state.Serial++; controller.Tick(); Assert.That(controller.Record.stage, Is.EqualTo(STEAM_ACQUISITION_STAGE.READY));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void ReloadNeverRedispatchesAndUnknownOutcomeNeedsAnExplicitCheck()
        {
            int dispatches = 0;
            var controller = new SteamAcquisitionController(new SteamAcquisitionRecord { stage = STEAM_ACQUISITION_STAGE.ADDING, dispatched = true },
                () => new SteamAcquisitionState(), list => dispatches++, record => { });
            controller.Add(""); Assert.That(dispatches, Is.Zero); Assert.That(controller.Record.stage, Is.EqualTo(STEAM_ACQUISITION_STAGE.UNKNOWN));
            controller.Check(""); controller.Complete(true, ""); controller.Add(""); Assert.That(dispatches, Is.EqualTo(2));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void DifferingInstallationAndConflictingImportArePreserved()
        {
            int dispatches = 0; var state = new SteamAcquisitionState { Present = true };
            var controller = new SteamAcquisitionController(null, () => state, list => dispatches++, record => { });
            controller.Add(""); state.Present = false; state.Conflicts = true; controller.Add(""); Assert.That(dispatches, Is.Zero);
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void PersistenceFailureBlocksDispatchAndCancellationNeverClaimsToUndoAnActiveRequest()
        {
            int dispatches = 0;
            var failed = new SteamAcquisitionController(null, () => new SteamAcquisitionState(), list => dispatches++, record => throw new IOException("denied"));
            Assert.Throws<IOException>(() => failed.Add("")); Assert.That(dispatches, Is.Zero);
            Assert.That(failed.AddReason(""), Does.Contain("could not be saved"));
            var active = new SteamAcquisitionController(null, () => new SteamAcquisitionState(), list => dispatches++, record => { });
            active.Add(""); active.Cancel(); Assert.That(active.Busy, Is.True); Assert.That(active.Record.message, Does.Contain("continues"));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void PassiveApiCheckRejectsAnUnrelatedAssemblyWithoutInvokingIt() => Assert.That(SteamPrerequisite.HasApi(typeof(SteamPrerequisiteTests).Assembly), Is.False);
    }
}
