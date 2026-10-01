// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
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
        [Test] public void MalformedOperationIsRejected()
        {
            string root = Path.Combine(Path.GetTempPath(), "bigbang_bad_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Library", "GeurtsGameForgeBigBang"));
            try { File.WriteAllText(Path.Combine(root, "Library", "GeurtsGameForgeBigBang", "operation.json"), "{\"schemaVersion\":99}"); Assert.Throws<IOException>(() => new OperationStore(root).Load()); }
            finally { Directory.Delete(root, true); }
        }
        [TestCase(INSTALL_STAGE.INSTALLING, "Installing God")]
        [TestCase(INSTALL_STAGE.VALIDATING, "Installed - validating")]
        [TestCase(INSTALL_STAGE.COMPILATION_FAILED, "Installed - compilation failed")]
        [TestCase(INSTALL_STAGE.INSTALLATION_FAILED, "Installation failed")]
        [TestCase(INSTALL_STAGE.UNKNOWN, "Outcome unknown - check required")]
        [TestCase(INSTALL_STAGE.READY, "God ready")]
        public void AllMaterialStatesHaveWrittenLabels(INSTALL_STAGE stage, string label) => Assert.That(BigBangWindow.StageLabel(stage), Is.EqualTo(label));
    }
}
