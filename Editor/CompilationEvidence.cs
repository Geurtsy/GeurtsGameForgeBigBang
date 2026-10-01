// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    [Serializable]
    internal sealed class CompilationRecord
    {
        public int serial, revision, completedRevision, assemblies, compiledAssemblies;
        public bool running, failed, awaitingReload, requested, pendingInputs;
        public string errors, inputHash;
    }

    /// <summary>Session-only compilation evidence. Startup never assumes that stale loaded assemblies are healthy.</summary>
    [InitializeOnLoad]
    internal static class CompilationEvidence
    {
        private const string Key = "Geurts.GameForge.BigBang.Compilation";
        private static CompilationRecord _record;
        private static object _context;
        private static bool _tracking;
        internal static event Action Changed;
        internal static CompilationRecord Record => _record;

        static CompilationEvidence()
        {
            _record = JsonUtility.FromJson<CompilationRecord>(SessionState.GetString(Key, "{}")) ?? new CompilationRecord();
            RecoverReload();
            CompilationPipeline.compilationStarted += Started;
            CompilationPipeline.assemblyCompilationFinished += AssemblyFinished;
            CompilationPipeline.assemblyCompilationNotRequired += AssemblyNotRequired;
            CompilationPipeline.compilationFinished += Finished;
            AssetDatabase.importPackageStarted += ImportStarted;
            AssetDatabase.importPackageCompleted += ImportEnded;
            AssetDatabase.importPackageCancelled += ImportEnded;
            AssetDatabase.importPackageFailed += ImportFailed;
        }

        private static void RecoverReload()
        {
            // A running cycle belongs to the old domain. Without its finish callback, keep evidence Unknown.
            if (_record.running)
            {
                _record.running = false; _record.awaitingReload = false; _record.inputHash = "";
                _record.revision++;
            }
            else if (_record.awaitingReload && !_record.failed) _record.awaitingReload = false;
            _record.requested = false; _context = null; _tracking = false; Save();
        }

        internal static void Invalidate()
        { _record.revision++; Save(); Changed?.Invoke(); }
        internal static void InputsImported()
        {
            // Reload/import callbacks can report unchanged inputs after a successful cached compilation.
            // Only identical bytes from that observed cycle retain evidence; any input change invalidates it.
            if (_record.pendingInputs) return;
            _record.pendingInputs = true; Save(); Changed?.Invoke();
        }
        private static void ImportStarted(string package) { Invalidate(); }
        private static void ImportEnded(string package) { Invalidate(); }
        private static void ImportFailed(string package, string error) { Invalidate(); }
        private static void Started(object context)
        {
            _context = context; _tracking = true;
            _record.running = true; _record.failed = false; _record.errors = "";
            _record.inputHash = InputHash();
            _record.assemblies = 0; _record.compiledAssemblies = 0; _record.awaitingReload = false; Save(); Changed?.Invoke();
        }
        private static void AssemblyFinished(string assemblyPath, CompilerMessage[] messages)
        {
            _record.assemblies++; _record.compiledAssemblies++;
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
        private static void AssemblyNotRequired(string assemblyPath)
        {
            // Unity's supported event confirms that this assembly participates using a valid cached result.
            if (!_record.running) return;
            _record.assemblies++; Save();
        }
        private static void Finished(object context)
        {
            // Unity can provide separately boxed values for the same compilation context.
            bool matched = _tracking && Equals(_context, context);
            _context = null; _tracking = false;
            _record.running = false; _record.requested = false; _record.serial++;
            if (!matched)
            {
                _record.awaitingReload = false; _record.inputHash = ""; Invalidate(); return;
            }
            if (_record.inputHash != InputHash()) _record.inputHash = "";
            _record.completedRevision = _record.revision;
            // Cached-only cycles leave loaded assemblies unchanged, so Unity need not reload the domain.
            // A finished assembly callback still requires reload, even if compilation produced identical bytes.
            _record.awaitingReload = !_record.failed && _record.compiledAssemblies > 0;
            Save(); Changed?.Invoke();
        }
        internal static COMPILE_STATE State
        {
            get
            {
                if (_record.running || EditorApplication.isCompiling) return COMPILE_STATE.RUNNING;
                if (_record.failed || EditorUtility.scriptCompilationFailed) return COMPILE_STATE.FAILED;
                if (_record.pendingInputs)
                {
                    if (EditorApplication.isUpdating) return COMPILE_STATE.UNKNOWN;
                    _record.pendingInputs = false;
                    if (string.IsNullOrEmpty(_record.inputHash) || _record.inputHash != InputHash()) Invalidate();
                    else Save();
                }
                if (_record.serial == 0 || _record.assemblies == 0 || string.IsNullOrEmpty(_record.inputHash) || _record.awaitingReload ||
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
        private static string InputHash()
        {
            try
            {
                var paths = AssetDatabase.GetAllAssetPaths().Where(CompilationInputWatcher.Relevant)
                    .Concat(CompilationPipeline.GetAssemblies(AssembliesType.Editor).SelectMany(item => item.sourceFiles))
                    .Concat(new[] { "Packages/manifest.json", "Packages/packages-lock.json" })
                    .Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
                var inputs = new StringBuilder();
                using (var sha = SHA256.Create())
                {
                    foreach (string path in paths)
                        inputs.Append(path).Append('|').Append(File.Exists(path) ? Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path))) : "absent").Append('\n');
                    return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(inputs.ToString())));
                }
            }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }
    }

    internal sealed class CompilationInputWatcher : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] previous)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(previous).Any(Relevant)) CompilationEvidence.InputsImported();
        }
        internal static bool Relevant(string path)
        {
            string extension = Path.GetExtension(path);
            return extension == ".cs" || extension == ".dll" || extension == ".asmdef" || extension == ".asmref" ||
                extension == ".rsp" || path == "Packages/manifest.json" || path == "Packages/packages-lock.json";
        }
    }
}
