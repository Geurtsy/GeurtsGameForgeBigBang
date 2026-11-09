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
        private static readonly BigBangServicePump Pump = new BigBangServicePump();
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
                    new OperationStore(projectRoot), new GodHandoff(), session, _resolver);
                CompilationEvidence.Changed += Invalidate;
                EditorApplication.playModeStateChanged += PlayStateChanged;
                EditorApplication.update += Update;
                AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
                EditorApplication.quitting += Unsubscribe;
            }
            catch (Exception exception) { InitializationError = "BigBang could not initialize: " + exception.Message; }
        }
        private static void PlayStateChanged(PlayModeStateChange state) => Invalidate();
        private static void Invalidate() => Pump.Invalidate(Controller);
        private static void Update()
        {
            if (EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 0.25;
            Pump.Tick(Controller, EditorApplication.isPlayingOrWillChangePlaymode, SteamAcquisition.Busy,
                () => CompilationEvidence.State, PrerequisiteChecker.BusyReason, SteamAcquisition.Tick, () => Changed?.Invoke());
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

    /// <summary>BigBang's actual polling boundary: passive invalidation is cheap; only owned operations poll authoritative readiness.</summary>
    internal sealed class BigBangServicePump
    {
        private bool _invalidated;
        private COMPILE_STATE _lastCompilation;
        private string _lastBusyReason = "";
        internal void Invalidate(InstallationController controller)
        {
            _invalidated = true;
            controller?.InvalidateLocalEvidence();
        }
        internal void Tick(InstallationController controller, bool playing, bool steamBusy,
            Func<COMPILE_STATE> compilation, Func<string> busyReason, Action steamTick, Action changed)
        {
            string busy = busyReason(); // Native flags/request ownership only; never hashes sources.
            bool localChanged = busy != _lastBusyReason;
            _lastBusyReason = busy;
            if (playing || (!controller.Active && !steamBusy))
            {
                if (_invalidated || localChanged)
                {
                    _invalidated = false; controller.InvalidateLocalEvidence(); changed?.Invoke();
                }
                return;
            }
            if (steamBusy) steamTick();
            COMPILE_STATE current = string.IsNullOrEmpty(busy) ? compilation() : COMPILE_STATE.UNKNOWN;
            localChanged |= current != _lastCompilation; _lastCompilation = current;
            if (_invalidated || localChanged) { _invalidated = false; controller.RefreshLocal(); }
            controller.Tick(); changed?.Invoke();
        }
    }

}
