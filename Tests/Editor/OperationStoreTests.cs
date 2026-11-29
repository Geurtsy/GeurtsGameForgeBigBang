// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Exercises replacement, path validation and recovery through an isolated installer store.</summary>
    internal sealed class OperationStoreTests
    {
        private string _root, _destination, _temporary;
        private const int RemoveReplaced = unchecked((int)0x80070497);

        /// <summary>Creates two private records for replacement and preservation checks.</summary>
        [SetUp] public void SetUp()
        {
            _root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "bigbang_write_" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_root);
            _destination = Path.Combine(_root, "record.json"); _temporary = _destination + ".tmp";
            File.WriteAllText(_destination, "previous frozen intent"); File.WriteAllText(_temporary, "complete next intent 保存");
        }

        /// <summary>Removes only the bounded temporary fixture after each check.</summary>
        [TearDown] public void TearDown()
        {
            string parent = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            if (!_root.StartsWith(parent, StringComparison.OrdinalIgnoreCase)) throw new IOException("Fixture escaped temporary storage.");
            Directory.Delete(_root, true);
        }

        /// <summary>Exercises safe transient promotion without deleting either complete record.</summary>
        [Test] public void TransientRemoveFailureRetainsBothRecordsUntilSuccessfulPromotion()
        {
            int calls = 0, guards = 0, pauses = 0;
            OperationStore.Promote(_temporary, _destination, () => guards++, (source, destination) => {
                Assert.That(File.ReadAllText(destination), Is.EqualTo("previous frozen intent"));
                Assert.That(File.ReadAllText(source), Is.EqualTo("complete next intent 保存"));
                if (++calls < 3) throw new IOException("Unable to remove the file to be replaced", RemoveReplaced);
                File.Replace(source, destination, null);
            }, milliseconds => { Assert.That(milliseconds, Is.EqualTo(20)); pauses++; });
            Assert.That(calls, Is.EqualTo(3)); Assert.That(guards, Is.EqualTo(3)); Assert.That(pauses, Is.EqualTo(2));
            Assert.That(File.ReadAllText(_destination), Is.EqualTo("complete next intent 保存")); Assert.That(File.Exists(_temporary), Is.False);
        }

        /// <summary>Verifies persistent replacement failure is bounded and retains committed intent.</summary>
        [Test] public void PersistentRemoveFailureStopsAndPreservesPreviouslyCommittedIntent()
        {
            int calls = 0, pauses = 0;
            var failure = new IOException("still blocked", RemoveReplaced);
            Assert.That(Assert.Throws<IOException>(() => OperationStore.Promote(_temporary, _destination, () => { },
                (source, destination) => { calls++; throw failure; }, milliseconds => pauses++)), Is.SameAs(failure));
            Assert.That(calls, Is.EqualTo(5)); Assert.That(pauses, Is.EqualTo(4));
            Assert.That(File.ReadAllText(_destination), Is.EqualTo("previous frozen intent"));
            Assert.That(File.ReadAllText(_temporary), Is.EqualTo("complete next intent 保存"));
        }

        /// <summary>Verifies other I/O outcomes propagate without a replacement retry.</summary>
        /// <param name="hresult">The Windows failure code that must remain visible.</param>
        [TestCase(unchecked((int)0x80070005))]
        [TestCase(unchecked((int)0x80070020))]
        [TestCase(unchecked((int)0x80070498))]
        public void OtherIoFailuresAreVisibleWithoutRetry(int hresult)
        {
            int calls = 0;
            Assert.Throws<IOException>(() => OperationStore.Promote(_temporary, _destination, () => { },
                (source, destination) => { calls++; throw new IOException("not a safe replacement retry", hresult); },
                milliseconds => Assert.Fail("Unexpected retry")));
            Assert.That(calls, Is.EqualTo(1)); Assert.That(File.ReadAllText(_destination), Is.EqualTo("previous frozen intent"));
        }

        /// <summary>Stops promotion when a later path validation detects unsafe storage.</summary>
        [Test] public void RetryRevalidatesPathsAndStopsWhenGuardChanges()
        {
            int guards = 0, calls = 0;
            Assert.Throws<IOException>(() => OperationStore.Promote(_temporary, _destination,
                () => { if (++guards > 1) throw new IOException("path changed to a link"); },
                (source, destination) => { calls++; throw new IOException("transient", RemoveReplaced); }, milliseconds => { }));
            Assert.That(calls, Is.EqualTo(1)); Assert.That(File.ReadAllText(_destination), Is.EqualTo("previous frozen intent"));
        }

        /// <summary>Refuses a retry when the failed replacement no longer retains both names.</summary>
        /// <param name="removeDestination">Selects which fixture record disappears during failure.</param>
        [TestCase(true)]
        [TestCase(false)]
        public void MissingRecordAfterFailureDoesNotAuthorizeReplacementRetry(bool removeDestination)
        {
            int calls = 0;
            Assert.Throws<IOException>(() => OperationStore.Promote(_temporary, _destination, () => { },
                (source, destination) => { calls++; File.Delete(removeDestination ? destination : source); throw new IOException("changed names", RemoveReplaced); },
                milliseconds => Assert.Fail("Unknown outcome was retried")));
            Assert.That(calls, Is.EqualTo(1));
        }

        /// <summary>Exercises real repeated writes, frozen-target persistence and reload without another package request.</summary>
        [Test] public void RepeatedWatchedWritesAndReloadPreserveFrozenDispatchedTargetWithoutRedispatch()
        {
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            target.version = "0.39.3"; target.commit = new string('a', 40);
            var store = new OperationStore(_root);
            var record = new OperationRecord { dispatched = true, target = target.Freeze(), operationId = "frozen_intent", session = "same_session", stage = INSTALL_STAGE.INSTALLING };
            using (var watcher = new FileSystemWatcher(_root) { IncludeSubdirectories = true, EnableRaisingEvents = true })
            {
                for (int index = 0; index < 100; index++) {
                    record.message = "saved transition " + index + " 保存"; store.Save(record);
                    Assert.That(store.Load().message, Is.EqualTo(record.message));
                    Assert.That(store.Load().target.Source, Is.EqualTo(target.Source));
                }
            }
            var packages = new InstallationControllerTests.FakePackages();
            var probe = new InstallationControllerTests.FakeProbe();
            var reloaded = new InstallationController(target, packages, probe, new OperationStore(_root),
                new InstallationControllerTests.FakeHandoff(), "same_session");
            reloaded.Tick();
            Assert.That(reloaded.StorageError, Is.Null); Assert.That(reloaded.Record.dispatched, Is.True);
            Assert.That(reloaded.Record.target.Source, Is.EqualTo(target.Source));
            Assert.That(packages.Adds + packages.Lists + probe.Compiles, Is.Zero);
            Assert.That(reloaded.Record.stage, Is.EqualTo(INSTALL_STAGE.UNKNOWN));
        }

        /// <summary>Preserves committed bytes when an actual reader prevents replacement.</summary>
        [Test] public void LockedCommittedRecordFailsWithoutDeletingOrTruncatingIt()
        {
            var store = new OperationStore(_root); store.Save(new OperationRecord { session = "previous", message = "frozen previous" });
            string path = Path.Combine(_root, "Library/GeurtsGameForgeBigBang/operation.json");
            byte[] previous = File.ReadAllBytes(path);
            using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => store.Save(new OperationRecord { session = "next", message = "new intent" }));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(previous)); Assert.That(store.Load().session, Is.EqualTo("previous"));
        }
    }
}
