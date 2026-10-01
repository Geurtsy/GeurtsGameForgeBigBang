// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    [Serializable]
    internal sealed class CompilationRecord
    {
        public int serial, revision, completedRevision, assemblies;
        public bool running, failed, awaitingReload, requested;
        public string errors;
    }

    /// <summary>Session-only compilation evidence. Startup never assumes that stale loaded assemblies are healthy.</summary>
    [InitializeOnLoad]
    internal static class CompilationEvidence
    {
        private const string Key = "Geurts.GameForge.BigBang.Compilation";
        private static CompilationRecord _record;
        internal static event Action Changed;
        internal static CompilationRecord Record => _record;

        static CompilationEvidence()
        {
            _record = JsonUtility.FromJson<CompilationRecord>(SessionState.GetString(Key, "{}")) ?? new CompilationRecord();
            // This constructor executes in the newly loaded domain, after a successful tracked compile.
            if (_record.awaitingReload && !_record.failed) { _record.awaitingReload = false; Save(); }
            CompilationPipeline.compilationStarted += Started;
            CompilationPipeline.assemblyCompilationFinished += AssemblyFinished;
            CompilationPipeline.compilationFinished += Finished;
            AssetDatabase.importPackageStarted += ImportStarted;
            AssetDatabase.importPackageCompleted += ImportEnded;
            AssetDatabase.importPackageCancelled += ImportEnded;
            AssetDatabase.importPackageFailed += ImportFailed;
        }

        internal static void Invalidate()
        { _record.revision++; Save(); Changed?.Invoke(); }
        private static void ImportStarted(string package) { Invalidate(); }
        private static void ImportEnded(string package) { Invalidate(); }
        private static void ImportFailed(string package, string error) { Invalidate(); }
        private static void Started(object context)
        {
            _record.running = true; _record.failed = false; _record.errors = "";
            _record.assemblies = 0; _record.awaitingReload = false; Save(); Changed?.Invoke();
        }
        private static void AssemblyFinished(string assemblyPath, CompilerMessage[] messages)
        {
            _record.assemblies++;
            foreach (var message in messages)
            {
                bool obsoleteForge = message.type == CompilerMessageType.Warning &&
                    (message.message.Contains("CS0618") || message.message.Contains("CS0612")) &&
                    (message.file.Contains("com.geurts.gameforge.bigbang") || message.file.Contains("com.geurts.gameforge.god"));
                if (message.type != CompilerMessageType.Error && !obsoleteForge) continue;
                _record.failed = true;
                if ((_record.errors ?? "").Length < 12000)
                    _record.errors += message.file + ":" + message.line + " " + message.message + "\n";
            }
            Save();
        }
        private static void Finished(object context)
        {
            _record.running = false; _record.requested = false; _record.serial++;
            _record.completedRevision = _record.revision;
            _record.awaitingReload = !_record.failed && _record.assemblies > 0;
            Save(); Changed?.Invoke();
        }
        internal static COMPILE_STATE State
        {
            get
            {
                if (_record.running || EditorApplication.isCompiling) return COMPILE_STATE.RUNNING;
                if (_record.failed || EditorUtility.scriptCompilationFailed) return COMPILE_STATE.FAILED;
                if (_record.serial == 0 || _record.assemblies == 0 || _record.awaitingReload ||
                    _record.completedRevision != _record.revision) return COMPILE_STATE.UNKNOWN;
                return COMPILE_STATE.SUCCEEDED;
            }
        }
        internal static void Request()
        {
            if (_record.requested || EditorApplication.isCompiling) return;
            _record.requested = true; Save();
            CompilationPipeline.RequestScriptCompilation(RequestScriptCompilationOptions.CleanBuildCache);
        }
        private static void Save() => SessionState.SetString(Key, JsonUtility.ToJson(_record));
    }

    internal sealed class CompilationInputWatcher : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] previous)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(previous).Any(Relevant)) CompilationEvidence.Invalidate();
        }
        private static bool Relevant(string path)
        {
            string extension = Path.GetExtension(path);
            return extension == ".cs" || extension == ".dll" || extension == ".asmdef" || extension == ".asmref" ||
                extension == ".rsp" || path == "Packages/manifest.json" || path == "Packages/packages-lock.json";
        }
    }
}
