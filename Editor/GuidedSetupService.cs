// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>One project-scoped guided operation that survives window closure and same-session script reload.</summary>
    [InitializeOnLoad]
    internal static class GuidedSetupService
    {
        private static readonly GuidedSetupHost _host;
        private static GitReleaseResolver _resolver;
        private static bool _existingGame, _documentation, _scenes, _screenCapture;
        private static double _nextPoll;
        private static string _lastBusy;
        internal static GuidedSetupController Controller { get; }
        internal static string Error { get; private set; }
        internal static bool Reviewing => _resolver?.Busy == true;
        internal static bool OwnsOperation => Reviewing || Controller?.OwnsOperation == true || _host?.NativeBusy == true || _host?.SceneBusy == true;
        internal static event Action Changed;

        /// <summary>Restores local state without starting a new launch's setup or a remote lookup.</summary>
        static GuidedSetupService()
        {
            try
            {
                _host = new GuidedSetupHost(Path.GetDirectoryName(Application.dataPath));
                string session = SessionState.GetString("Geurts.GameForge.BigBang.Session", "");
                if (string.IsNullOrEmpty(session)) { session = Guid.NewGuid().ToString("N"); SessionState.SetString("Geurts.GameForge.BigBang.Session", session); }
                Controller = new GuidedSetupController(_host.Load(), _host, _host.Save, session);
                CompilationEvidence.Changed += Invalidate;
                UnityEditor.PackageManager.Events.registeredPackages += PackagesChanged;
                EditorApplication.projectChanged += Invalidate;
                EditorApplication.update += Tick;
                AssemblyReloadEvents.beforeAssemblyReload += Release;
                EditorApplication.quitting += Release;
            }
            catch (Exception error) { Error = "Guided setup is unavailable: " + error.Message; }
        }

        /// <summary>Starts explicit read-only release/project inspection for a concrete review.</summary>
        internal static void Start(bool existingGame, bool documentation, bool scenes, bool screenCapture)
        {
            if (OwnsOperation) throw new InvalidOperationException("Finish or stop the active guided operation first.");
            if (BigBangService.Controller?.Active == true || BigCrunchService.Active || SteamAcquisition.Busy || !string.IsNullOrEmpty(_host.BusyReason))
                throw new InvalidOperationException("Wait for the current Unity or Forge operation to finish.");
            Error = null; _existingGame = existingGame; _documentation = documentation; _scenes = scenes; _screenCapture = screenCapture;
            _resolver?.Dispose(); _resolver = new GitReleaseResolver(BigBangService.Target, Path.GetDirectoryName(Application.dataPath));
            InstalledGod installed = new UnityPackageAdapter().ReadLocal();
            if (installed == null) _resolver.Begin(); else _resolver.BeginInstalled(installed);
            Changed?.Invoke();
        }

        /// <summary>Stops pending review or future approved steps without claiming native cancellation.</summary>
        internal static void Stop()
        {
            if (Reviewing) { _resolver.Cancel(); _resolver.Dispose(); _resolver = null; }
            Controller?.Stop(); Changed?.Invoke();
        }

        /// <summary>Invalidates readiness in response to actual compilation or project events.</summary>
        private static void Invalidate() => _host?.Invalidate();

        /// <summary>Invalidates resolved package evidence after Unity reports a changed graph.</summary>
        private static void PackagesChanged(PackageRegistrationEventArgs arguments) => Invalidate();

        /// <summary>Polls only while an owned operation is active, at a bounded Editor frequency.</summary>
        private static void Tick()
        {
            if (!OwnsOperation || EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 0.25;
            try
            {
                string busy = _host.BusyReason;
                if (busy != _lastBusy) { _lastBusy = busy; _host.Invalidate(); }
                if (_resolver != null && _resolver.Poll(out ReleaseResult result))
                {
                    _resolver.Dispose(); _resolver = null;
                    if (result.Target == null || !string.IsNullOrEmpty(result.Error)) throw new InvalidOperationException(result.Error ?? "God release verification failed.");
                    Controller.Review(_host.CreatePlan(result.Target, _existingGame, _documentation, _scenes, _screenCapture));
                }
                Controller.Tick(); Changed?.Invoke();
            }
            catch (Exception error)
            {
                Error = error.GetBaseException().Message;
                try { Controller?.Stop(); }
                catch (Exception storage) { Error += " Setup remains blocked: " + storage.GetBaseException().Message; }
                Changed?.Invoke();
            }
        }

        /// <summary>Releases owned listeners, Git work and reload locks without deleting saved intent.</summary>
        private static void Release()
        {
            _resolver?.Dispose(); _host?.Dispose();
            CompilationEvidence.Changed -= Invalidate;
            UnityEditor.PackageManager.Events.registeredPackages -= PackagesChanged;
            EditorApplication.projectChanged -= Invalidate;
            EditorApplication.update -= Tick;
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
            EditorApplication.quitting -= Release;
        }
    }
}
