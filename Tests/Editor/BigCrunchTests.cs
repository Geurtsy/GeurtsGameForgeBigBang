// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    internal sealed class BigCrunchTests
    {
        private sealed class Packages : ICrunchPackages
        {
            internal int Lists, DryRuns, Removes, Releases;
            internal CrunchResult Next;
            internal string[] PreviewPins, RemovalPins;
            public void List() { Lists++; }
            public void Change(string[] ids, string[] retainedPins, bool dryRun) { if (dryRun) { DryRuns++; PreviewPins = retainedPins; } else { Removes++; RemovalPins = retainedPins; } }
            public bool Poll(out CrunchResult result) { result = Next; Next = null; return result != null; }
            public void Release() { Releases++; }
        }
        private static CrunchPackage Package(string id, string source = "Git", string version = "1.0.0") => new CrunchPackage { Id = id, Source = source, Version = version, Identity = id + "@" + version };
        private static readonly CrunchPackage[] _installed = { Package("com.geurts.gameforge.bigbang"), Package("com.geurts.gameforge.god"), Package("com.rlabrecque.steamworks.net") };
        private static readonly CrunchPackage[] _removed = { _installed[2] };
        private static void Complete(Packages packages, BigCrunchController controller, CrunchPackage[] inventory) { packages.Next = new CrunchResult { Success = true, Packages = inventory }; controller.Tick(); }
        private static void Review(Packages packages, BigCrunchController controller) { controller.Preview(); Complete(packages, controller, _installed); Complete(packages, controller, _removed); }
        /// <summary>Verifies the PreviewUsesDryRunAndKeepsMutationDisabledUntilVerified removal contract with isolated owned resources.</summary>
        [Test] public void PreviewUsesDryRunAndKeepsMutationDisabledUntilVerified()
        {
            var packages = new Packages(); int cleanup = 0, saved = 0;
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => saved++, ids => cleanup++);
            Assert.That(packages.Lists, Is.Zero); Assert.That(controller.CanRemove, Is.False);
            controller.Preview(); controller.Remove(true); Assert.That(packages.Removes, Is.Zero);
            Complete(packages, controller, _installed); Assert.That(packages.DryRuns, Is.EqualTo(1)); Assert.That(controller.CanRemove, Is.False);
            Complete(packages, controller, _removed); Assert.That(controller.CanRemove, Is.True);
            Assert.That(controller.Record.targets, Does.Contain("com.geurts.gameforge.bigbang")); Assert.That(saved + cleanup + packages.Removes, Is.Zero);
        }
        /// <summary>Verifies the ConfirmationPersistsBeforeSingleDispatchAndCleansOnlyAfterVerification removal contract with isolated owned resources.</summary>
        [Test] public void ConfirmationPersistsBeforeSingleDispatchAndCleansOnlyAfterVerification()
        {
            var packages = new Packages(); int cleanup = 0; bool persisted = false;
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => persisted = true, ids => { Assert.That(persisted, Is.True); Assert.That(ids.Length, Is.EqualTo(2)); cleanup++; });
            Review(packages, controller); controller.Remove(true); controller.Remove(true);
            Assert.That(persisted, Is.True); Assert.That(packages.Removes, Is.EqualTo(1)); Assert.That(cleanup, Is.Zero);
            Complete(packages, controller, _removed); Assert.That(cleanup, Is.Zero); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.VERIFYING));
            Complete(packages, controller, _removed); Assert.That(cleanup, Is.EqualTo(1)); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.SUCCEEDED)); Assert.That(packages.Releases, Is.EqualTo(1));
        }
        /// <summary>Verifies the CancellationAndBusyStateNeverRemovePackages removal contract with isolated owned resources.</summary>
        [Test] public void CancellationAndBusyStateNeverRemovePackages()
        {
            var packages = new Packages(); string busy = "";
            var controller = new BigCrunchController(packages, () => busy, () => "stable", r => { }, ids => { });
            Review(packages, controller); busy = "building"; controller.Remove(true); Assert.That(packages.Removes, Is.Zero);
            busy = ""; controller.Remove(false); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.IDLE)); Assert.That(packages.Removes, Is.Zero);
        }
        /// <summary>Verifies the ChangedPackageInputsInvalidateConfirmation removal contract with isolated owned resources.</summary>
        [Test] public void ChangedPackageInputsInvalidateConfirmation()
        {
            var packages = new Packages(); string stamp = "before";
            var controller = new BigCrunchController(packages, () => "", () => stamp, r => { }, ids => { });
            Review(packages, controller); stamp = "after"; controller.Remove(true);
            Assert.That(packages.Removes, Is.Zero); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.FAILED)); Assert.That(controller.Record.message, Does.Contain("changed"));
        }
        [TestCase("Embedded")] [TestCase("Local")] [TestCase("LocalTarball")]
        /// <summary>Verifies the SourceFoldersAreNeverDeleted removal contract with isolated owned resources.</summary>
        public void SourceFoldersAreNeverDeleted(string source)
        {
            var packages = new Packages(); var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => Assert.Fail("No cleanup allowed"));
            controller.Preview(); Complete(packages, controller, new[] { Package("com.geurts.gameforge.god", source) });
            Assert.That(packages.DryRuns + packages.Removes, Is.Zero); Assert.That(controller.Record.message, Does.Contain("source"));
        }
        /// <summary>Verifies the ExternalConsumerBlocksEntireRemoval removal contract with isolated owned resources.</summary>
        [Test] public void ExternalConsumerBlocksEntireRemoval()
        {
            var packages = new Packages(); var external = Package("com.example.game"); external.Dependencies = new[] { "com.geurts.gameforge.god" };
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => { });
            controller.Preview(); Complete(packages, controller, new[] { _installed[0], _installed[1], external });
            Assert.That(packages.DryRuns, Is.Zero); Assert.That(controller.Record.message, Does.Contain("com.example.game"));
        }
        /// <summary>Verifies the DryRunCannotRemoveOrUpdateThirdPartyLibraries removal contract with isolated owned resources.</summary>
        [Test] public void DryRunCannotRemoveOrUpdateThirdPartyLibraries()
        {
            var packages = new Packages(); var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => { });
            controller.Preview(); Complete(packages, controller, _installed); Complete(packages, controller, new[] { Package(_installed[2].Id, "Git", "2.0.0") });
            Assert.That(controller.CanRemove, Is.False); Assert.That(controller.Record.message, Does.Contain(_installed[2].Id)); Assert.That(packages.Removes, Is.Zero);
        }
        /// <summary>Verifies God removal retains actual registry/module versions through the identical reviewed and confirmed transaction.</summary>
        [Test] public void InstalledDependencyVersionsArePinnedBeforePreviewAndFrozenThroughRemoval()
        {
            var packages = new Packages();
            var input = Package("com.unity.inputsystem", "Registry", "1.20.0");
            var module = Package("com.unity.modules.audio", "BuiltIn");
            var before = new[] { _installed[0], _installed[1], _installed[2], input, module };
            var after = new[] { _installed[2], input, module };
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => { });
            controller.Preview(); Complete(packages, controller, before);
            Assert.That(packages.PreviewPins, Is.EqualTo(new[] { "com.unity.inputsystem@1.20.0", "com.unity.modules.audio@1.0.0" }));
            Complete(packages, controller, after); controller.Remove(true);
            Assert.That(packages.RemovalPins, Is.EqualTo(packages.PreviewPins));
            Assert.That(controller.Record.retainedPins, Is.EqualTo(packages.RemovalPins));
            Complete(packages, controller, after); Complete(packages, controller, after);
            Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.SUCCEEDED));
        }
        /// <summary>Verifies a lower registry or built-in version never authorizes removal even when retention was requested.</summary>
        [TestCase("Registry")] [TestCase("BuiltIn")]
        public void RetainedDependencyDowngradeStillBlocksRemoval(string source)
        {
            var packages = new Packages(); var kept = Package("com.example.dependency", source, "2.0.0");
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => Assert.Fail("No settings cleanup allowed"));
            controller.Preview(); Complete(packages, controller, new[] { _installed[0], _installed[1], kept });
            Complete(packages, controller, new[] { Package(kept.Id, source, "1.0.0") }); controller.Remove(true);
            Assert.That(controller.CanRemove, Is.False); Assert.That(packages.Removes, Is.Zero);
            Assert.That(controller.Record.message, Does.Contain(kept.Id));
        }
        /// <summary>Verifies existing Git/local source identities are not rewritten as registry version declarations.</summary>
        [Test] public void GitAndLocalLibrariesKeepTheirOriginalSourceEntries()
        {
            var packages = new Packages(); var local = Package("com.example.local", "Local");
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => { });
            controller.Preview(); Complete(packages, controller, new[] { _installed[0], _installed[1], _installed[2], local });
            Assert.That(packages.PreviewPins, Is.Empty);
            Complete(packages, controller, new[] { _installed[2], local }); Assert.That(controller.CanRemove, Is.True);
        }
        /// <summary>Verifies older local receipts remain readable without introducing automatic requests.</summary>
        [Test] public void PreviousReceiptWithoutRetainedPinsRemainsReadable()
        {
            var packages = new Packages();
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => { },
                new CrunchRecord { stage = CRUNCH_STAGE.SUCCEEDED, targets = new[] { _installed[0].Id }, retainedPins = null });
            Assert.That(controller.Record.retainedPins, Is.Empty); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.SUCCEEDED));
            Assert.That(packages.Lists + packages.DryRuns + packages.Removes, Is.Zero);
        }
        /// <summary>Verifies the RemainingForgePackagePreventsSettingsDeletion removal contract with isolated owned resources.</summary>
        [Test] public void RemainingForgePackagePreventsSettingsDeletion()
        {
            var packages = new Packages(); int cleanup = 0; var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => cleanup++);
            Review(packages, controller); controller.Remove(true); Complete(packages, controller, _removed); Complete(packages, controller, _installed);
            Assert.That(cleanup, Is.Zero); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.FAILED)); Assert.That(packages.Releases, Is.EqualTo(1));
        }
        /// <summary>Verifies the StorageFailurePreventsDispatch removal contract with isolated owned resources.</summary>
        [Test] public void StorageFailurePreventsDispatch()
        {
            var packages = new Packages(); var controller = new BigCrunchController(packages, () => "", () => "stable", r => throw new IOException("denied"), ids => { });
            Review(packages, controller); controller.Remove(true); Assert.That(packages.Removes, Is.Zero); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.FAILED));
        }
        [TestCase(CRUNCH_STAGE.REMOVING)] [TestCase(CRUNCH_STAGE.VERIFYING)]
        /// <summary>Verifies the InterruptedSelfRemovalNeverRedispatches removal contract with isolated owned resources.</summary>
        public void InterruptedSelfRemovalNeverRedispatches(CRUNCH_STAGE stage)
        {
            var packages = new Packages(); var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => { }, new CrunchRecord { stage = stage, targets = new[] { _installed[0].Id } });
            controller.Tick(); controller.Remove(true); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.UNKNOWN)); Assert.That(packages.Removes + packages.Lists, Is.Zero);
        }
        /// <summary>Verifies the OwnedSettingsCleanupPreservesAllOtherContent removal contract with isolated owned resources.</summary>
        [Test] public void OwnedSettingsCleanupPreservesAllOtherContent()
        {
            string root = Path.Combine(Path.GetTempPath(), "bigcrunch_test_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            try
            {
                var store = new CrunchStore(root); string owned = store.SettingsPath(_installed[1].Id); Directory.CreateDirectory(Path.GetDirectoryName(owned)); File.WriteAllText(owned, "owned");
                string user = Path.Combine(root, "game.txt"), peer = store.SettingsPath("com.geurts.gameforge.settings"); File.WriteAllText(user, "game"); File.WriteAllText(peer, "kept");
                store.Cleanup(new[] { _installed[1].Id }); Assert.That(File.Exists(owned), Is.False); Assert.That(File.ReadAllText(user), Is.EqualTo("game")); Assert.That(File.ReadAllText(peer), Is.EqualTo("kept"));
                Assert.Throws<IOException>(() => store.SettingsPath("../../game")); Assert.Throws<IOException>(() => store.Validate(Path.GetTempPath()));
            }
            finally { Directory.Delete(root, true); }
        }
        /// <summary>Verifies native errors never authorize settings deletion or automatic redispatch.</summary>
        [Test] public void PackageRequestFailureRetainsSettingsAndRequiresAnotherPreview()
        {
            var packages = new Packages(); int cleanup = 0;
            var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => cleanup++);
            Review(packages, controller); controller.Remove(true);
            packages.Next = new CrunchResult { Success = false, Error = "UPM failed" }; controller.Tick(); controller.Remove(true);
            Assert.That(cleanup, Is.Zero); Assert.That(packages.Removes, Is.EqualTo(1)); Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.FAILED)); Assert.That(packages.Releases, Is.EqualTo(1));
        }
        /// <summary>Verifies an owned-settings cleanup failure reports failure and releases reload.</summary>
        [Test] public void SettingsFailureDoesNotClaimSuccessOrHoldReload()
        {
            var packages = new Packages(); var controller = new BigCrunchController(packages, () => "", () => "stable", r => { }, ids => throw new IOException("settings locked"));
            Review(packages, controller); controller.Remove(true); Complete(packages, controller, _removed); Complete(packages, controller, _removed);
            Assert.That(controller.Record.stage, Is.EqualTo(CRUNCH_STAGE.FAILED)); Assert.That(controller.Record.message, Does.Contain("settings locked")); Assert.That(packages.Releases, Is.EqualTo(1));
        }
        /// <summary>Verifies the OpeningWindowIsLocalAndRemovalControlsRemainOutsideFoldout removal contract with isolated owned resources.</summary>
        [Test] public void OpeningWindowIsLocalAndRemovalControlsRemainOutsideFoldout()
        {
            var window = ScriptableObject.CreateInstance<BigCrunchWindow>();
            try
            {
                window.CreateGUI(); var root = window.rootVisualElement;
                Assert.That(root.Q<UnityEngine.UIElements.Button>("bigcrunch_preview"), Is.Not.Null);
                Assert.That(root.Q<UnityEngine.UIElements.Button>("bigcrunch_uninstall").enabledSelf, Is.False);
                Assert.That(root.Q<UnityEngine.UIElements.VisualElement>("bigcrunch_actions").GetFirstAncestorOfType<UnityEngine.UIElements.ScrollView>(), Is.SameAs(root.Q<UnityEngine.UIElements.ScrollView>("bigcrunch_review")));
                Assert.That(root.Q<UnityEngine.UIElements.Label>("bigcrunch_targets").text, Does.Contain("not checked"));
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
    }
}
