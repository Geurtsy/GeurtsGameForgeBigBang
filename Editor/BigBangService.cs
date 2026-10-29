// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>One controller for every BigBang window, retained independently of window lifetime.</summary>
    [InitializeOnLoad]
    internal static class BigBangService
    {
        private static double _nextPoll;
        private static bool _invalidated;
        private static COMPILE_STATE _lastCompilation;
        private static string _lastBusyReason;
        private static IReleaseResolver _resolver;
        internal static readonly InstallationController Controller;
        internal static readonly InstallationTarget Target;
        internal static readonly string InitializationError;
        internal static event Action Changed;
        static BigBangService()
        {
            try
            {
                string path = "Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json";
                Target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText(path)); Target.Validate();
                string session = SessionState.GetString("Geurts.GameForge.BigBang.Session", "");
                if (string.IsNullOrEmpty(session)) { session = Guid.NewGuid().ToString("N"); SessionState.SetString("Geurts.GameForge.BigBang.Session", session); }
                string projectRoot = Path.GetDirectoryName(Application.dataPath);
                _resolver = new GitReleaseResolver(Target, projectRoot);
                Controller = new InstallationController(Target, new UnityPackageAdapter(), new PrerequisiteChecker(),
                    new OperationStore(projectRoot), new GodHandoff(), session, _resolver,
                    () => GuidedSetupService.OwnsOperation ? "Finish or stop guided setup before an individual action." : null);
                _invalidated = true;
                CompilationEvidence.Changed += Invalidate;
                EditorApplication.playModeStateChanged += PlayStateChanged;
                EditorApplication.update += Update;
                AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
                EditorApplication.quitting += Unsubscribe;
            }
            catch (Exception exception) { InitializationError = "BigBang could not initialize: " + exception.Message; }
        }
        private static void PlayStateChanged(PlayModeStateChange state) => Invalidate();
        private static void Invalidate() { _invalidated = true; }
        private static void Update()
        {
            if (EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 0.25;
            SteamAcquisition.Tick();
            // Finish callbacks can occur while Unity still reports busy. Observe the later idle transition locally.
            COMPILE_STATE compilation = CompilationEvidence.State;
            string busy = PrerequisiteChecker.BusyReason();
            bool localChanged = compilation != _lastCompilation || busy != _lastBusyReason;
            _lastCompilation = compilation; _lastBusyReason = busy;
            if (!Controller.Active && !_invalidated && !localChanged) return;
            if (_invalidated || localChanged) { _invalidated = false; Controller.RefreshLocal(); }
            Controller.Tick(); Changed?.Invoke();
        }
        private static void Unsubscribe()
        {
            _resolver?.Dispose();
            CompilationEvidence.Changed -= Invalidate;
            EditorApplication.playModeStateChanged -= PlayStateChanged;
            EditorApplication.update -= Update;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
            EditorApplication.quitting -= Unsubscribe;
        }
    }
}
