// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Editor
{
    internal enum STEAM_ACQUISITION_STAGE { IDLE, ADDING, CHECKING, VALIDATING, READY, FAILED, UNKNOWN }
    /// <summary>Retains the exact Steam prerequisite acquisition stage and native compilation evidence.</summary>
    [Serializable] internal sealed class SteamAcquisitionRecord
    {
        public int schemaVersion = 1, compilationSerial;
        public string source = SteamPrerequisite.Source, message = "No Steamworks.NET acquisition requested.";
        public STEAM_ACQUISITION_STAGE stage;
        public bool dispatched, completed;
    }
    /// <summary>Carries local wrapper provenance, conflicts and managed compatibility evidence.</summary>
    internal sealed class SteamAcquisitionState
    {
        internal bool Present, Conflicts, Compatible;
        internal string Detail;
        internal COMPILE_STATE Compilation;
        internal int Serial;
    }
    /// <summary>One recoverable wrapper acquisition; injected dispatch/inspection keeps decision tests native-free.</summary>
    internal sealed class SteamAcquisitionController
    {
        private readonly Func<SteamAcquisitionState> _inspect;
        private readonly Action<bool> _dispatch;
        private readonly Action<SteamAcquisitionRecord> _save;
        private bool _nativeRequest, _listing;
        private string _storageError;
        internal SteamAcquisitionRecord Record { get; }
        internal bool Busy => _nativeRequest || Record.stage == STEAM_ACQUISITION_STAGE.VALIDATING;
        /// <summary>Retains the Steam wrapper controller's observation, dispatch and persistence ports.</summary>
        /// <param name="record">The installer or removal state maintained by the owning controller.</param>
        /// <param name="inspect">The callback reading the current local wrapper state.</param>
        /// <param name="dispatch">The callback that starts the requested native list or add operation.</param>
        /// <param name="save">The callback persisting the retained operation state.</param>
        internal SteamAcquisitionController(SteamAcquisitionRecord record, Func<SteamAcquisitionState> inspect, Action<bool> dispatch, Action<SteamAcquisitionRecord> save)
        {
            Record = record ?? new SteamAcquisitionRecord(); _inspect = inspect; _dispatch = dispatch; _save = save;
            if (Record.schemaVersion != 1 || Record.source != SteamPrerequisite.Source || !Enum.IsDefined(typeof(STEAM_ACQUISITION_STAGE), Record.stage))
                throw new InvalidDataException("Unsupported Steam acquisition record. Inspect Library/GeurtsGameForgeBigBang/steam_operation.json.");
            if (Record.stage == STEAM_ACQUISITION_STAGE.ADDING || Record.stage == STEAM_ACQUISITION_STAGE.CHECKING || Record.stage == STEAM_ACQUISITION_STAGE.VALIDATING)
                Set(STEAM_ACQUISITION_STAGE.UNKNOWN, "Acquisition interrupted by reload. Use Check Steamworks.NET to reconcile; no request is automatically repeated.");
        }
        /// <summary>Reports why the explicit wrapper acquisition action is currently unavailable.</summary>
        /// <param name="externalBusy">The host activity that currently blocks the requested action.</param>
        /// <returns>The actionable reason or an empty string after admission.</returns>
        internal string AddReason(string externalBusy)
        {
            if (Busy) return "Wait for the owned Steamworks.NET request, or stop undispatched validation.";
            if (_storageError != null) return _storageError;
            if (!string.IsNullOrEmpty(externalBusy)) return externalBusy;
            if (Record.stage == STEAM_ACQUISITION_STAGE.UNKNOWN || Record.stage == STEAM_ACQUISITION_STAGE.FAILED && Record.dispatched)
                return "Check Steamworks.NET before retrying an unknown or failed outcome.";
            var state = _inspect();
            return state.Present ? "An installation already exists. Check it; reconcile differing sources manually through Package Manager." :
                state.Conflicts ? state.Detail ?? "A conflicting Steam integration is present. Reconcile it manually before adding another SDK." : "";
        }
        /// <summary>Freezes and persists the explicit wrapper acquisition before dispatching native work.</summary>
        /// <param name="externalBusy">The host activity that currently blocks the requested action.</param>
        internal void Add(string externalBusy)
        {
            string reason = AddReason(externalBusy); if (reason.Length > 0) { Record.message = reason; return; }
            var state = _inspect(); // Revalidate immediately before dispatch.
            if (state.Present || state.Conflicts) { Record.message = state.Detail; return; }
            Record.dispatched = true; Record.completed = false; Record.compilationSerial = state.Serial;
            Set(STEAM_ACQUISITION_STAGE.ADDING, "Adding the displayed immutable Steamworks.NET Git source. Unity supplies no numeric progress.");
            try { _dispatch(false); _nativeRequest = true; _listing = false; }
            catch (Exception error) { Set(STEAM_ACQUISITION_STAGE.UNKNOWN, "Dispatch outcome unknown: " + error.Message + ". Check before retrying."); }
        }
        /// <summary>Starts a fresh local Steam prerequisite verification when the host is available.</summary>
        /// <param name="externalBusy">The host activity that currently blocks the requested action.</param>
        internal void Check(string externalBusy)
        {
            if (Busy || !string.IsNullOrEmpty(externalBusy)) return;
            Set(STEAM_ACQUISITION_STAGE.CHECKING, "Checking local registered package inventory; no remote request or native Steam call.");
            try { _dispatch(true); _nativeRequest = true; _listing = true; }
            catch (Exception error) { Set(STEAM_ACQUISITION_STAGE.UNKNOWN, error.Message); }
        }
        /// <summary>Consumes the owned Unity request result and begins post-resolution validation when appropriate.</summary>
        /// <param name="success">Whether Unity reported success for the completed package operation.</param>
        /// <param name="error">The actionable failure from the owned operation.</param>
        internal void Complete(bool success, string error)
        {
            if (!_nativeRequest) return;
            _nativeRequest = false;
            if (!success) { Set(STEAM_ACQUISITION_STAGE.FAILED, "Package request failed: " + error + ". Check Steamworks.NET before another acquisition."); return; }
            Record.completed = true;
            if (_listing) { _listing = false; Reconcile(true); }
            else { Set(STEAM_ACQUISITION_STAGE.VALIDATING, "Package added; verifying source, current APIs, x64 plugin settings and fresh compilation."); Reconcile(false); }
        }
        /// <summary>Advances outstanding local wrapper validation without dispatching another request.</summary>
        internal void Tick() { if (Record.stage == STEAM_ACQUISITION_STAGE.VALIDATING && !_nativeRequest) Reconcile(false); }
        /// <summary>Stops only validation that Unity has yet to dispatch.</summary>
        internal void Cancel()
        {
            if (_nativeRequest) { Record.message = "Unity's dispatched request continues; cancellation cannot undo it."; return; }
            Set(STEAM_ACQUISITION_STAGE.UNKNOWN, "Validation stopped. Packages are preserved; check before continuing.");
        }
        /// <summary>Reconciles local wrapper identity and fresh compilation before reporting readiness.</summary>
        /// <param name="explicitCheck">Whether the observation came from the user’s explicit prerequisite check.</param>
        private void Reconcile(bool explicitCheck)
        {
            var state = _inspect();
            if (!state.Present)
            {
                if (!explicitCheck) { Set(STEAM_ACQUISITION_STAGE.UNKNOWN, "UPM reported success, but no registered wrapper was found. Check Steamworks.NET before any retry."); return; }
                Record.dispatched = false;
                Set(STEAM_ACQUISITION_STAGE.IDLE, state.Detail ?? "Steamworks.NET is not installed; explicit Add is available."); return;
            }
            if (state.Compilation == COMPILE_STATE.FAILED) { Set(STEAM_ACQUISITION_STAGE.FAILED, "Resolve compilation errors, then check Steamworks.NET. " + state.Detail); return; }
            bool fresh = explicitCheck || state.Serial > Record.compilationSerial;
            if (state.Compatible && state.Compilation == COMPILE_STATE.SUCCEEDED && fresh)
                Set(STEAM_ACQUISITION_STAGE.READY, "Prerequisite ready locally. " + state.Detail);
            else if (state.Compilation == COMPILE_STATE.RUNNING || !fresh)
                Set(STEAM_ACQUISITION_STAGE.VALIDATING, "Waiting for fresh successful compilation. " + state.Detail);
            else Set(STEAM_ACQUISITION_STAGE.UNKNOWN, "Local readiness is not verified. Check prerequisites to request readiness compilation, then check Steamworks.NET. " + state.Detail);
        }
        /// <summary>Persists a material transition in the wrapper operation stage or explanation.</summary>
        /// <param name="stage">The current operation stage.</param>
        /// <param name="message">The current operation explanation for the user.</param>
        private void Set(STEAM_ACQUISITION_STAGE stage, string message)
        {
            if (Record.stage == stage && Record.message == message) return;
            Record.stage = stage; Record.message = message;
            try { _save(Record); _storageError = null; }
            catch (Exception error) { _storageError = "Steam acquisition state could not be saved: " + error.Message; throw; }
        }
    }

    /// <summary>BigBang-owned supported UPM adapter. All windows share this one request owner.</summary>
    internal static class SteamAcquisition
    {
        private static AddRequest _add;
        private static ListRequest _list;
        private static SteamAcquisitionController _controller;
        private static string _error;
        internal static bool Busy => _add != null || _list != null || (_controller?.Busy ?? false);
        internal static string Message => _error ?? _controller?.Record.message ?? "Steamworks.NET acquisition has not been requested.";
        private static string StatePath => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library/GeurtsGameForgeBigBang/steam_operation.json");
        /// <summary>Loads or initializes the retained explicit Steam prerequisite operation owner.</summary>
        private static void Ensure()
        {
            if (_controller != null || _error != null) return;
            try
            {
                ValidatePath();
                if (File.Exists(StatePath) && new FileInfo(StatePath).Length > 65536) throw new IOException("Steam acquisition record is too large.");
                var record = File.Exists(StatePath) ? JsonUtility.FromJson<SteamAcquisitionRecord>(File.ReadAllText(StatePath)) : null;
                _controller = new SteamAcquisitionController(record, Inspect, Dispatch, Save);
            }
            catch (Exception error) { _error = "Steam acquisition unavailable: " + error.Message; }
        }
        /// <summary>Rejects path indirection before reading or writing the local operation record.</summary>
        private static void ValidatePath()
        {
            for (string path = StatePath; path != null; path = Path.GetDirectoryName(path))
                if ((File.Exists(path) || Directory.Exists(path)) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Steam acquisition storage refuses links: " + path);
        }
        /// <summary>Persists the scoped wrapper operation data for reload recovery.</summary>
        /// <param name="record">The installer or removal state maintained by the owning controller.</param>
        private static void Save(SteamAcquisitionRecord record)
        {
            ValidatePath(); Directory.CreateDirectory(Path.GetDirectoryName(StatePath));
            string temp = StatePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(record, true), new System.Text.UTF8Encoding(false)); ValidatePath();
                if (File.Exists(StatePath)) File.Replace(temp, StatePath, null); else File.Move(temp, StatePath);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        /// <summary>Inspects installed wrapper provenance and current compilation without starting native Steam.</summary>
        /// <returns>The local wrapper prerequisite state.</returns>
        private static SteamAcquisitionState Inspect()
        {
            var paths = AssetDatabase.GetAllAssetPaths();
            bool present = PackageInfo.GetAllRegisteredPackages().Any(item => item.name == SteamPrerequisite.Id);
            bool compatible = SteamPrerequisite.Inspect(paths, CompilationPipeline.GetAssemblies(AssembliesType.Editor), out string detail);
            string root = Path.GetDirectoryName(Application.dataPath);
            bool conflicts = !present && (File.Exists(Path.Combine(root, "steam_api64.dll")) || File.Exists(Path.Combine(root, "steam_api.dll")) || paths.Any(path => Path.GetFileName(path).Equals("steam_api64.dll", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(path) == "SteamManager.cs" || path.StartsWith("Assets/", StringComparison.Ordinal) && Path.GetFileName(path) == "Steam.cs"));
            return new SteamAcquisitionState { Present = present, Compatible = compatible, Conflicts = conflicts,
                Detail = conflicts ? "Review the existing legacy Steam import manually before adding another SDK." : detail,
                Compilation = CompilationEvidence.State, Serial = CompilationEvidence.Record.serial };
        }
        /// <summary>Reports the earliest host activity that blocks explicit wrapper work.</summary>
        /// <returns>The blocking reason or an empty string while available.</returns>
        private static string ExternalBusy()
        {
            if (BigCrunchService.Active) return "Wait for BigCrunch's package request to finish.";
            if (BigBangService.Controller?.Active == true) return "Wait for the God installation/check to finish.";
            if (NativeAcquisition.ImportPending || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
                return "Wait for Unity to finish imports, compilation, builds and Play Mode.";
            return "";
        }
        internal static string AddReason { get { Ensure(); return _error ?? _controller.AddReason(ExternalBusy()); } }
        /// <summary>Invokes the owned explicit Steamworks.NET acquisition action after fresh admission.</summary>
        internal static void Add() { Ensure(); if (_error == null) _controller.Add(ExternalBusy()); }
        /// <summary>Invokes an explicit local wrapper verification after fresh admission.</summary>
        internal static void Check() { Ensure(); if (_error == null) _controller.Check(ExternalBusy()); }
        /// <summary>Requests cancellation through the owning wrapper controller.</summary>
        internal static void Cancel() { Ensure(); if (_error == null) _controller.Cancel(); }
        /// <summary>Dispatches the requested Unity list or add operation if this adapter is idle.</summary>
        /// <param name="list">Whether to list installed packages instead of adding a wrapper.</param>
        private static void Dispatch(bool list)
        {
            if (_add != null || _list != null) throw new InvalidOperationException("Another wrapper package request is active.");
            if (list) _list = Client.List(true, true); else _add = Client.Add(SteamPrerequisite.Source);
        }
        /// <summary>Polls the wrapper request and resumes validation only when the host can continue.</summary>
        internal static void Tick()
        {
            // Keep the dispatched native request owned; defer admission until the host can perform setup.
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
            if (_controller == null) return;
            try
            {
                if (_add?.IsCompleted == true) { var request = _add; _add = null; _controller.Complete(request.Status == StatusCode.Success, request.Error?.message); }
                if (_list?.IsCompleted == true) { var request = _list; _list = null; _controller.Complete(request.Status == StatusCode.Success, request.Error?.message); }
                _controller.Tick();
            }
            catch (Exception error) { _error = "Steam acquisition failed: " + error.Message + ". Inspect the saved operation and package inventory."; }
        }
    }
}
