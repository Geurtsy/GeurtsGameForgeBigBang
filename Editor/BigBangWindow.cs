// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Explicit prerequisite, installation and God handoff actions; opening this window performs local display only.</summary>
    public sealed class BigBangWindow : EditorWindow
    {
        private Label _status, _details, _odin, _quantum, _compilation, _installed, _installReason, _openReason, _handoff, _actionError;
        private Button _check, _getSource, _install, _open, _import, _cancel;
        private IVisualElementScheduledItem _refresh;
        private string _localError;
        private Label _target;
        private TextField _pin;

        /// <summary>Opens or reuses the BigBang window, preserving an existing arrangement.</summary>
        [MenuItem("Tools/Geurts Game Forge/BigBang")]
        public static void Open() => BigBangEditorTheme.OpenWindow<BigBangWindow>(new Vector2(360, 300), "BigBang");

        private void OnEnable() { BigBangService.Changed += RefreshView; }
        private void OnDisable() { BigBangService.Changed -= RefreshView; _refresh?.Pause(); }

        /// <summary>Builds the local UI without starting checks, downloads, imports or installations.</summary>
        public void CreateGUI()
        {
            var root = rootVisualElement; root.Clear(); BigBangEditorTheme.ApplyToolkit(root);
            var header = new VisualElement(); header.AddToClassList("forge-header"); root.Add(header);
            header.Add(Text("Geurts Game Forge", "forge-eyebrow"));
            header.Add(Text("BigBang", "forge-title"));
            header.Add(Text("Prepare the required libraries and install Geurts Game Forge God."));
            _status = Text("Not checked"); header.Add(_status);
            _details = Text(""); header.Add(_details);
            var scroll = new ScrollView(); scroll.style.flexGrow = 1; scroll.style.paddingLeft = 14; scroll.style.paddingRight = 14; root.Add(scroll);
            var operationDetails = new Foldout { text = "Operation details", value = false };
            _details.RemoveFromHierarchy(); operationDetails.Add(_details); scroll.Add(operationDetails);

            var prerequisites = Card(scroll, "1. Check prerequisites");
            prerequisites.Add(Text("Supported host: Windows / Unity 6000.6.3f1. Your Editor: " + Application.unityVersion));
            _check = ActionButton(prerequisites, "Check prerequisites", () => BigBangService.Controller.Check());
            _odin = Text("Odin Inspector: Not checked"); prerequisites.Add(_odin);
            _quantum = Text("Quantum Console: Not checked"); prerequisites.Add(_quantum);
            _compilation = Text("Compilation: Unknown"); prerequisites.Add(_compilation);

            var libraries = Card(scroll, "2. Prepare libraries");
            libraries.Add(Text("Acquire licensed Odin Inspector and Quantum Console through their vendor. Unity and the vendor manage your account, licence, download and import selection."));
            ActionButton(libraries, "Get Odin Inspector", () => NativeAcquisition.Vendor("Odin Inspector"));
            ActionButton(libraries, "Get Quantum Console", () => NativeAcquisition.Vendor("Quantum Console"));
            ActionButton(libraries, "Open Package Manager", NativeAcquisition.MyAssets);
            libraries.Add(Text("In Package Manager choose My Assets, sign in, then select each library's Download and Import actions. Keep its vendor-supported folder paths. After import and compilation, select Check prerequisites."));
            libraries.Add(Text("Complete the vendor's Unity-package prerequisites first. Tested Quantum Console 2.6.7 requires Input System and TextMesh Pro (included in uGUI); its bundled Extras also use Unity's Screen Capture module. Use Unity Package Manager to enable missing vendor prerequisites, then import the library. See the package's Getting Started guide for tested versions. God declares its own dependencies and UPM resolves them."));
            _import = ActionButton(libraries, "Import licensed .unitypackage…", NativeAcquisition.Import);
            libraries.Add(Text("A project already unable to compile may need the manual route: Assets > Import Package > Custom Package. Resolve errors in Unity Console before reopening BigBang."));

            var foundation = Card(scroll, "3. Get latest source and install");
            _getSource = ActionButton(foundation, "Get Latest Git Source", () => BigBangService.Controller.GetLatestSource());
            _target = Text("Latest published God: Not checked. Select Get Latest Git Source."); foundation.Add(_target);
            _pin = new TextField("God Git source") { isReadOnly = true, multiline = true }; foundation.Add(_pin);
            foundation.Add(Text("After compilation or a script reload, use Get Latest Git Source to retrieve the latest release. Install God checks for a newer release again before downloading."));
            _installed = Text("Existing God: Not checked"); foundation.Add(_installed);
            _install = ActionButton(foundation, "Install God", () => BigBangService.Controller.Install()); _install.AddToClassList("forge-primary");
            _installReason = Text(""); foundation.Add(_installReason);
            _cancel = ActionButton(foundation, "Stop undispatched verification", () => BigBangService.Controller.Cancel());
            foundation.Add(Text("An active Unity Package Manager request continues when this window closes. BigBang preserves existing installations and never removes or downgrades God."));

            var continuation = Card(scroll, "4. Continue");
            _open = ActionButton(continuation, "Open Game Forge God", () => BigBangService.Controller.OpenGod()); _open.AddToClassList("forge-primary");
            _openReason = Text(""); continuation.Add(_openReason);
            _handoff = Text(""); continuation.Add(_handoff);
            continuation.Add(Text("In God 0.29.0 or newer, open the built-in Commandments view and use its separately confirmed content update. Update older God through God first; update any installed old Companion to its passive 0.15.0 adapter. BigBang does not acquire content. Game scenes and project setup remain later God-owned actions."));
            _actionError = Text(""); _actionError.style.color = BigBangEditorTheme.Error; scroll.Add(_actionError);
            RefreshView(); _refresh?.Pause(); _refresh = root.schedule.Execute(RefreshView).Every(500);
        }

        private static Label Text(string text, string style = null)
        {
            var label = new Label(text) { enableRichText = false }; label.style.whiteSpace = WhiteSpace.Normal;
            label.selection.isSelectable = true;
            label.tabIndex = -1;
            if (style != null) label.AddToClassList(style);
            return label;
        }
        private static VisualElement Card(VisualElement parent, string title)
        {
            var card = new VisualElement(); card.AddToClassList("forge-card"); parent.Add(card);
            var label = Text(title); label.style.unityFontStyleAndWeight = FontStyle.Bold; label.style.marginBottom = 8; card.Add(label);
            return card;
        }
        private Button ActionButton(VisualElement parent, string title, Action action)
        {
            var button = new Button(() =>
            {
                try { _localError = ""; action(); } catch (Exception exception) { _localError = "Action failed: " + exception.Message; }
                RefreshView();
            }) { text = title };
            parent.Add(button); return button;
        }
        private void RefreshView()
        {
            if (_status == null) return;
            var controller = BigBangService.Controller;
            if (controller == null)
            {
                _status.text = "Unavailable"; _details.text = BigBangService.InitializationError;
                foreach (var button in new[] { _check, _getSource, _install, _open, _import, _cancel }) button?.SetEnabled(false);
                return;
            }
            var record = controller.Record; var readiness = controller.Readiness;
            var latest = controller.SelectedRelease;
            var selected = record.dispatched ? record.target : latest;
            _target.text = latest == null ? "Latest published God: Not checked. Select Get Latest Git Source." :
                "Latest published compatible God: " + latest.version + ".";
            if (record.dispatched && selected != null) _target.text += " Existing installation/operation target: " + selected.version + ". Its exact commit remains fixed.";
            _pin.value = selected?.Source ?? "";
            _status.text = controller.ResolvingRelease ? "Getting latest Git source" : StageLabel(record.stage);
            _status.style.color = record.stage == INSTALL_STAGE.READY ? BigBangEditorTheme.Green :
                record.stage == INSTALL_STAGE.COMPILATION_FAILED || record.stage == INSTALL_STAGE.INSTALLATION_FAILED ? BigBangEditorTheme.Error :
                record.stage == INSTALL_STAGE.UNKNOWN || record.stage == INSTALL_STAGE.EXISTING_UNSUPPORTED ? BigBangEditorTheme.Warning : BigBangEditorTheme.Text;
            _details.text = record.message ?? "Select Check prerequisites to inspect local readiness.";
            _odin.text = readiness?.OdinDetails ?? "Odin Inspector: Not checked";
            _quantum.text = readiness?.QuantumDetails ?? "Quantum Console: Not checked";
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
                case INSTALL_STAGE.READY: return "God ready";
                case INSTALL_STAGE.CHECKING: return "Checking prerequisites";
                case INSTALL_STAGE.PREREQUISITES: return "Prepare prerequisites";
                case INSTALL_STAGE.CANCELLED: return "Verification stopped";
                case INSTALL_STAGE.EXISTING_UNSUPPORTED: return "Existing God preserved";
                default: return "Not checked";
            }
        }
    }
}
