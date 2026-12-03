// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
// Maintenance-only fixture. Copy to Assets/Editor in an explicitly isolated validation project.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Validation
{
    /// <summary>Verifies the native installer paths and project preservation in a marked Editor fixture.</summary>
    [InitializeOnLoad]
    public static class UnityNativeValidation
    {
        private const string Key = "BigBang.NativeValidation.";
        private static Request _native;
        private static double _nextPoll;
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static UnityNativeValidation()
        {
            Debug.Log("BigBang native fixture loaded: active=" + SessionState.GetBool(Key + "active", false) + ", phase=" + SessionState.GetString(Key + "phase", ""));
            CompilationPipeline.compilationStarted += context => Debug.Log("BigBang fixture: compilation started.");
            CompilationPipeline.assemblyCompilationFinished += (path, messages) => Debug.Log("BigBang fixture: assembly finished " + path + " / messages=" + messages.Length);
            CompilationPipeline.assemblyCompilationNotRequired += path => Debug.Log("BigBang fixture: cached assembly " + path);
            CompilationPipeline.compilationFinished += context => Debug.Log("BigBang fixture: compilation finished.");
            if (SessionState.GetBool(Key + "active", false)) EditorApplication.update += Poll;
        }

        /// <summary>Runs only the explicitly selected isolated native validation mode; state survives script reloads.</summary>
        public static void Run()
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            if (!File.Exists(Path.Combine(root, "Assets", "BigBangValidationMarker.txt"))) throw new InvalidOperationException("An isolated validation marker is required.");
            string[] args = Environment.GetCommandLineArgs();
            string mode = Argument(args, "-bigbangValidationMode");
            string report = Path.GetFullPath(Argument(args, "-bigbangValidationReport"));
            if (mode != "install" && mode != "reuse" && mode != "handoff" && mode != "remove" && mode != "invalid-source" && mode != "network-failure" && mode != "compiler-failure" && mode != "release-failure" && mode != "compilation-recovery" && mode != "source-button") throw new InvalidOperationException("Unknown validation mode.");
            SessionState.SetString(Key + "mode", mode); SessionState.SetString(Key + "report", report);
            SessionState.SetString(Key + "phase", "start"); SessionState.SetBool(Key + "reconciled", false);
            SessionState.SetString(Key + "started", DateTime.UtcNow.ToString("O"));
            if (mode != "invalid-source" && mode != "network-failure")
            {
                Scene previous = SceneManager.GetActiveScene();
                if (previous.IsValid() && string.IsNullOrEmpty(previous.path))
                    EditorSceneManager.SaveScene(previous, "Assets/BigBangSavedFixture-" + Guid.NewGuid().ToString("N") + ".unity");
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var rootObject = new GameObject("BigBang preservation fixture"); SceneManager.MoveGameObjectToScene(rootObject, scene);
                EditorSceneManager.MarkSceneDirty(scene);
                if (previous.IsValid()) EditorSceneManager.MarkSceneDirty(previous);
            }
            SessionState.SetString(Key + "scenes", SceneSignature());
            string originals = Path.Combine(root, "Library", "BigBangNativeValidation", Guid.NewGuid().ToString("N"));
            CopyFiles(Path.Combine(root, "ProjectSettings"), Path.Combine(originals, "ProjectSettings"));
            CopyFiles(Application.dataPath, Path.Combine(originals, "Assets"));
            SessionState.SetString(Key + "originals", originals);
            SessionState.SetString(Key + "packages", PackageSignature());
            SessionState.SetBool(Key + "active", true);
            Debug.Log("BigBang native fixture started: " + mode);
            EditorApplication.update -= Poll; EditorApplication.update += Poll;
        }

        /// <summary>Removes only the owned stale-symbol fixture in an explicitly isolated validation project.</summary>
        public static void ClearStaleDefine()
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            string responseFile = Path.Combine(root, "Assets", "csc.rsp");
            if (!File.Exists(Path.Combine(root, "Assets", "BigBangValidationMarker.txt")) ||
                !File.Exists(responseFile) || File.ReadAllText(responseFile).Trim() != "-define:ODIN_INSPECTOR")
                throw new InvalidOperationException("The isolated marker and exact owned stale-symbol fixture are required.");
            if (!AssetDatabase.DeleteAsset("Assets/csc.rsp")) throw new IOException("Could not remove the owned stale-symbol fixture.");
        }

        private static string Argument(string[] args, string name)
        { int index = Array.IndexOf(args, name); if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("Missing " + name); return args[index + 1]; }
        private static Type Service => UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().FirstOrDefault(item => item.GetName().Name == "Geurts.GameForge.BigBang.Editor")?.GetType("Geurts.GameForge.BigBang.Editor.BigBangService");
        private static object Controller => Service?.GetField("Controller", Flags)?.GetValue(null);
        private static object Value(object instance, string name) => instance.GetType().GetField(name, Flags)?.GetValue(instance) ?? instance.GetType().GetProperty(name, Flags)?.GetValue(instance);
        private static object Call(object instance, string name) => instance.GetType().GetMethod(name, Flags).Invoke(instance, null);
        private static string Stage(object controller) => Value(Value(controller, "Record"), "stage").ToString();

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 0.25;
            try
            {
                if ((DateTime.UtcNow - DateTime.Parse(SessionState.GetString(Key + "started", ""))).TotalMinutes > 6) throw new TimeoutException("Native validation exceeded six minutes.");
                if (EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
                string mode = SessionState.GetString(Key + "mode", "");
                string phase = SessionState.GetString(Key + "phase", "");
                if (mode == "remove")
                {
                    if (phase == "start") { SessionState.SetString(Key + "phase", "remove"); _native = Client.Remove("com.geurts.gameforge.bigbang"); return; }
                    if (_native != null && !_native.IsCompleted) return;
                    if (PackageInfo.GetAllRegisteredPackages().Any(item => item.name == "com.geurts.gameforge.bigbang")) return;
                    var god = PackageInfo.GetAllRegisteredPackages().Single(item => item.name == "com.geurts.gameforge.god");
                    if (god.version != "0.27.0" || god.git?.hash != "3f3c7795ecf01202ec97fcb91ec0db910adbeb2b" || EditorUtility.scriptCompilationFailed) throw new Exception("God did not remain functional after BigBang removal.");
                    if (!UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().Any(item => item.GetName().Name == "Geurts.GameForge.God.Editor")) throw new Exception("God Editor assembly unavailable after removal.");
                    Complete(true, "BigBang removed through native UPM; God identity, source, commit and Editor assembly retained."); return;
                }
                if (mode == "invalid-source" || mode == "network-failure")
                {
                    if (phase == "start")
                    {
                        SessionState.SetString(Key + "phase", "invalid_source");
                        _native = Client.Add(mode == "network-failure" ? "https://127.0.0.1:1/GeurtsGameForgeGod.git#3f3c7795ecf01202ec97fcb91ec0db910adbeb2b" : "https://github.com/Geurtsy/com.geurts.gameforge.god.git#0000000000000000000000000000000000000000"); return;
                    }
                    if (_native == null || !_native.IsCompleted) return;
                    if (_native.Status != StatusCode.Failure) throw new Exception("Invalid Git commit unexpectedly resolved.");
                    if (PackageInfo.GetAllRegisteredPackages().Any(item => item.name == "com.geurts.gameforge.god")) throw new Exception("Invalid-source failure installed God.");
                    Complete(true, "Native UPM reported the expected " + mode + ": " + _native.Error?.message); return;
                }
                object controller = Controller;
                if (controller == null) throw new Exception("BigBang service is unavailable.");
                if (phase == "start")
                {
                    if (mode == "compilation-recovery")
                    {
                        Type recoveryJournal = Service.Assembly.GetType("Geurts.GameForge.BigBang.Editor.CompilationEvidence");
                        object record = recoveryJournal.GetProperty("Record", Flags).GetValue(null);
                        record.GetType().GetField("running").SetValue(record, true);
                        record.GetType().GetField("requested").SetValue(record, true);
                        record.GetType().GetField("awaitingReload").SetValue(record, false);
                        SessionState.SetString("Geurts.GameForge.BigBang.Compilation", JsonUtility.ToJson(record));
                        SessionState.SetString(Key + "phase", "recover_reload");
                        EditorUtility.RequestScriptReload(); return;
                    }
                    SessionState.SetString(Key + "phase", "compile");
                    Type journal = Service.Assembly.GetType("Geurts.GameForge.BigBang.Editor.CompilationEvidence");
                    journal.GetMethod("Request", Flags).Invoke(null, null); return;
                }
                if (phase == "recover_reload")
                {
                    Type journal = Service.Assembly.GetType("Geurts.GameForge.BigBang.Editor.CompilationEvidence");
                    object record = journal.GetProperty("Record", Flags).GetValue(null);
                    if ((bool)Value(record, "running") || (bool)Value(record, "requested")) throw new Exception("Reload retained stuck running/requested flags.");
                    object readiness = Value(controller, "Readiness");
                    if (readiness == null) return; // The local service refresh runs independently of this fixture.
                    if (Value(readiness, "Compilation").ToString() == "RUNNING") throw new Exception("Service retained stale running readiness after reload.");
                    SessionState.SetString(Key + "phase", "compile");
                    journal.GetMethod("Request", Flags).Invoke(null, null); return;
                }
                if (phase == "compile")
                {
                    Call(controller, "RefreshLocal"); object readiness = Value(controller, "Readiness");
                    Type journal = Service.Assembly.GetType("Geurts.GameForge.BigBang.Editor.CompilationEvidence");
                    File.WriteAllText(SessionState.GetString(Key + "report", "") + ".progress.json",
                        JsonUtility.ToJson(journal.GetProperty("Record", Flags).GetValue(null), true) + "\nCompilation=" + Value(readiness, "Compilation") + "\n" + Value(readiness, "CompileDetails"));
                    string state = Value(readiness, "Compilation").ToString();
                    if (state == "FAILED") throw new Exception("Fresh readiness compilation failed: " + Value(readiness, "CompileDetails"));
                    if (state != "SUCCEEDED") return;
                    if (!(bool)Value(readiness, "Odin") || !(bool)Value(readiness, "Quantum")) throw new Exception(Value(readiness, "OdinDetails") + " / " + Value(readiness, "QuantumDetails"));
                    if (mode == "release-failure")
                    {
                        SessionState.SetString(Key + "originalPath", Environment.GetEnvironmentVariable("PATH") ?? "");
                        Environment.SetEnvironmentVariable("PATH", "");
                    }
                    if (mode == "source-button") { SessionState.SetString(Key + "phase", "local_check"); Call(controller, "Check"); return; }
                    SessionState.SetString(Key + "phase", "check"); Call(controller, "GetLatestSource"); return;
                }
                if (phase == "local_check")
                {
                    Call(controller, "Tick");
                    if ((bool)Value(controller, "Active")) return;
                    if (Value(controller, "SelectedRelease") != null || (bool)Value(controller, "CanInstall")) throw new Exception("Local check unexpectedly resolved Git or authorized installation.");
                    SessionState.SetString(Key + "phase", "source_reload");
                    EditorUtility.RequestScriptReload(); return;
                }
                if (phase == "source_reload")
                {
                    SessionState.SetString(Key + "phase", "check"); Call(controller, "GetLatestSource"); return;
                }
                if (phase == "check")
                {
                    Call(controller, "Tick");
                    if (Stage(controller) == "CHECKING" || Stage(controller) == "VALIDATING") return;
                    if (mode == "source-button")
                    {
                        Call(controller, "RefreshLocal");
                        if (!(bool)Value(controller, "CanInstall")) throw new Exception("Source action did not enable installation: " + Value(controller, "InstallReason"));
                        if (Value(Value(controller, "Readiness"), "Compilation").ToString() != "SUCCEEDED") throw new Exception("Source action lost successful compilation evidence.");
                        if ((bool)Value(Value(controller, "Record"), "dispatched")) throw new Exception("Source lookup dispatched installation.");
                        object source = Value(controller, "SelectedRelease");
                        Complete(true, "Local prerequisites passed; after a real domain reload Get Latest Git Source selected God " + Value(source, "version") + " at " + Value(source, "commit") + " and enabled Install God without installing."); return;
                    }
                    if (mode == "release-failure")
                    {
                        if (Stage(controller) != "UNKNOWN" || (bool)Value(controller, "CanInstall") ||
                            (bool)Value(Value(controller, "Record"), "dispatched") || Value(controller, "SelectedRelease") != null ||
                            PackageInfo.GetAllRegisteredPackages().Any(item => item.name == "com.geurts.gameforge.god"))
                            throw new Exception("A failed real Git check authorized or installed a fallback target.");
                        Complete(true, "A real Git launch failure blocked installation, retained its error and did not use the bundled profile as a target."); return;
                    }
                    if (mode == "reuse" || mode == "compilation-recovery")
                    {
                        if (Stage(controller) != "READY") throw new Exception("Existing supported God was not reused after verification.");
                        Complete(true, mode == "compilation-recovery" ? "Interrupted running/requested state recovered through an actual script reload; local service readiness refreshed without an explicit check; a fresh compile and explicit check restored God readiness without Add." : "Existing supported God reused after a new Unity session, explicit check and fresh compilation; no Add dispatched."); return;
                    }
                    if (mode == "handoff")
                    {
                        if (Stage(controller) != "READY") throw new Exception("God is not ready for handoff.");
                        Call(controller, "OpenGod");
                        string error = Value(Value(controller, "Record"), "handoffError") as string;
                        if (!string.IsNullOrEmpty(error)) throw new Exception(error);
                        if (!Resources.FindObjectsOfTypeAll<EditorWindow>().Any(item => item.GetType().FullName == "Geurts.GameForge.God.Editor.BrickManagerWindow"))
                            throw new Exception("Native menu did not create the expected God Editor window.");
                        Complete(true, "Verified God handoff executed through Unity's supported menu API in batch mode; God Editor window created. This is not rendered UI acceptance."); return;
                    }
                    if (mode == "compiler-failure")
                    {
                        if (Stage(controller) != "READY") throw new Exception("Expected a verified God before stale-evidence test.");
                        string invalid = "Assets/Editor/BigBangExpectedCompilationFailure.cs";
                        if (File.Exists(invalid)) throw new IOException("Owned failure fixture path is already occupied.");
                        SessionState.SetString(Key + "phase", "expect_failure");
                        File.WriteAllText(invalid, "#error BigBang expected compilation failure\n");
                        AssetDatabase.ImportAsset(invalid, ImportAssetOptions.ForceUpdate); return;
                    }
                    if (!(bool)Value(controller, "CanInstall")) throw new Exception("Fresh install is not eligible: " + Value(controller, "InstallReason"));
                    SessionState.SetString(Key + "phase", "install"); Call(controller, "Install"); return;
                }
                if (phase == "expect_failure")
                {
                    Call(controller, "RefreshLocal"); object readiness = Value(controller, "Readiness");
                    if (Value(readiness, "Compilation").ToString() != "FAILED") return;
                    if ((bool)Value(controller, "CanInstall") || (bool)Value(controller, "CanOpen")) throw new Exception("Stale loaded assemblies enabled an action after compilation failure.");
                    if (!(bool)Value(readiness, "Entry") || !(bool)Value(readiness, "Odin") || !(bool)Value(readiness, "Quantum")) throw new Exception("The failure case did not retain representative stale loaded God/vendor APIs.");
                    SessionState.SetString(Key + "phase", "recover_failure");
                    if (!AssetDatabase.DeleteAsset("Assets/Editor/BigBangExpectedCompilationFailure.cs")) throw new IOException("Could not remove owned failure fixture.");
                    return;
                }
                if (phase == "recover_failure")
                {
                    Call(controller, "RefreshLocal"); object readiness = Value(controller, "Readiness");
                    if (Value(readiness, "Compilation").ToString() != "SUCCEEDED") return;
                    SessionState.SetString(Key + "phase", "recovered_check"); Call(controller, "GetLatestSource"); return;
                }
                Call(controller, "Tick");
                string stage = Stage(controller);
                if (stage == "INSTALLATION_FAILED" || stage == "COMPILATION_FAILED" || stage == "EXISTING_UNSUPPORTED") throw new Exception(Value(Value(controller, "Record"), "message").ToString());
                if (stage == "UNKNOWN" && !SessionState.GetBool(Key + "reconciled", false))
                { SessionState.SetBool(Key + "reconciled", true); Call(controller, "GetLatestSource"); return; }
                if (stage == "READY") Complete(true, (mode == "compiler-failure" ? "Native compilation failure blocked stale God/vendor assemblies; successful recovery and explicit check restored readiness. " : "") + Value(Value(controller, "Record"), "message"));
            }
            catch (Exception exception) { Complete(false, (exception.InnerException ?? exception).ToString()); }
        }

        private static string SceneSignature() => string.Join("\n", Enumerable.Range(0, SceneManager.sceneCount).Select(index =>
        { Scene scene = SceneManager.GetSceneAt(index); return scene.path + "|" + scene.name + "|" + scene.isDirty + "|" + string.Join(",", scene.GetRootGameObjects().Select(item => item.name)); }));
        private static string PackageSignature() => string.Join("\n", PackageInfo.GetAllRegisteredPackages()
            .Where(item => item.name != "com.geurts.gameforge.god" && item.name != "com.geurts.gameforge.bigbang")
            .OrderBy(item => item.name).Select(item => item.name + "|" + item.version + "|" + item.source + "|" + item.git?.hash));
        /// <summary>Lists exact relative file names while refusing links out of the disposable fixture.</summary>
        private static string[] FileNames(string root) => EnumerateFiles(root)
            .Select(path => path.Substring(root.Length + 1)).OrderBy(path => path, StringComparer.Ordinal).ToArray();

        /// <summary>Enumerates a fixture tree without traversing reparse points.</summary>
        private static System.Collections.Generic.IEnumerable<string> EnumerateFiles(string directory)
        {
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Validation tree contains a linked directory: " + directory);
            foreach (string path in Directory.EnumerateFileSystemEntries(directory))
            {
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Validation tree contains a linked path: " + path);
                if ((attributes & FileAttributes.Directory) == 0)
                    yield return path;
                else
                    foreach (string file in EnumerateFiles(path))
                        yield return file;
            }
        }

        /// <summary>Keeps private, exact originals beyond assembly reload without changing the source files.</summary>
        private static void CopyFiles(string source, string originals)
        {
            Directory.CreateDirectory(originals);
            foreach (string relativePath in FileNames(source))
            {
                string destination = Path.Combine(originals, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(Path.Combine(source, relativePath), destination);
            }
        }

        /// <summary>Compares complete file membership and original bytes with two reusable fixed-size buffers.</summary>
        private static bool SameFiles(string current, string originals)
        {
            string[] expected = FileNames(originals);
            if (!expected.SequenceEqual(FileNames(current), StringComparer.Ordinal))
                return false;
            var originalBuffer = new byte[64 * 1024];
            var currentBuffer = new byte[originalBuffer.Length];
            foreach (string relativePath in expected)
            {
                using var original = File.OpenRead(Path.Combine(originals, relativePath));
                using var file = File.OpenRead(Path.Combine(current, relativePath));
                if (original.Length != file.Length)
                    return false;
                int count;
                do
                {
                    count = ReadBlock(original, originalBuffer);
                    if (ReadBlock(file, currentBuffer) != count ||
                        !originalBuffer.AsSpan(0, count).SequenceEqual(currentBuffer.AsSpan(0, count)))
                        return false;
                } while (count != 0);
            }
            return true;
        }

        /// <summary>Fills a comparison block or returns its shorter size at the end of a file.</summary>
        private static int ReadBlock(Stream stream, byte[] buffer)
        {
            int filled = 0;
            while (filled < buffer.Length)
            {
                int count = stream.Read(buffer, filled, buffer.Length - filled);
                if (count == 0)
                    break;
                filled += count;
            }
            return filled;
        }

        [Serializable] private sealed class Report
        { public bool passed, scenesPreserved, settingsPreserved, assetsPreserved, unrelatedPackagesPreserved, playerExcluded; public string unity, mode, message, godVersion, godCommit, godSource; }
        private static void Complete(bool passed, string message)
        {
            string originalPath = SessionState.GetString(Key + "originalPath", "");
            if (!string.IsNullOrEmpty(originalPath)) { Environment.SetEnvironmentVariable("PATH", originalPath); SessionState.EraseString(Key + "originalPath"); }
            bool scenes = SceneSignature() == SessionState.GetString(Key + "scenes", "");
            bool settings = false, assets = false;
            string originals = SessionState.GetString(Key + "originals", "");
            try
            {
                if (string.IsNullOrEmpty(originals))
                    throw new IOException("The native validation originals are missing.");
                string root = Path.GetDirectoryName(Application.dataPath);
                settings = SameFiles(Path.Combine(root, "ProjectSettings"), Path.Combine(originals, "ProjectSettings"));
                assets = SameFiles(Application.dataPath, Path.Combine(originals, "Assets"));
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                message += "\nPreservation check failed: " + error.Message;
            }
            // God legitimately adds its own declared transitive modules. Every pre-existing selection must retain its exact identity.
            string[] currentPackages = PackageSignature().Split('\n');
            bool packages = SessionState.GetString(Key + "packages", "").Split('\n').All(currentPackages.Contains);
            bool excluded = !CompilationPipeline.GetAssemblies(AssembliesType.Player).Any(item => item.name.Contains("BigBang"));
            var god = PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == "com.geurts.gameforge.god");
            var report = new Report { passed = passed && scenes && settings && assets && packages && excluded, scenesPreserved = scenes, settingsPreserved = settings,
                assetsPreserved = assets, unrelatedPackagesPreserved = packages, playerExcluded = excluded,
                unity = Application.unityVersion, mode = SessionState.GetString(Key + "mode", ""), message = message,
                godVersion = god?.version, godCommit = god?.git?.hash, godSource = god?.packageId };
            File.WriteAllText(SessionState.GetString(Key + "report", ""), JsonUtility.ToJson(report, true));
            SessionState.SetBool(Key + "active", false); EditorApplication.update -= Poll;
            EditorApplication.Exit(report.passed ? 0 : 1);
        }
    }
}
