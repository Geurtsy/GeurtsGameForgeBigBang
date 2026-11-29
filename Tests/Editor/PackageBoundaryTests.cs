// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    internal sealed class PackageBoundaryTests
    {
        [Test] public void AssemblyIsEditorOnlyAndIndependent()
        {
            var assembly = CompilationPipeline.GetAssemblies(AssembliesType.Editor).Single(item => item.name == "Geurts.GameForge.BigBang.Editor");
            Assert.That(assembly.assemblyReferences.Select(item => item.name).Any(name => name.Contains("God") || name.Contains("QFSW") || name.Contains("Sirenix") || name.Contains("InputSystem") || name.Contains("ugui") || name.Contains("TextMeshPro")), Is.False);
            Assert.That(CompilationPipeline.GetAssemblies(AssembliesType.Player).Any(item => item.name.Contains("BigBang")), Is.False);
        }
        [Test] public void TargetIsImmutableAndOfficial()
        { var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json")); target.Validate(); Assert.That(target.Source, Does.Not.Contain("#main")); }
        [TestCase("missing_library")]
        [TestCase("missing_members")]
        [TestCase("unknown_library")]
        public void TargetRejectsIncompleteCapabilityDefinition(string defect)
        {
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            if (defect == "missing_library") target.capabilities = target.capabilities.Where(item => item.library == "Odin Inspector").ToArray();
            if (defect == "missing_members") target.capabilities[0].members = null;
            if (defect == "unknown_library") target.capabilities[0].library = "Unrecognized tool";
            Assert.Throws<InvalidOperationException>(() => target.Validate());
        }
        [Test] public void OperationStoreRoundTripsAndTouchesOnlyLibrary()
        {
            string root = Path.Combine(Path.GetTempPath(), "bigbang_store_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            try
            {
                var store = new OperationStore(root); store.Save(new OperationRecord { session = "one", message = "保存", stage = INSTALL_STAGE.UNKNOWN });
                Assert.That(store.Load().message, Is.EqualTo("保存"));
                store.Save(new OperationRecord { session = "two", stage = INSTALL_STAGE.READY });
                Assert.That(store.Load().session, Is.EqualTo("two"));
                Assert.That(Directory.GetFiles(root, "*", SearchOption.AllDirectories).Single(), Is.EqualTo(Path.Combine(root, "Library", "GeurtsGameForgeBigBang", "operation.json")));
            }
            finally { Directory.Delete(root, true); }
        }
        [TestCase(INSTALL_STAGE.CHECKING)]
        [TestCase(INSTALL_STAGE.UNKNOWN)]
        [TestCase(INSTALL_STAGE.CANCELLED)]
        public void ReadOnlyCheckSurvivesRealStorageAndEditorRestart(INSTALL_STAGE stage)
        {
            string root = Path.Combine(Path.GetTempPath(), "bigbang_readonly_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var store = new OperationStore(root);
                store.Save(new OperationRecord { session = "previous", stage = stage });
                Assert.That(store.Load().target, Is.Null);
                var profile = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
                var controller = new InstallationController(profile, new InstallationControllerTests.FakePackages(),
                    new InstallationControllerTests.FakeProbe(), store, new InstallationControllerTests.FakeHandoff(), "new_session");
                Assert.That(controller.StorageError, Is.Null);
                controller.Check(); Assert.That(controller.Active, Is.True);
            }
            finally { Directory.Delete(root, true); }
        }
        [Test] public void RealStoragePreservesFrozenDispatchedTarget()
        {
            string root = Path.Combine(Path.GetTempPath(), "bigbang_frozen_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var profile = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
                profile.version = "0.28.0"; profile.commit = new string('a', 40);
                var store = new OperationStore(root); store.Save(new OperationRecord { dispatched = true, target = profile });
                Assert.That(store.Load().target.Source, Is.EqualTo(profile.Source));
                store.Save(new OperationRecord { dispatched = true });
                Assert.Throws<InvalidOperationException>(() => store.Load());
            }
            finally { Directory.Delete(root, true); }
        }
        [Test] public void MalformedOperationIsRejected()
        {
            string root = Path.Combine(Path.GetTempPath(), "bigbang_bad_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Library", "GeurtsGameForgeBigBang"));
            try { File.WriteAllText(Path.Combine(root, "Library", "GeurtsGameForgeBigBang", "operation.json"), "{\"schemaVersion\":99}"); Assert.Throws<IOException>(() => new OperationStore(root).Load()); }
            finally { Directory.Delete(root, true); }
        }
        [Test] public void CachedOnlyCompilationSucceedsWithoutReloadAndRetainsUnchangedImport()
        {
            WithJournal(() =>
            {
                object context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "Library/ScriptAssemblies/current.dll"); JournalEvent("Finished", context);
                Assert.That(CompilationEvidence.Record.awaitingReload, Is.False);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED), "Unchanged loaded assemblies need no reload.");
                Assert.That(CompilationEvidence.ReadState(compiling: true, compilationFailed: false, updating: false),
                    Is.EqualTo(COMPILE_STATE.RUNNING), "A real native compilation takes priority over cached success.");
                CompilationEvidence.InputsImported();
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED));
                Assert.That(CompilationEvidence.Record.assemblies, Is.EqualTo(1));
                Assert.That(CompilationEvidence.Record.compiledAssemblies, Is.Zero);
            });
        }
        [Test] public void ChangedAssemblyRequiresReloadBeforeReadiness()
        {
            WithJournal(() =>
            {
                object context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "cached.dll");
                JournalAssemblyFinished("changed.dll"); JournalEvent("Finished", context);
                Assert.That(CompilationEvidence.Record.assemblies, Is.EqualTo(2));
                Assert.That(CompilationEvidence.Record.compiledAssemblies, Is.EqualTo(1));
                Assert.That(CompilationEvidence.Record.awaitingReload, Is.True);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN), "Idle alone must not authorize changed assemblies before reload.");
                JournalReload(); Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED));

                context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "cached.dll"); JournalEvent("Finished", context);
                Assert.That(CompilationEvidence.Record.compiledAssemblies, Is.Zero);
                Assert.That(CompilationEvidence.Record.awaitingReload, Is.False);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED));
            });
        }
        [Test] public void FailedAssemblyCannotBecomeReadyWhenIdleOrReloaded()
        {
            WithJournal(() =>
            {
                object context = new object(); JournalEvent("Started", context);
                JournalAssemblyFinished("failed.dll", new CompilerMessage
                { type = CompilerMessageType.Error, file = "Assets/failed.cs", message = "Expected compiler failure", line = 1 });
                JournalEvent("Finished", context);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.FAILED));
                JournalReload(); Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.FAILED));
                Assert.That(CompilationEvidence.Record.errors, Does.Contain("Expected compiler failure"));
            });
        }
        [Test] public void IdleWithoutObservedCompilationRemainsUnknown()
        {
            WithJournal(() =>
            {
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN));
                JournalReload(); Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN));
                Assert.That(CompilationEvidence.Record.serial, Is.Zero);
            });
        }
        [TestCase(260)]
        [TestCase(320)]
        public void LongCompilationInputObservesMetadataAndKeepsCanonicalIdentity(int pathLength)
        {
            WithInputDirectory(root => WithJournal(() =>
            {
                string directory = root;
                while (pathLength - 100 - directory.Length > 1)
                    directory = Path.Combine(directory, new string('a', Math.Min(40, pathLength - 101 - directory.Length)));
                string path = Path.Combine(directory, new string('b', pathLength - directory.Length - 4) + ".cs");
                Assert.That(path.Length, Is.EqualTo(pathLength));
                Directory.CreateDirectory(CompilationEvidence.InputFilePath(directory));
                File.WriteAllText(CompilationEvidence.InputFilePath(path), "first bytes");
                string first = CompilationEvidence.FingerprintInputs(new[] { path });
                Assert.That(first, Is.Not.Empty, CompilationEvidence.Record.inputError);
                Assert.That(CompilationEvidence.FingerprintInputs(new[] { CompilationEvidence.InputFilePath(path) }), Is.EqualTo(first));
                File.WriteAllText(CompilationEvidence.InputFilePath(path), "different bytes");
                string changed = CompilationEvidence.FingerprintInputs(new[] { path });
                Assert.That(changed, Is.Not.Empty, CompilationEvidence.Record.inputError);
                Assert.That(changed, Is.Not.EqualTo(first));
            }));
        }
        [Test] public void MissingCompilationInputHasStableMarkerDistinctFromPresentBytes()
        {
            WithInputDirectory(root => WithJournal(() =>
            {
                string directory = Path.Combine(root, "initially_missing");
                string path = Path.Combine(directory, "input.cs");
                string missingDirectory = CompilationEvidence.FingerprintInputs(new[] { path });
                Assert.That(missingDirectory, Is.Not.Empty, CompilationEvidence.Record.inputError);
                Directory.CreateDirectory(directory);
                Assert.That(CompilationEvidence.FingerprintInputs(new[] { path }), Is.EqualTo(missingDirectory));
                File.WriteAllText(path, "present bytes");
                Assert.That(CompilationEvidence.FingerprintInputs(new[] { path }), Is.Not.EqualTo(missingDirectory));
                File.Delete(path);
                Assert.That(CompilationEvidence.FingerprintInputs(new[] { path }), Is.EqualTo(missingDirectory));
                Assert.That(CompilationEvidence.Record.inputError, Is.Null.Or.Empty);
            }));
        }
        [Test] public void UnreadableCompilationInputRemainsUnknownWithActionablePathUntilFreshCycle()
        {
            WithInputDirectory(root => WithJournal(() =>
            {
                object context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "cached.dll"); JournalEvent("Finished", context);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED));
                string path = Path.Combine(root, "locked.cs");
                File.WriteAllText(path, "locked bytes");
                using (var locked = new FileStream(CompilationEvidence.InputFilePath(path), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    CompilationEvidence.Record.inputHash = CompilationEvidence.FingerprintInputs(new[] { path });
                Assert.That(CompilationEvidence.Record.inputHash, Is.Empty);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN));
                Assert.That(CompilationEvidence.Record.inputError, Does.Contain(path).And.Contain("Check prerequisites"));
                var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
                var readiness = new PrerequisiteChecker().Inspect(target);
                Assert.That(readiness.Compilation, Is.EqualTo(COMPILE_STATE.UNKNOWN));
                Assert.That(readiness.CompileDetails, Does.Contain(path).And.Contain("Check prerequisites"));
                JournalReload(); Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN));
                Assert.That(CompilationEvidence.FingerprintInputs(new[] { path }), Is.Not.Empty);
                Assert.That(CompilationEvidence.Record.inputError, Does.Contain(path), "A later read must not erase why this cycle is invalid.");
                context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "cached.dll"); JournalEvent("Finished", context);
                Assert.That(CompilationEvidence.Record.inputError, Is.Empty);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED));
            }));
        }
        [TestCase(@"C:\project\input.cs", @"\\?\C:\project\input.cs")]
        [TestCase(@"\\server\share\input.cs", @"\\?\UNC\server\share\input.cs")]
        [TestCase(@"\\?\C:\project\input.cs", @"\\?\C:\project\input.cs")]
        [TestCase(@"\\?\UNC\server\share\input.cs", @"\\?\UNC\server\share\input.cs")]
        public void WindowsInputPathsSupportDriveUncAndExistingExtendedPrefixes(string path, string expected)
        { Assert.That(CompilationEvidence.InputFilePath(path), Is.EqualTo(expected)); }
        [Test] public void ChangedInputsInvalidateSuccessfulLoadedEvidence()
        {
            WithJournal(() =>
            {
                object context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "Library/ScriptAssemblies/current.dll"); JournalEvent("Finished", context);
                CompilationEvidence.Record.inputHash = "different previous bytes";
                CompilationEvidence.InputsImported();
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN));
            });
        }
        [Test] public void BoxedCompilationContextsCompleteByValue()
        {
            WithJournal(() =>
            {
                object started = (object)37L, finished = (object)37L;
                Assert.That(ReferenceEquals(started, finished), Is.False);
                JournalEvent("Started", started); JournalEvent("AssemblyNotRequired", "cached.dll");
                JournalEvent("Finished", finished);
                Assert.That(CompilationEvidence.Record.running, Is.False);
                Assert.That(CompilationEvidence.Record.awaitingReload, Is.False);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED));
            });
        }
        [Test] public void UnmatchedFinishStopsRunningWithoutAuthorizingSuccess()
        {
            WithJournal(() =>
            {
                JournalEvent("Started", new object()); CompilationEvidence.Record.requested = true;
                JournalEvent("AssemblyNotRequired", "cached.dll"); JournalEvent("Finished", new object());
                Assert.That(CompilationEvidence.Record.running, Is.False);
                Assert.That(CompilationEvidence.Record.requested, Is.False);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN));
            });
        }
        [Test] public void InterruptedRunningCycleReloadsToUnknownAndAllowsFreshEvidence()
        {
            WithJournal(() =>
            {
                object context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "cached.dll"); CompilationEvidence.Record.requested = true;
                JournalReload();
                Assert.That(CompilationEvidence.Record.running, Is.False);
                Assert.That(CompilationEvidence.Record.requested, Is.False);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.UNKNOWN));
                context = new object(); JournalEvent("Started", context);
                JournalEvent("AssemblyNotRequired", "cached.dll"); JournalEvent("Finished", context); JournalReload();
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.SUCCEEDED));
            });
        }
        [Test] public void InterruptedFailedCycleKeepsItsErrorsAfterReload()
        {
            WithJournal(() =>
            {
                JournalEvent("Started", new object()); CompilationEvidence.Record.failed = true;
                CompilationEvidence.Record.errors = "Compiler failure"; JournalReload();
                Assert.That(CompilationEvidence.Record.running, Is.False);
                Assert.That(ReadIdleJournalState(), Is.EqualTo(COMPILE_STATE.FAILED));
                Assert.That(CompilationEvidence.Record.errors, Is.EqualTo("Compiler failure"));
            });
        }
        /// <summary>Evaluates the simulated journal independently of compilation Unity schedules for the test runner.</summary>
        private static COMPILE_STATE ReadIdleJournalState() =>
            CompilationEvidence.ReadState(compiling: false, compilationFailed: false, updating: false);

        private static void JournalReload() => typeof(CompilationEvidence).GetMethod("RecoverReload", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        private static void JournalEvent(string method, object argument) => typeof(CompilationEvidence)
            .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new[] { argument });
        private static void JournalAssemblyFinished(string path, params CompilerMessage[] messages) => typeof(CompilationEvidence)
            .GetMethod("AssemblyFinished", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { path, messages });
        private static void WithInputDirectory(Action<string> assertion)
        {
            string temporaryRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string root = Path.GetFullPath(Path.Combine(temporaryRoot, "bigbang_input_" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(root);
            try { assertion(root); }
            finally
            {
                if (!root.StartsWith(temporaryRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Input fixture cleanup escaped its temporary root.");
                Directory.Delete(CompilationEvidence.InputFilePath(root), true);
            }
        }
        private static void WithJournal(Action assertion)
        {
            var field = typeof(CompilationEvidence).GetField("_record", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = CompilationEvidence.Record; field.SetValue(null, new CompilationRecord());
            var context = typeof(CompilationEvidence).GetField("_context", BindingFlags.Static | BindingFlags.NonPublic);
            var tracking = typeof(CompilationEvidence).GetField("_tracking", BindingFlags.Static | BindingFlags.NonPublic);
            object previousContext = context.GetValue(null), previousTracking = tracking.GetValue(null);
            try { assertion(); }
            finally { field.SetValue(null, previous); context.SetValue(null, previousContext); tracking.SetValue(null, previousTracking); SessionState.SetString("Geurts.GameForge.BigBang.Compilation", JsonUtility.ToJson(previous)); }
        }
        [TestCase(INSTALL_STAGE.INSTALLING, "Installing God")]
        [TestCase(INSTALL_STAGE.VALIDATING, "Installed - validating")]
        [TestCase(INSTALL_STAGE.COMPILATION_FAILED, "Installed - compilation failed")]
        [TestCase(INSTALL_STAGE.INSTALLATION_FAILED, "Installation failed")]
        [TestCase(INSTALL_STAGE.UNKNOWN, "Outcome unknown - check required")]
        [TestCase(INSTALL_STAGE.READY, "God installed and compiled")]
        public void AllMaterialStatesHaveWrittenLabels(INSTALL_STAGE stage, string label) => Assert.That(BigBangWindow.StageLabel(stage), Is.EqualTo(label));
    }
}
