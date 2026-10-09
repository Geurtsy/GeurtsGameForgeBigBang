// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Explicit prerequisite, installation and God handoff actions; opening this window performs local display only.</summary>
    public sealed class BigBangWindow : EditorWindow
    {
        private Label _status, _details, _odin, _quantum, _compilation, _installed, _installReason, _openReason, _handoff, _actionError;
        private Button _check, _getSource, _install, _open, _import, _cancel, _foundationCheck, _foundationUpdate, _foundationOpen;
        private IVisualElementScheduledItem _refresh;
        private string _localError;
        private Label _target;
        private TextField _pin;
        private readonly Dictionary<string, BigBangSection> _sections = new Dictionary<string, BigBangSection>();
        private ScrollView _scroll;
        private bool _subscribed, _lifetimeEnded;
        private FoundationBridge _foundation;
        private Label _foundationStatus;
        private Label _steam, _steamOperation, _steamReason;
        private Button _steamAdd, _steamCheck, _steamCancel;

        /// <summary>Opens or reuses the BigBang window, preserving an existing arrangement.</summary>
        [MenuItem("Tools/Geurts Game Forge/BigBang")]
        public static void Open() => BigBangEditorTheme.OpenWindow<BigBangWindow>(new Vector2(360, 300), "BigBang");

        private void OnEnable()
        {
            _lifetimeEnded = false; _foundation ??= new FoundationBridge(RefreshView); if (_subscribed) return; _subscribed = true;
            BigBangService.Changed += RefreshView;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.quitting += Release;
        }
        private void OnDisable() => Release();
        private void Release()
        {
            _lifetimeEnded = true; _foundation?.Dispose(); _foundation = null; _refresh?.Pause(); _refresh = null;
            if (!_subscribed) return; _subscribed = false;
            BigBangService.Changed -= RefreshView;
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
            EditorApplication.quitting -= Release;
        }

        /// <summary>Builds the local UI without starting checks, downloads, imports or installations.</summary>
        public void CreateGUI()
        {
            if (_lifetimeEnded) return;
            var expansion = _sections.ToDictionary(item => item.Key, item => item.Value.Foldout.value);
            Vector2 offset = _scroll?.scrollOffset ?? Vector2.zero; _sections.Clear();
            var root = rootVisualElement; root.Clear(); BigBangEditorTheme.ApplyToolkit(root);
            var header = new VisualElement(); header.AddToClassList("forge-header"); header.style.flexShrink = 0; root.Add(header);
            header.Add(Text("Geurts Game Forge", "forge-eyebrow"));
            header.Add(Text("BigBang", "forge-title"));
            header.Add(Text("Prepare the required libraries and install Geurts Game Forge God."));
            _status = Text("Not checked"); header.Add(_status);
            _details = Text(""); _details.name = "bigbang_operation_message"; header.Add(_details);
            var scroll = new ScrollView { name = "bigbang_form" }; _scroll = scroll; scroll.style.flexGrow = 1; scroll.style.minHeight = 0; scroll.style.paddingLeft = 14; scroll.style.paddingRight = 14; root.Add(scroll);
            var operationScroll = new ScrollView { name = "bigbang_operation_scroll" }; operationScroll.style.maxHeight = Length.Percent(45); operationScroll.style.flexShrink = 0; root.Add(operationScroll);
            var actions = new VisualElement { name = "bigbang_operation_controls" }; actions.AddToClassList("forge-card"); actions.style.flexShrink = 0; operationScroll.Add(actions);

            var help = new Foldout { text = "Help", value = false, name = "bigbang_help" };
            help.Add(Text("BigBang is an independent installer. Check prerequisites, acquire licensed Odin Inspector and Quantum Console, then explicitly add the displayed Steamworks.NET pin. Check Steamworks.NET and prerequisites after import and successful compilation. Resolve the latest God source and install it explicitly. Existing God remains usable without applying the new initial-install prerequisite. After God compiles, acquire Commandments through its separately confirmed action and open Build Forge for bootstrap. Local Steam preparation requires no client, account or game App ID. Opening Help stays offline and changes nothing."));
            scroll.Add(help);
            var prerequisites = Card(scroll, "bigbang_prerequisites", "1. Check prerequisites", expansion);
            prerequisites.Add(Text("Supported host: Windows / Unity 6000.6.3f1. Your Editor: " + Application.unityVersion));
            _check = ActionButton(prerequisites, "Check prerequisites", () => BigBangService.Controller.Check());
            _odin = Text("Odin Inspector: Not checked"); prerequisites.Add(_odin);
            _quantum = Text("Quantum Console: Not checked"); prerequisites.Add(_quantum);
            _steam = Text("Steamworks.NET: Not checked"); prerequisites.Add(_steam);
            _compilation = Text("Compilation: Unknown"); prerequisites.Add(_compilation);

            var libraries = Card(scroll, "bigbang_libraries", "2. Prepare libraries", expansion);
            libraries.Add(Text("Acquire licensed Odin Inspector and Quantum Console through their vendor. Unity and the vendor manage your account, licence, download and import selection."));
            ActionButton(libraries, "Get Odin Inspector", () => NativeAcquisition.Vendor("Odin Inspector"));
            ActionButton(libraries, "Get Quantum Console", () => NativeAcquisition.Vendor("Quantum Console"));
            ActionButton(libraries, "Open Package Manager", NativeAcquisition.MyAssets);
            libraries.Add(Text("In Package Manager choose My Assets, sign in, then select each library's Download and Import actions. Keep its vendor-supported folder paths. After import and compilation, select Check prerequisites."));
            libraries.Add(Text("Complete the vendor's Unity-package prerequisites first. Tested Quantum Console 2.6.7 requires Input System and TextMesh Pro (included in uGUI); its bundled Extras also use Unity's Screen Capture module. Use Unity Package Manager to enable missing vendor prerequisites, then import the library. See the package's Getting Started guide for tested versions. God declares its own dependencies and UPM resolves them."));
            _import = ActionButton(libraries, "Import licensed .unitypackage…", NativeAcquisition.Import);
            libraries.Add(Text("A project already unable to compile may need the manual route: Assets > Import Package > Custom Package. Resolve errors in Unity Console before reopening BigBang."));
            libraries.Add(Text("Steamworks.NET 2025.164.1 is a separate local prerequisite for initial Install God. Add this tested immutable Git source through the action below or Package Manager > Add package from Git URL. The vendor import hook may create sample steam_appid.txt (480) and add STEAMWORKS_NET. These side effects do not enable native Steam or identify your game. Existing differing imports are preserved."));
            var steamSource = new TextField("Steamworks.NET Git source") { value = SteamPrerequisite.Source, isReadOnly = true, multiline = true, name = "bigbang_steam_source" }; libraries.Add(steamSource);
            _steamAdd = ActionButton(libraries, "Add Steamworks.NET", SteamAcquisition.Add);
            _steamAdd.name = "bigbang_add_steamworks";
            _steamReason = Text(""); libraries.Add(_steamReason);
            _steamCheck = ActionButton(libraries, "Check Steamworks.NET", SteamAcquisition.Check);
            _steamCancel = ActionButton(libraries, "Stop undispatched Steam validation", SteamAcquisition.Cancel);
            _steamOperation = Text(""); libraries.Add(_steamOperation);

            var foundation = Card(scroll, "bigbang_source", "3. Get latest source and install", expansion);
            _getSource = ActionButton(foundation, "Get Latest Git Source", () => BigBangService.Controller.GetLatestSource());
            _target = Text("Latest published God: Not checked. Select Get Latest Git Source."); actions.Add(_target);
            _pin = new TextField("God Git source") { name = "bigbang_source_pin", isReadOnly = true, multiline = true }; actions.Add(_pin);
            foundation.Add(Text("After compilation or a script reload, use Get Latest Git Source to retrieve the latest release. Install God checks for a newer release again before downloading."));
            _installed = Text("Existing God: Not checked"); foundation.Add(_installed);
            _install = ActionButton(actions, "Install God", () => BigBangService.Controller.Install()); _install.name = "bigbang_install"; _install.AddToClassList("forge-primary");
            _installReason = Text(""); actions.Add(_installReason);
            _cancel = ActionButton(actions, "Stop undispatched verification", () => BigBangService.Controller.Cancel()); _cancel.name = "bigbang_cancel";
            foundation.Add(Text("An active Unity Package Manager request continues when this window closes. BigBang preserves existing installations and never removes or downgrades God."));

            var continuation = Card(scroll, "bigbang_continuation", "4. Continue", expansion);
            _open = ActionButton(actions, "Open Game Forge God", () => BigBangService.Controller.OpenGod()); _open.name = "bigbang_open"; _open.AddToClassList("forge-primary");
            _openReason = Text(""); actions.Add(_openReason);
            _handoff = Text(""); actions.Add(_handoff);
            continuation.Add(Text("God performs Commandments acquisition through its public API and its own cancel-default four-target confirmation. After local foundation is ready, open God for the separate bootstrap step. Optional project tools belong to Angels and the console belongs to Diagnostics."));
            _foundationStatus = Text(""); _foundationStatus.name = "bigbang_foundation_status"; continuation.Add(_foundationStatus);
            _foundationCheck = ActionButton(continuation, "Check local foundation", () => _foundation.Inspect());
            _foundationUpdate = ActionButton(continuation, "Set up Commandments through God", () => _foundation.Update());
            _foundationOpen = ActionButton(continuation, "Open Commandments in God", () => _foundation.Open());
            _actionError = Text(""); _actionError.name = "bigbang_action_error"; _actionError.style.color = BigBangEditorTheme.Error; actions.Add(_actionError);
            scroll.scrollOffset = offset;
            RefreshView(); _refresh?.Pause(); _refresh = root.schedule.Execute(RefreshView).Every(500);
        }

        private static Label Text(string text, string style = null)
        {
            var label = new Label(text) { enableRichText = false }; label.style.whiteSpace = WhiteSpace.Normal; label.style.flexShrink = 0;
            label.selection.isSelectable = true;
            label.tabIndex = -1;
            if (style != null) label.AddToClassList(style);
            return label;
        }
        private VisualElement Card(VisualElement parent, string id, string title, IReadOnlyDictionary<string, bool> expansion)
        {
            var card = new BigBangSection(id, title, !expansion.TryGetValue(id, out var prior) || prior);
            _sections.Add(id, card); parent.Add(card); return card.Foldout;
        }
        private Button ActionButton(VisualElement parent, string title, Action action)
        {
            var button = new Button(() =>
            {
                try { _localError = ""; action(); } catch (Exception exception) { _localError = "Action failed: " + exception.GetBaseException().Message; }
                RefreshView();
            }) { text = title };
            parent.Add(button); return button;
        }
        private void RefreshView() => RefreshView(BigBangService.Controller);
        internal void RefreshView(InstallationController controller)
        {
            if (_lifetimeEnded || _status == null) return;
            if (controller == null)
            {
                _status.text = "Unavailable"; _details.text = BigBangService.InitializationError;
                foreach (var section in _sections.Values) section.SetStatus("Error", BigBangService.InitializationError);
                foreach (var button in new[] { _check, _getSource, _install, _open, _import, _cancel, _foundationCheck, _foundationUpdate, _foundationOpen, _steamAdd, _steamCheck, _steamCancel }) button?.SetEnabled(false);
                return;
            }
            _foundation ??= new FoundationBridge(RefreshView);
            _foundation.Connect(controller.CanOpen);
            _foundationStatus.text = "Local foundation: " + (_foundation.Ready ? "Ready (" + _foundation.Version + "). " : "Needs check or setup. ") + _foundation.Reason;
            bool foundationAction = controller.CanOpen && !controller.Active && _foundation.Available && !_foundation.Busy && string.IsNullOrEmpty(PrerequisiteChecker.BusyReason());
            _foundationCheck.SetEnabled(foundationAction); _foundationUpdate.SetEnabled(foundationAction); _foundationOpen.SetEnabled(controller.CanOpen && _foundation.Available);
            var record = controller.Record; var readiness = controller.Readiness;
            var latest = controller.SelectedRelease;
            var selected = record.dispatched ? record.target : latest;
            _target.text = latest == null ? "Latest published God: Not checked. Select Get Latest Git Source." :
                "Latest published compatible God: " + latest.version + ".";
            if (record.dispatched && selected != null) _target.text += " Existing installation/operation target: " + selected.version + ". Its exact commit remains fixed.";
            _pin.value = selected?.Source ?? "";
            _status.text = controller.ResolvingRelease ? "Getting latest Git source" : controller.CanOpen && _foundation.Ready ? "Foundation ready" : StageLabel(record.stage);
            _status.style.color = record.stage == INSTALL_STAGE.READY ? BigBangEditorTheme.Green :
                record.stage == INSTALL_STAGE.COMPILATION_FAILED || record.stage == INSTALL_STAGE.INSTALLATION_FAILED ? BigBangEditorTheme.Error :
                record.stage == INSTALL_STAGE.UNKNOWN || record.stage == INSTALL_STAGE.EXISTING_UNSUPPORTED ? BigBangEditorTheme.Warning : BigBangEditorTheme.Text;
            _details.text = record.message ?? "Select Check prerequisites to inspect local readiness.";
            _odin.text = readiness?.OdinDetails ?? "Odin Inspector: Not checked";
            _quantum.text = readiness?.QuantumDetails ?? "Quantum Console: Not checked";
            _steam.text = readiness?.SteamDetails ?? "Steamworks.NET: Not checked";
            _steamOperation.text = SteamAcquisition.Message;
            _steamReason.text = SteamAcquisition.AddReason;
            _steamAdd.SetEnabled(string.IsNullOrEmpty(_steamReason.text));
            _steamCheck.SetEnabled(!controller.Active && !SteamAcquisition.Busy && string.IsNullOrEmpty(PrerequisiteChecker.BusyReason()));
            _steamCancel.SetEnabled(SteamAcquisition.Busy);
            _compilation.text = "Compilation: " + (readiness?.Compilation.ToString() ?? "UNKNOWN") + ". " + readiness?.CompileDetails;
            _installed.text = controller.Installed == null ? "Existing God: " + (record.inventoryKnown ? "Not installed" : "Not checked") : "Existing God: " + controller.Installed.Description;
            string busy = PrerequisiteChecker.BusyReason(); bool idle = string.IsNullOrEmpty(busy);
            _check.SetEnabled(idle && !controller.Active);
            _getSource.SetEnabled(idle && !controller.Active);
            _import.SetEnabled(idle && !controller.Active);
            _install.SetEnabled(idle && controller.CanInstall); _open.SetEnabled(idle && controller.CanOpen);
            _install.text = record.dispatched && record.stage != INSTALL_STAGE.READY ? "Retry God installation" : "Install God";
            _installReason.text = idle ? controller.InstallReason : busy;
            _openReason.text = idle ? controller.OpenReason : busy;
            _cancel.SetEnabled(controller.Active && (record.requestCompleted || record.stage == INSTALL_STAGE.CHECKING));
            _handoff.text = record.handoffError ?? "";
            _actionError.text = !string.IsNullOrEmpty(_localError) ? _localError : controller.StorageError ?? "";
            _sections["bigbang_prerequisites"].SetStatus(readiness == null ? "Not checked" : readiness.Compilation == COMPILE_STATE.FAILED ? "Error" : !string.IsNullOrEmpty(readiness.BlockReason) ? "Warning" : "Information", readiness == null ? "Select Check prerequisites." : string.IsNullOrEmpty(readiness.BlockReason) ? "The last local prerequisite check is available." : readiness.BlockReason);
            _sections["bigbang_libraries"].SetStatus(readiness == null ? "Not checked" : !readiness.Odin || !readiness.Quantum || !readiness.Steam ? "Warning" : "Information", readiness == null ? "Technical availability has not been checked; acquisition stays explicit." : !readiness.Odin || !readiness.Quantum || !readiness.Steam ? "Read the individual local availability reasons inside this section." : "Local technical availability is recorded; licence ownership is not inferred.");
            _sections["bigbang_source"].SetStatus(record.stage == INSTALL_STAGE.INSTALLATION_FAILED || !string.IsNullOrEmpty(controller.StorageError) ? "Error" : selected == null ? "Not checked" : record.stage == INSTALL_STAGE.UNKNOWN || record.stage == INSTALL_STAGE.EXISTING_UNSUPPORTED ? "Warning" : "Information", !string.IsNullOrEmpty(controller.StorageError) ? controller.StorageError : selected == null ? "Get Latest Git Source is explicit; no source lookup occurs on opening." : record.message ?? "The immutable selected source is displayed beside the operation controls.");
            _sections["bigbang_continuation"].SetStatus(!string.IsNullOrEmpty(record.handoffError) ? "Error" : controller.CanOpen ? "Information" : record.stage == INSTALL_STAGE.COMPILATION_FAILED ? "Error" : "Not checked", !string.IsNullOrEmpty(record.handoffError) ? record.handoffError : controller.CanOpen ? "Verified God handoff is available explicitly." : controller.OpenReason);
        }
        internal static string StageLabel(INSTALL_STAGE stage)
        {
            switch (stage)
            {
                case INSTALL_STAGE.INSTALLING: return "Installing God";
                case INSTALL_STAGE.VALIDATING: return "Installed - validating";
                case INSTALL_STAGE.COMPILATION_FAILED: return "Installed - compilation failed";
                case INSTALL_STAGE.INSTALLATION_FAILED: return "Installation failed";
                case INSTALL_STAGE.UNKNOWN: return "Outcome unknown - check required";
                case INSTALL_STAGE.READY: return "God installed and compiled";
                case INSTALL_STAGE.CHECKING: return "Checking prerequisites";
                case INSTALL_STAGE.PREREQUISITES: return "Prepare prerequisites";
                case INSTALL_STAGE.CANCELLED: return "Verification stopped";
                case INSTALL_STAGE.EXISTING_UNSUPPORTED: return "Existing God preserved";
                default: return "Not checked";
            }
        }
    }
}
