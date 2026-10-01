// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
            if (mode != "install" && mode != "remove" && mode != "invalid-source") throw new InvalidOperationException("Unknown validation mode.");
            SessionState.SetString(Key + "mode", mode); SessionState.SetString(Key + "report", report);
            SessionState.SetString(Key + "phase", "start"); SessionState.SetBool(Key + "reconciled", false);
            SessionState.SetBool(Key + "active", true); SessionState.SetString(Key + "started", DateTime.UtcNow.ToString("O"));
            if (mode != "invalid-source")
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
            SessionState.SetString(Key + "settings", SettingsSignature());
            Debug.Log("BigBang native fixture started: " + mode);
            EditorApplication.update -= Poll; EditorApplication.update += Poll;
        }

        private static string Argument(string[] args, string name)
        { int index = Array.IndexOf(args, name); if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("Missing " + name); return args[index + 1]; }
        private static Type Service => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(item => item.GetName().Name == "Geurts.GameForge.BigBang.Editor")?.GetType("Geurts.GameForge.BigBang.Editor.BigBangService");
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
                    if (!AppDomain.CurrentDomain.GetAssemblies().Any(item => item.GetName().Name == "Geurts.GameForge.God.Editor")) throw new Exception("God Editor assembly unavailable after removal.");
                    Complete(true, "BigBang removed through native UPM; God identity, source, commit and Editor assembly retained."); return;
                }
                if (mode == "invalid-source")
                {
                    if (phase == "start") { SessionState.SetString(Key + "phase", "invalid_source"); _native = Client.Add("https://github.com/Geurtsy/com.geurts.gameforge.god.git#0000000000000000000000000000000000000000"); return; }
                    if (_native == null || !_native.IsCompleted) return;
                    if (_native.Status != StatusCode.Failure) throw new Exception("Invalid Git commit unexpectedly resolved.");
                    if (PackageInfo.GetAllRegisteredPackages().Any(item => item.name == "com.geurts.gameforge.god")) throw new Exception("Invalid-source failure installed God.");
                    Complete(true, "Native UPM rejected the invalid immutable source: " + _native.Error?.message); return;
                }
                object controller = Controller;
                if (controller == null) throw new Exception("BigBang service is unavailable.");
                if (phase == "start")
                {
                    SessionState.SetString(Key + "phase", "compile");
                    Type journal = Service.Assembly.GetType("Geurts.GameForge.BigBang.Editor.CompilationEvidence");
                    journal.GetMethod("Request", Flags).Invoke(null, null); return;
                }
                if (phase == "compile")
                {
                    Call(controller, "RefreshLocal"); object readiness = Value(controller, "Readiness");
                    Type journal = Service.Assembly.GetType("Geurts.GameForge.BigBang.Editor.CompilationEvidence");
                    File.WriteAllText(SessionState.GetString(Key + "report", "") + ".progress.json",
                        JsonUtility.ToJson(journal.GetProperty("Record", Flags).GetValue(null), true) + "\n" + JsonUtility.ToJson(readiness, true));
                    string state = Value(readiness, "Compilation").ToString();
                    if (state == "FAILED") throw new Exception("Fresh readiness compilation failed: " + Value(readiness, "CompileDetails"));
                    if (state != "SUCCEEDED") return;
                    if (!(bool)Value(readiness, "Odin") || !(bool)Value(readiness, "Quantum")) throw new Exception(Value(readiness, "OdinDetails") + " / " + Value(readiness, "QuantumDetails"));
                    SessionState.SetString(Key + "phase", "check"); Call(controller, "Check"); return;
                }
                if (phase == "check")
                {
                    Call(controller, "Tick");
                    if (Stage(controller) == "CHECKING") return;
                    if (!(bool)Value(controller, "CanInstall")) throw new Exception("Fresh install is not eligible: " + Value(controller, "InstallReason"));
                    SessionState.SetString(Key + "phase", "install"); Call(controller, "Install"); return;
                }
                Call(controller, "Tick");
                string stage = Stage(controller);
                if (stage == "INSTALLATION_FAILED" || stage == "COMPILATION_FAILED" || stage == "EXISTING_UNSUPPORTED") throw new Exception(Value(Value(controller, "Record"), "message").ToString());
                if (stage == "UNKNOWN" && !SessionState.GetBool(Key + "reconciled", false))
                { SessionState.SetBool(Key + "reconciled", true); Call(controller, "Check"); return; }
                if (stage == "READY") Complete(true, Value(Value(controller, "Record"), "message").ToString());
            }
            catch (Exception exception) { Complete(false, (exception.InnerException ?? exception).ToString()); }
        }

        private static string SceneSignature() => string.Join("\n", Enumerable.Range(0, SceneManager.sceneCount).Select(index =>
        { Scene scene = SceneManager.GetSceneAt(index); return scene.path + "|" + scene.name + "|" + scene.isDirty + "|" + string.Join(",", scene.GetRootGameObjects().Select(item => item.name)); }));
        private static string SettingsSignature() => string.Join("\n", new[] { "ProjectSettings/ProjectSettings.asset", "ProjectSettings/QualitySettings.asset", "ProjectSettings/EditorBuildSettings.asset" }.Select(path =>
        { using (var sha = System.Security.Cryptography.SHA256.Create()) return path + "|" + (File.Exists(path) ? BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))) : "absent"); }));

        [Serializable] private sealed class Report
        { public bool passed, scenesPreserved, settingsPreserved, playerExcluded; public string unity, mode, message, godVersion, godCommit, godSource; }
        private static void Complete(bool passed, string message)
        {
            bool scenes = SceneSignature() == SessionState.GetString(Key + "scenes", "");
            bool settings = SettingsSignature() == SessionState.GetString(Key + "settings", "");
            bool excluded = !CompilationPipeline.GetAssemblies(AssembliesType.Player).Any(item => item.name.Contains("BigBang"));
            var god = PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == "com.geurts.gameforge.god");
            var report = new Report { passed = passed && scenes && settings && excluded, scenesPreserved = scenes, settingsPreserved = settings, playerExcluded = excluded,
                unity = Application.unityVersion, mode = SessionState.GetString(Key + "mode", ""), message = message,
                godVersion = god?.version, godCommit = god?.git?.hash, godSource = god?.packageId };
            File.WriteAllText(SessionState.GetString(Key + "report", ""), JsonUtility.ToJson(report, true));
            SessionState.SetBool(Key + "active", false); EditorApplication.update -= Poll;
            EditorApplication.Exit(report.passed ? 0 : 1);
        }
    }
}
