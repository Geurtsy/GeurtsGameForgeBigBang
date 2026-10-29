// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Supported Unity package operations and late-bound public God setup APIs, with no vendor compile dependency.</summary>
    internal sealed class GuidedSetupHost : IGuidedSetupHost, IDisposable
    {
        internal const string BootPath = "Assets/_Project/Scenes/Boot/SCN_BigBang.unity";
        internal const string DevelopmentPath = "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity";
        private readonly string _root;
        private readonly CrunchStore _paths;
        private readonly PrerequisiteChecker _probe = new PrerequisiteChecker();
        private AddAndRemoveRequest _request;
        private bool _reloadLocked;
        private bool _preview, _stopPackages;
        private GuidedSetupPlan _packagePlan;
        private string[] _additions;
        private double _started;
        private PackageInfo[] _resolved;
        private Readiness _readiness;
        private bool _invalidated = true;
        private Type _content, _bootstrap;
        private Task<string> _sceneTask;
        internal string StatePath => Path.Combine(_root, "Library/GeurtsGameForgeBigBang/guided_setup.json");
        public bool NativeBusy => _request != null;
        public bool SceneBusy => _sceneTask != null && !_sceneTask.IsCompleted;
        public bool ContentBusy => _content != null && ReadProperty<bool>(_content, "IsBusy");
        public bool ContentFailed => _content != null && ReadProperty<bool>(_content, "Failed");
        public string ContentMessage => _content == null ? "God's content service is not connected." : ReadProperty<string>(_content, "StatusMessage");
        public string BusyReason
        {
            get
            {
                string unity = PrerequisiteChecker.BusyReason();
                if (!string.IsNullOrEmpty(unity)) return unity;
                Type operations = GodAssembly()?.GetType("Geurts.GameForge.God.Editor.ForgeEditorOperations");
                return operations == null ? null : ReadProperty<string>(operations, "UnavailableReason");
            }
        }

        /// <summary>Creates project-scoped adapters without reading design documents or starting work.</summary>
        internal GuidedSetupHost(string root) { _root = Path.GetFullPath(root); _paths = new CrunchStore(_root); }

        /// <summary>Invalidates cached readiness after actual imports, compilation or package changes.</summary>
        internal void Invalidate() { _invalidated = true; _resolved = null; }

        /// <summary>Loads one bounded operation record; unknown formats are never treated as fresh consent.</summary>
        internal GuidedSetupRecord Load()
        {
            _paths.Validate(StatePath);
            if (!File.Exists(StatePath)) return null;
            if (new FileInfo(StatePath).Length > 256 * 1024) throw new IOException("Guided setup record is too large.");
            return JsonUtility.FromJson<GuidedSetupRecord>(File.ReadAllText(StatePath)) ?? throw new IOException("Guided setup state is unreadable.");
        }

        /// <summary>Atomically persists the approved bounded plan before native dispatch.</summary>
        internal void Save(GuidedSetupRecord record)
        {
            _paths.Validate(StatePath); _paths.Validate(StatePath + ".tmp");
            Directory.CreateDirectory(Path.GetDirectoryName(StatePath));
            string json = JsonUtility.ToJson(record, true);
            if (Encoding.UTF8.GetByteCount(json) > 256 * 1024) throw new IOException("Guided setup state exceeds its bounded size.");
            File.WriteAllText(StatePath + ".tmp", json, new UTF8Encoding(false));
            OperationStore.Promote(StatePath + ".tmp", StatePath, () => { _paths.Validate(StatePath); _paths.Validate(StatePath + ".tmp"); });
        }

        /// <summary>Detects existing authored content conservatively without reading project design or saves.</summary>
        internal static bool HasExistingGame() => AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Length > 0 ||
            AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" }).Length > 0;

        /// <summary>Builds an exact read-only review from the verified release and currently resolved packages.</summary>
        internal GuidedSetupPlan CreatePlan(InstallationTarget target, bool existingGame, bool documentation, bool scenes, bool screenCapture)
        {
            if (!string.IsNullOrEmpty(BusyReason)) throw new InvalidOperationException(BusyReason);
            if (Version.Parse(target.version) < new Version(0, 40, 0))
                throw new InvalidOperationException("Guided setup requires a published stable God 0.40.0 or newer with manual-only updates. The older release is preserved. If 0.40.0 is still a candidate, wait for its validated publication; this action never substitutes a draft source.");
            if (Application.platform != RuntimePlatform.WindowsEditor || !UnityVersion.IsAtLeast(Application.unityVersion, target.unity))
                throw new InvalidOperationException("Use a supported Windows Unity Editor. Required: " + target.unity + ".");
            if ((documentation || scenes) && Version.Parse(target.version) < new Version(0, 34, 0))
                throw new InvalidOperationException("This preserved God needs an explicit update to a published release with foundation API 1.1 (introduced in God 0.34.0). Guided setup will not update it.");
            if (!existingGame && HasExistingGame()) throw new InvalidOperationException("Existing scenes or scripts were found. Choose Adopt into an existing game and review the preservation boundaries.");
            PackageInfo[] packages = PackageInfo.GetAllRegisteredPackages();
            var additions = new List<string>();
            RequireRegistry(packages, additions, "com.unity.inputsystem", "1.20.0");
            RequireRegistry(packages, additions, "com.unity.ugui", "2.6.0");
            if (screenCapture) RequireRegistry(packages, additions, "com.unity.modules.screencapture", "1.0.0");
            PackageInfo steam = packages.SingleOrDefault(value => value.name == SteamPrerequisite.Id);
            if (steam == null)
            {
                string conflict = SteamConflict();
                if (conflict != null) throw new InvalidOperationException(conflict);
                additions.Add(SteamPrerequisite.Source);
            }
            else if (steam.version != SteamPrerequisite.Version || steam.source != PackageSource.Git || steam.git?.hash != SteamPrerequisite.Commit ||
                !steam.packageId.StartsWith(SteamPrerequisite.Id + "@" + SteamPrerequisite.Repository + "#", StringComparison.Ordinal))
                throw new InvalidOperationException("Existing Steamworks.NET is preserved. Reconcile its supported version/source manually before guided setup.");
            InstalledGod installed = new UnityPackageAdapter().ReadLocal();
            if (installed != null && !installed.Matches(target)) throw new InvalidOperationException("Existing God differs from the verified release. It is preserved; reconcile manually before setup.");
            var plan = new GuidedSetupPlan
            {
                god = target.Freeze(), retainedPackages = packages.Select(Identity).ToArray(), additions = additions.ToArray(),
                existingGame = existingGame, documentation = documentation, scenes = scenes, godAlreadyInstalled = installed != null,
                projectIdentity = _root, sceneFingerprint = SceneFingerprint(scenes)
            };
            CapturePackageFingerprint(plan);
            string sceneReason = scenes ? ExistingBootstrapReason() : null;
            if (sceneReason != null) throw new InvalidOperationException(sceneReason + " Leave starting scenes unselected to adopt tools only.");
            plan.compatibility = existingGame ? "Existing-game adoption preserves authored content. This does not integrate or certify the game's startup, save format, multiplayer stack or optional Forge modules. A separate project-specific integration may be required." :
                "New-project setup creates a retained Forge bootstrap and development scene through God. No game design or optional modules are chosen.";
            plan.review = (existingGame ? "Adopt selected Forge tools into this existing game.\n" : "Prepare a new basic Forge project.\n") +
                (additions.Count == 0 ? "Keep the installed prerequisite packages.\n" : "Add the missing reviewed Unity support packages and Steam API shown in Technical details.\n") +
                (installed == null ? "Install God " + target.version + ".\n" : "Keep and verify existing God " + target.version + ".\n") +
                "Use your licensed Odin Inspector and Quantum Console through Unity's native import choices. Files do not establish licence ownership.\n" +
                (documentation ? "Request God's complete documentation acquisition. Its separate confirmation names the documentation folder and three Copilot files that will be replaced.\n" : "Do not acquire or replace documentation.\n") +
                (scenes ? "Use God to create or repair SCN_BigBang and SCN_DevPlayground and their first/second build order, preserving scene contents and other entries.\n" : "Do not change startup scenes or build order.\n") +
                "No optional bricks, console, Codex guide, game-design selection, save migration or networking conversion. Future updates require another explicit action.\n\n" + plan.compatibility;
            return plan;
        }

        /// <summary>Preserves existing compatible registry versions and refuses implicit upgrades or unsupported sources.</summary>
        private static void RequireRegistry(PackageInfo[] packages, List<string> additions, string name, string minimum)
        {
            var installed = packages.SingleOrDefault(value => value.name == name);
            if (installed == null) { additions.Add(name + "@" + minimum); return; }
            if ((installed.source != PackageSource.Registry && installed.source != PackageSource.BuiltIn) ||
                !Version.TryParse(installed.version, out Version actual) || actual < Version.Parse(minimum))
                throw new InvalidOperationException("Preserved " + name + " " + installed.version + ". Review a compatible package change separately before guided setup; required minimum " + minimum + ".");
        }

        /// <summary>Rejects duplicate wrapper imports without probing native Steam or reading game files.</summary>
        private string SteamConflict()
        {
            bool conflict = File.Exists(Path.Combine(_root, "steam_api64.dll")) || File.Exists(Path.Combine(_root, "steam_api.dll")) ||
                AssetDatabase.GetAllAssetPaths().Any(path => Path.GetFileName(path).Equals("steam_api64.dll", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("Assets/", StringComparison.Ordinal) && (Path.GetFileName(path) == "SteamManager.cs" || Path.GetFileName(path) == "Steam.cs"));
            return conflict ? "An existing Steam integration needs manual reconciliation. Guided setup will not add a second wrapper or change your networking." : null;
        }

        /// <summary>Returns cached capability inspection, refreshed only by real relevant invalidation.</summary>
        public Readiness Inspect(InstallationTarget target)
        { if (_invalidated || _readiness == null) { _readiness = _probe.Inspect(target); _invalidated = false; } return _readiness; }

        /// <summary>Rechecks the reviewed project and package/scene inputs immediately before a new effect.</summary>
        public string ValidatePlan(GuidedSetupPlan plan, bool scenes)
        {
            if (plan.projectIdentity != _root) return "The approved plan belongs to another project.";
            if (!UnityVersion.IsAtLeast(Application.unityVersion, plan.god.unity)) return "The Editor no longer meets the reviewed release minimum.";
            if (plan.packageFingerprint != PackageFingerprint()) return "Package inputs changed since review; no further action was started.";
            if (scenes && plan.scenes && plan.sceneFingerprint != SceneFingerprint(true)) return "The reviewed scenes or build settings changed.";
            return null;
        }

        /// <summary>Verifies all retained identities and the exact requested additions without assuming UPM success is readiness.</summary>
        public string VerifyPackages(GuidedSetupPlan plan, bool god)
        {
            PackageInfo[] packages = _resolved ?? PackageInfo.GetAllRegisteredPackages();
            foreach (var retained in plan.retainedPackages)
            {
                var actual = packages.SingleOrDefault(value => value.name == retained.name);
                if (actual == null || JsonUtility.ToJson(Identity(actual)) != JsonUtility.ToJson(retained))
                    return "An existing package changed or disappeared: " + retained.name + ". Inspect Unity's result; no automatic recovery is performed.";
            }
            foreach (string addition in plan.additions)
            {
                bool steam = addition == SteamPrerequisite.Source;
                string name = steam ? SteamPrerequisite.Id : addition.Split('@')[0];
                var actual = packages.SingleOrDefault(value => value.name == name);
                if (actual == null || (steam ? actual.git?.hash != SteamPrerequisite.Commit || actual.version != SteamPrerequisite.Version || actual.source != PackageSource.Git :
                    actual.version != addition.Split('@')[1] || actual.source != PackageSource.Registry && actual.source != PackageSource.BuiltIn))
                    return "The reviewed prerequisite did not resolve exactly: " + name + ".";
            }
            if (god)
            {
                InstalledGod installed = UnityPackageAdapter.Convert(packages.SingleOrDefault(value => value.name == plan.god.packageId));
                if (installed == null || !installed.Matches(plan.god)) return "The installed God does not match the reviewed identity, version, repository and commit.";
            }
            return null;
        }

        /// <summary>Captures the package graph only after exact owned result verification.</summary>
        public void CapturePackageFingerprint(GuidedSetupPlan plan) => plan.packageFingerprint = PackageFingerprint();

        /// <summary>Starts one UPM batch and briefly holds reload so its terminal result can be persisted first.</summary>
        public void BeginPackages(GuidedSetupPlan plan, string[] additions)
        {
            if (NativeBusy || !string.IsNullOrEmpty(BusyReason)) throw new InvalidOperationException("Another Unity operation is active.");
            _packagePlan = plan; _additions = (string[])additions.Clone(); _preview = true; _stopPackages = false;
            _resolved = null; EditorApplication.LockReloadAssemblies(); _reloadLocked = true;
            try { _started = EditorApplication.timeSinceStartup; _request = Client.AddAndRemove(_additions, Array.Empty<string>(), true); }
            catch { ReleasePackages(); throw; }
        }

        /// <summary>Observes the native outcome without inventing percentages or retrying the request.</summary>
        public bool PollPackages(out GuidedNativeResult result)
        {
            try { return PollNativePackages(out result); }
            catch
            {
                if (_request?.IsCompleted == true) _request = null;
                _resolved = null; ReleasePackages(); throw;
            }
        }

        /// <summary>Stops after a dry-run result; an already applied native request remains observable.</summary>
        public void CancelUndispatchedPackages() => _stopPackages = true;

        /// <summary>Checks the native preview before issuing the single approved mutation.</summary>
        private bool PollNativePackages(out GuidedNativeResult result)
        {
            result = null;
            if (_request == null) return false;
            if (!_request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup - _started > 180) { ReleasePackages(); throw new TimeoutException("The native package outcome is unknown. Unity may still finish it; inspect and Resume explicitly."); }
                return false;
            }
            bool success = _request.Status == StatusCode.Success;
            if (success) _resolved = _request.Result.ToArray();
            if (success && _preview)
            {
                if (_stopPackages)
                {
                    _request = null; _resolved = null;
                    result = new GuidedNativeResult { success = false, detail = "Stopped after Unity's preview. No package mutation was dispatched." }; return true;
                }
                string graphReason = VerifyPackages(_packagePlan, _additions.Contains(_packagePlan.god.Source));
                _resolved = null; _request = null;
                string drift = ValidatePlan(_packagePlan, false);
                string busy = BusyReason;
                if (!string.IsNullOrEmpty(graphReason) || !string.IsNullOrEmpty(drift) || !string.IsNullOrEmpty(busy))
                {
                    result = new GuidedNativeResult { success = false, detail = "Unity's preview blocked changes: " + (graphReason ?? drift ?? busy) };
                    return true;
                }
                _preview = false; _started = EditorApplication.timeSinceStartup;
                _request = Client.AddAndRemove(_additions, Array.Empty<string>(), false);
                return false;
            }
            result = new GuidedNativeResult { success = success, detail = success ? "Unity Package Manager reported success." : _request.Error?.message ?? "Unknown native failure." };
            _request = null; _invalidated = true; return true;
        }

        /// <summary>Releases only this operation's reload lock, including errors and shutdown.</summary>
        public void ReleasePackages() { if (_reloadLocked) { _reloadLocked = false; EditorApplication.UnlockReloadAssemblies(); } }

        /// <summary>Requests one supported incremental compilation while preserving Unity caches.</summary>
        public void RequestCompilation() { _invalidated = true; _probe.RequestCompilation(); }

        /// <summary>Connects only to documented public God APIs after the controller verifies compilation.</summary>
        private void Connect()
        {
            var assembly = GodAssembly();
            _content = assembly?.GetType("Geurts.GameForge.God.Editor.CommandmentsIntegration");
            _bootstrap = assembly?.GetType("Geurts.GameForge.God.Editor.BuildForgeSetup");
            string version = _content?.GetField("ApiVersion", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string;
            if (!Version.TryParse(version, out Version actual) || actual.Major != 1 || actual < new Version(1, 1, 0) || _bootstrap == null)
                throw new InvalidOperationException("God's documented foundation API 1.1 and bootstrap service are required (God 0.34.0 or newer). Update God separately through Unity Package Manager. Existing packages are preserved.");
        }

        /// <summary>Reads local foundation through its owner without acquiring content or opening God.</summary>
        public bool FoundationReady(out string reason)
        {
            Connect(); object result = Invoke(_content, "InspectLocalFoundation");
            reason = ReadInstance<string>(result, "Reason"); return ReadInstance<bool>(result, "Ready");
        }

        /// <summary>Uses the manual owner action and its immediate exact four-target confirmation.</summary>
        public bool BeginDocumentation()
        {
            Connect(); string reason = ReadProperty<string>(_content, "ActionUnavailableReason");
            if (!string.IsNullOrEmpty(reason)) throw new InvalidOperationException(reason);
            Invoke(_content, "UpdateCommandments"); return ContentBusy;
        }

        /// <summary>Inspects saved bootstrap through God; no scene mutation occurs during this check.</summary>
        public bool BootstrapReady(out string reason)
        {
            Connect(); object assessment = Invoke(_bootstrap, "InspectBootstrap");
            reason = ReadInstance<string>(assessment, "Detail");
            return assessment.GetType().GetProperty("Status").GetValue(assessment).ToString() == "READY";
        }

        /// <summary>Starts God's public scene task once, preserving authored startup and never blocking the Editor thread.</summary>
        public void SetupBootstrap()
        {
            Connect(); string conflict = ExistingBootstrapReason();
            if (conflict != null) throw new InvalidOperationException(conflict);
            _sceneTask = Invoke(_bootstrap, "SetupScenesAsync") as Task<string> ?? throw new InvalidOperationException("God's scene operation did not return its documented task. Inspect Build Forge before any new setup.");
        }

        /// <summary>Observes the actual owner task, including faults, without repeating its scene operation.</summary>
        public bool PollBootstrap()
        {
            if (_sceneTask == null) throw new InvalidOperationException("The scene task outcome is unknown. Inspect Build Forge before a new review.");
            if (!_sceneTask.IsCompleted) return false;
            _sceneTask.GetAwaiter().GetResult(); return true;
        }

        /// <summary>Refuses adding a second runtime bootstrap to an already authored entry scene.</summary>
        internal static string ExistingBootstrapReason()
        {
            if (!File.Exists(BootPath)) return null;
            var loaded = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(BootPath);
            if (loaded.isLoaded && loaded.isDirty) return "The existing startup scene has unsaved changes. Save or resolve them yourself before selecting scene setup.";
            var scene = EditorSceneManager.OpenPreviewScene(BootPath);
            try
            {
                bool forge = scene.GetRootGameObjects().SelectMany(value => value.GetComponentsInChildren<MonoBehaviour>(true))
                    .Any(value => value != null && value.GetType().FullName == "Geurts.GameForge.God.ForgeBootstrap");
                return forge ? null : "The existing SCN_BigBang has its own startup content. A separate project-specific integration must decide how Forge joins it; guided setup will not insert a second bootstrap.";
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>Hashes only approved package inputs, excluding live caches and project content.</summary>
        private string PackageFingerprint()
        {
            var builder = new StringBuilder();
            foreach (var package in (_resolved ?? PackageInfo.GetAllRegisteredPackages()).OrderBy(value => value.name, StringComparer.Ordinal)) builder.Append(JsonUtility.ToJson(Identity(package)));
            foreach (string relative in new[] { "Packages/manifest.json", "Packages/packages-lock.json" }) AppendFile(builder, relative);
            return Hash(builder.ToString());
        }

        /// <summary>Hashes the exact scene/build targets only when scene setup was selected.</summary>
        private string SceneFingerprint(bool selected)
        {
            if (!selected) return "not_selected";
            var builder = new StringBuilder();
            foreach (string relative in new[] { BootPath, BootPath + ".meta", DevelopmentPath, DevelopmentPath + ".meta", "ProjectSettings/EditorBuildSettings.asset" }) AppendFile(builder, relative);
            foreach (string identifier in AssetDatabase.FindAssets("t:BuildProfile", new[] { "Assets" }).OrderBy(value => value, StringComparer.Ordinal)) AppendFile(builder, AssetDatabase.GUIDToAssetPath(identifier));
            return Hash(builder.ToString());
        }

        /// <summary>Reads only a bounded regular reviewed input, refusing linked paths.</summary>
        private void AppendFile(StringBuilder builder, string relative)
        {
            string path = Path.Combine(_root, relative); _paths.Validate(path); builder.Append(relative);
            if (!File.Exists(path)) { builder.Append("missing"); return; }
            if (new FileInfo(path).Length > 64 * 1024 * 1024) throw new IOException("Reviewed input is too large: " + relative);
            using (var stream = File.OpenRead(path)) using (var hash = SHA256.Create()) builder.Append(Convert.ToBase64String(hash.ComputeHash(stream)));
        }

        /// <summary>Builds stable package provenance for preservation checks.</summary>
        private static GuidedPackageIdentity Identity(PackageInfo package) => new GuidedPackageIdentity
        { name = package.name, version = package.version, source = package.source.ToString(), commit = package.git?.hash ?? "", packageIdentifier = package.packageId };

        /// <summary>Produces an equality fingerprint rather than a success or licensing claim.</summary>
        private static string Hash(string value) { using (var hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(value))); }

        /// <summary>Finds the loaded owner without adding a God compile dependency or opening its dashboard.</summary>
        private static Assembly GodAssembly() => AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(value => value.GetName().Name == "Geurts.GameForge.God.Editor");

        /// <summary>Invokes one fixed documented public parameterless method, refusing incompatible signatures.</summary>
        private static object Invoke(Type owner, string method) => (owner.GetMethod(method, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null) ??
            throw new MissingMethodException(owner.FullName, method)).Invoke(null, null);

        /// <summary>Reads a documented public static status property.</summary>
        private static T ReadProperty<T>(Type owner, string name) => (T)(owner.GetProperty(name, BindingFlags.Public | BindingFlags.Static) ?? throw new MissingMemberException(owner.FullName, name)).GetValue(null);

        /// <summary>Reads a documented immutable assessment result.</summary>
        private static T ReadInstance<T>(object value, string name) => (T)(value.GetType().GetProperty(name) ?? throw new MissingMemberException(value.GetType().FullName, name)).GetValue(value);

        /// <summary>Releases the native reload lock without claiming to cancel an already dispatched request.</summary>
        public void Dispose() => ReleasePackages();
    }
}
