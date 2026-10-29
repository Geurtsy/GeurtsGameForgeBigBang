// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Exercises actual Unity scene inspection in an empty disposable project without installing God.</summary>
    internal sealed class GuidedSetupPreservationTests
    {
        /// <summary>Refuses authored startup while retaining bytes, asset identity, build order and dirty untitled work.</summary>
        [Test]
        public void AuthoredStartupInspectionPreservesScenesGuidsBuildOrderAndUnsavedWork()
        {
            const string ownedRoot = "Assets/_Project";
            if (Directory.Exists(ownedRoot)) Assert.Ignore("Requires an isolated empty project; never replaces an existing _Project directory.");
            SceneSetup[] original = EditorSceneManager.GetSceneManagerSetup();
            EditorBuildSettingsScene[] originalBuild = EditorBuildSettings.scenes;
            var boot = default(Scene); var unsaved = default(Scene);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(GuidedSetupHost.BootPath)); AssetDatabase.Refresh();
                boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.MoveGameObjectToScene(new GameObject("Authored startup - preserve"), boot);
                Assert.That(EditorSceneManager.SaveScene(boot, GuidedSetupHost.BootPath), Is.True);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GuidedSetupHost.BootPath, false) };
                byte[] sceneBytes = File.ReadAllBytes(GuidedSetupHost.BootPath);
                byte[] metadata = File.ReadAllBytes(GuidedSetupHost.BootPath + ".meta");
                string identity = AssetDatabase.AssetPathToGUID(GuidedSetupHost.BootPath);
                unsaved = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.MoveGameObjectToScene(new GameObject("Unsaved user work - preserve"), unsaved);
                EditorSceneManager.MarkSceneDirty(unsaved); SceneManager.SetActiveScene(unsaved);
                int scenes = SceneManager.sceneCount;
                Assert.That(GuidedSetupHost.ExistingBootstrapReason(), Does.Contain("separate project-specific integration"));
                Assert.That(File.ReadAllBytes(GuidedSetupHost.BootPath), Is.EqualTo(sceneBytes));
                Assert.That(File.ReadAllBytes(GuidedSetupHost.BootPath + ".meta"), Is.EqualTo(metadata));
                Assert.That(AssetDatabase.AssetPathToGUID(GuidedSetupHost.BootPath), Is.EqualTo(identity));
                Assert.That(EditorBuildSettings.scenes.Length, Is.EqualTo(1));
                Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo(GuidedSetupHost.BootPath));
                Assert.That(EditorBuildSettings.scenes[0].enabled, Is.False);
                Assert.That(SceneManager.sceneCount, Is.EqualTo(scenes));
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(unsaved));
                Assert.That(unsaved.isDirty, Is.True); Assert.That(unsaved.path, Is.Empty);
                EditorSceneManager.MarkSceneDirty(boot);
                Assert.That(GuidedSetupHost.ExistingBootstrapReason(), Does.Contain("unsaved changes"));
            }
            finally
            {
                if (unsaved.IsValid()) EditorSceneManager.CloseScene(unsaved, true);
                if (boot.IsValid()) EditorSceneManager.CloseScene(boot, true);
                EditorBuildSettings.scenes = originalBuild;
                AssetDatabase.DeleteAsset(ownedRoot);
                EditorSceneManager.RestoreSceneManagerSetup(original);
            }
        }
    }
}
