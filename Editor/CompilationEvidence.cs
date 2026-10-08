// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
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
        public string errors, inputHash, inputError;
    }

    /// <summary>Session-only compilation evidence. Startup never assumes that stale loaded assemblies are healthy.</summary>
    [InitializeOnLoad]
    internal static class CompilationEvidence
    {
        private const string Key = "Geurts.GameForge.BigBang.Compilation";
        private static CompilationRecord _record;
        private static object _context;
        private static string[] _cyclePaths;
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
            _record.running = true; _record.failed = false; _record.errors = ""; _record.inputError = "";
            _cyclePaths = CompilationInputs().ToArray();
            _record.inputHash = FingerprintInputs(_cyclePaths);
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
            // Finishing compilation can hold native graph/import locks. Rehash the captured paths only here;
            // reconcile the current graph after Unity reports idle, including across the following reload.
            if (_cyclePaths == null || _record.inputHash != FingerprintInputs(_cyclePaths)) _record.inputHash = "";
            _cyclePaths = null; _record.pendingInputs = true;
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
            CompilationPipeline.RequestScriptCompilation();
        }
        private static void Save() => SessionState.SetString(Key, JsonUtility.ToJson(_record));
        private static string InputHash() => FingerprintInputs(CompilationInputs());
        private static IEnumerable<string> CompilationInputs()
        {
            // Compilation callbacks must not query Package Manager while its registration locks may be held.
            // Hash all locally cached wrapper candidates conservatively; current admission selects the exact registered one separately.
            string cache = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library/PackageCache");
            var steamInputs = (Directory.Exists(cache) ? Directory.GetDirectories(cache, SteamPrerequisite.Id + "@*", SearchOption.TopDirectoryOnly) : Array.Empty<string>())
                .SelectMany(directory => new[] { "package.json", "Runtime/com.rlabrecque.steamworks.net.asmdef", "Plugins/steam_api64.dll", "Plugins/steam_api64.dll.meta" }.Select(path => Path.Combine(directory, path)));
            return AssetDatabase.GetAllAssetPaths().Where(CompilationInputWatcher.Relevant)
                .Concat(CompilationPipeline.GetAssemblies(AssembliesType.Editor).SelectMany(item => item.sourceFiles))
                .Concat(steamInputs).Concat(new[] { "Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/ProjectSettings.asset" });
        }

        // Keep a failed cycle's diagnostic until a fresh cycle starts, including across reload and later reads.
        internal static string FingerprintInputs(IEnumerable<string> paths)
        {
            string currentPath = "the compilation input list";
            try
            {
                var canonicalPaths = paths.Select(CanonicalInputPath).Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
                var inputs = new StringBuilder();
                using (var sha = SHA256.Create())
                {
                    foreach (string path in canonicalPaths)
                    {
                        currentPath = path;
                        inputs.Append(path).Append('|').Append(FingerprintFile(path, sha)).Append('\n');
                    }
                    return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(inputs.ToString())));
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                exception is System.Security.SecurityException || exception is ArgumentException || exception is NotSupportedException)
            {
                _record.inputError = "Cannot read compilation input '" + currentPath + "': " + exception.Message +
                    " Finish imports or restore access to this file, then select Check prerequisites again.";
                return "";
            }
        }

        private static string FingerprintFile(string path, SHA256 sha)
        {
            string ioPath = InputFilePath(path);
            try
            {
                using (var stream = new FileStream(ioPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    return Convert.ToBase64String(sha.ComputeHash(stream));
            }
            catch (FileNotFoundException) { return "absent"; }
            // Virtual package paths and genuinely missing directories retain a stable absence marker.
            // An existing directory with a failed read is an I/O problem, not proof of absence.
            catch (DirectoryNotFoundException) when (!Directory.Exists(Path.GetDirectoryName(ioPath))) { return "absent"; }
        }

        private static string CanonicalInputPath(string path)
        {
            if (Path.DirectorySeparatorChar == '\\')
            {
                path = path.Replace('/', '\\');
                if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) path = @"\\" + path.Substring(8);
                else if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) path = path.Substring(4);
            }
            return Path.GetFullPath(path);
        }

        // The extended Windows prefix is only for I/O; the canonical hash identity stays unchanged.
        internal static string InputFilePath(string path)
        {
            string canonical = CanonicalInputPath(path);
            if (Path.DirectorySeparatorChar != '\\') return canonical;
            return canonical.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + canonical.Substring(2) : @"\\?\" + canonical;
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
