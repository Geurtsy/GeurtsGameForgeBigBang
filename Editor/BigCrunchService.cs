// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Persists owned removal results and protects the exact settings paths they may select.</summary>
    internal sealed class CrunchStore
    {
        private readonly string _root;
        /// <summary>Binds the removal storage owner to the absolute project directory.</summary>
        /// <param name="root">The absolute owning Unity project directory.</param>
        internal CrunchStore(string root) { _root = Path.GetFullPath(root); }
        internal string ResultPath => Path.Combine(_root, "Library/GeurtsGameForgeBigBang/bigcrunch.json");
        /// <summary>Rejects paths outside the owned project and reparse-point components before access.</summary>
        /// <param name="path">The specific owned project path to validate.</param>
        internal void Validate(string path)
        {
            path = Path.GetFullPath(path);
            if (!path.StartsWith(_root.TrimEnd('/', '\\') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("BigCrunch path is outside the project.");
            for (string current = path; current != null; current = Path.GetDirectoryName(current))
            {
                // Check attributes even for dangling links, which Exists can report as missing.
                try { if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException("BigCrunch refuses a linked project path: " + current); }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
                if (string.Equals(current, _root, StringComparison.OrdinalIgnoreCase)) return;
            }
            throw new IOException("BigCrunch project containment could not be verified.");
        }
        /// <summary>Loads the previous removal result from the owned local store.</summary>
        /// <returns>The prior record or its supported absent-state result.</returns>
        internal CrunchRecord Load()
        {
            Validate(ResultPath);
            if (!File.Exists(ResultPath)) return null;
            if (new FileInfo(ResultPath).Length > 256 * 1024) throw new IOException("BigCrunch record is too large.");
            return JsonUtility.FromJson<CrunchRecord>(File.ReadAllText(ResultPath)) ?? throw new IOException("BigCrunch record is unreadable.");
        }
        /// <summary>Persists the current removal result with a checked temporary file and promotion.</summary>
        /// <param name="record">The installer or removal state maintained by the owning controller.</param>
        internal void Save(CrunchRecord record)
        {
            Validate(ResultPath); Validate(ResultPath + ".tmp");
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath)); Validate(ResultPath);
            File.WriteAllText(ResultPath + ".tmp", JsonUtility.ToJson(record, true), new UTF8Encoding(false));
            Validate(ResultPath); Validate(ResultPath + ".tmp");
            if (File.Exists(ResultPath)) File.Replace(ResultPath + ".tmp", ResultPath, null); else File.Move(ResultPath + ".tmp", ResultPath);
        }
        /// <summary>Resolves the exact allowed settings file for one confirmed Forge package.</summary>
        /// <param name="id">The stable identity of the selected step or package.</param>
        /// <returns>The protected settings file path.</returns>
        internal string SettingsPath(string id)
        {
            if (!CrunchPackage.IsForge(id)) throw new IOException("Invalid Forge package identity.");
            string path = Path.Combine(_root, "ProjectSettings/GeurtsGameForge", id + ".json"); Validate(path);
            if (Directory.Exists(path)) throw new IOException("A directory conflicts with the owned settings file: " + path);
            return path;
        }
        /// <summary>Checks every confirmed target and removes only its owned settings file.</summary>
        /// <param name="ids">The exact reviewed Forge package identities for this request.</param>
        internal void Cleanup(string[] ids)
        {
            foreach (string id in ids) SettingsPath(id);
            foreach (string id in ids) { string path = SettingsPath(id); if (File.Exists(path)) File.Delete(path); }
        }
        /// <summary>Captures the resolved package and local inputs used to detect a stale review.</summary>
        /// <returns>The current package review stamp.</returns>
        internal string Stamp()
        {
            var text = new StringBuilder();
            foreach (string relative in new[] { "Packages/manifest.json", "Packages/packages-lock.json" })
            {
                string path = Path.Combine(_root, relative); Validate(path);
                text.Append(relative).Append('|').Append(File.Exists(path) ? File.ReadAllText(path) : "missing");
            }
            foreach (var package in PackageInfo.GetAllRegisteredPackages().OrderBy(p => p.name, StringComparer.Ordinal))
                text.Append(package.packageId).Append('|').Append(package.version).Append('|').Append(package.source).Append('|').Append(string.Join(",", package.dependencies.Select(d => d.name + "@" + d.version)));
            using (var hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())));
        }
    }
    /// <summary>Owns Unity Package Manager requests and the scoped assembly reload hold for removal.</summary>
    internal sealed class UnityCrunchPackages : ICrunchPackages
    {
        private ListRequest _list;
        private AddAndRemoveRequest _change;
        private readonly CrunchStore _store;
        private bool _locked;
        /// <summary>Retains the owned storage used by the native removal adapter.</summary>
        /// <param name="store">The narrow storage owner for the current operation record.</param>
        internal UnityCrunchPackages(CrunchStore store) { _store = store; }
        /// <summary>Requests Unity's current package inventory when the adapter is idle.</summary>
        public void List() { if (_list != null || _change != null) throw new InvalidOperationException("A BigCrunch request is active."); _list = Client.List(true, true); }
        /// <summary>Dispatches the reviewed dry run or actual package changes and handles reload ownership.</summary>
        /// <param name="ids">The exact reviewed Forge package identities for this request.</param>
        /// <param name="retainedPins">Exact versions of non-Forge packages to preserve through Unity’s operation.</param>
        /// <param name="dryRun">Whether Unity should only return its proposed package changes.</param>
        public void Change(string[] ids, string[] retainedPins, bool dryRun)
        {
            if (_list != null || _change != null) throw new InvalidOperationException("A BigCrunch request is active.");
            foreach (string id in ids) _store.SettingsPath(id);
            if (!dryRun) { EditorApplication.LockReloadAssemblies(); _locked = true; }
            _change = Client.AddAndRemove(retainedPins, ids, dryRun);
        }
        /// <summary>Polls the active native request for its terminal inventory or error.</summary>
        /// <param name="result">Receives the completed package result, or null while pending.</param>
        /// <returns>True when the request completed and supplied a result.</returns>
        public bool Poll(out CrunchResult result)
        {
            result = null;
            if (_list != null && _list.IsCompleted)
            {
                result = Result(_list.Status, _list.Error?.message, _list.Status == StatusCode.Success ? _list.Result : null); _list = null; return true;
            }
            if (_change != null && _change.IsCompleted)
            {
                result = Result(_change.Status, _change.Error?.message, _change.Status == StatusCode.Success ? _change.Result : null); _change = null; return true;
            }
            return false;
        }
        /// <summary>Translates Unity status and package data into a removal result.</summary>
        /// <param name="status">The status code from Unity Package Manager.</param>
        /// <param name="error">The actionable failure from the owned operation.</param>
        /// <param name="packages">The native package port or fixture recording its requests.</param>
        /// <returns>The local success, error and resolved dependency data.</returns>
        private static CrunchResult Result(StatusCode status, string error, PackageCollection packages) => new CrunchResult
        {
            Success = status == StatusCode.Success, Error = error,
            Packages = packages?.Select(p => new CrunchPackage { Id = p.name, Version = p.version, Identity = p.packageId, Source = p.source.ToString(), Dependencies = p.dependencies.Select(d => d.name).ToArray() }).ToArray()
        };
        /// <summary>Releases a held assembly reload lock after the operation is recorded.</summary>
        public void Release() { if (_locked) { _locked = false; EditorApplication.UnlockReloadAssemblies(); } }
    }
    /// <summary>One background BigCrunch owner; it never starts work on Editor startup or window restoration.</summary>
    [InitializeOnLoad] internal static class BigCrunchService
    {
        private static readonly UnityCrunchPackages _packages;
        private static double _started;
        internal static readonly BigCrunchController Controller;
        internal static readonly string Error;
        internal static event Action Changed;
        internal static bool Active => Controller?.Active == true;
        /// <summary>Initializes the local removal owner and subscribes to Editor lifecycle callbacks.</summary>
        static BigCrunchService()
        {
            try
            {
                var store = new CrunchStore(Path.GetDirectoryName(Application.dataPath)); _packages = new UnityCrunchPackages(store);
                Controller = new BigCrunchController(_packages, BusyReason, store.Stamp, store.Save, store.Cleanup, store.Load());
                EditorApplication.update += Tick; EditorApplication.quitting += Release; AssemblyReloadEvents.beforeAssemblyReload += Release;
            }
            catch (Exception error) { Error = "BigCrunch unavailable: " + error.Message; }
        }
        /// <summary>Reports the current host activity preventing review or removal.</summary>
        /// <returns>The blocking reason or an empty string while available.</returns>
        internal static string BusyReason()
        {
            string busy = PrerequisiteChecker.BusyReason(); if (!string.IsNullOrEmpty(busy)) return busy;
            if (BigBangService.Controller?.Active == true || SteamAcquisition.Busy) return "Wait for BigBang or Steam package work to finish.";
            try
            {
                var type = TypeCache.GetTypesDerivedFrom<ScriptableObject>().FirstOrDefault(t => t.FullName == "Geurts.GameForge.God.Editor.PackageOperations");
                var assembly = type?.Assembly;
                var owner = type?.GetProperty("instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
                if (owner != null && (bool)type.GetProperty("Busy").GetValue(owner)) return "Wait for God's package operation to finish.";
                var foundation = assembly?.GetType("Geurts.GameForge.God.Editor.CommandmentsIntegration");
                if (foundation?.GetProperty("IsBusy")?.GetValue(null) is bool active && active) return "Wait for Commandments work to finish.";
            }
            catch (Exception error) { return "Could not verify God's operation state: " + error.Message; }
            return "";
        }
        /// <summary>Advances only the active removal request and safely handles its bounded wait.</summary>
        private static void Tick()
        {
            if (!Active) { _started = 0; return; }
            if (_started == 0) _started = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - _started > 600)
            {
                Controller.Record.stage = CRUNCH_STAGE.UNKNOWN; Controller.Record.message = "Unity request timed out; its outcome is unknown. Inspect Package Manager and the saved BigCrunch record. Do not assume removal was cancelled.";
                try { new CrunchStore(Path.GetDirectoryName(Application.dataPath)).Save(Controller.Record); }
                catch (Exception error) { Controller.Record.message += " Result could not be saved: " + error.Message; }
                finally { _packages.Release(); }
            }
            else Controller.Tick();
            Changed?.Invoke();
        }
        /// <summary>Releases owned reload resources and withdraws Editor callbacks.</summary>
        private static void Release() { _packages?.Release(); EditorApplication.update -= Tick; EditorApplication.quitting -= Release; AssemblyReloadEvents.beforeAssemblyReload -= Release; }
    }
}
