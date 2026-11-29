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
        private Label _status, _details, _odin, _quantum, _compatibility, _compilation, _installed, _installReason, _openReason, _handoff, _actionError;
        private Button _check, _getSource, _install, _open, _import, _cancel, _foundationCheck, _foundationUpdate, _foundationOpen;
        private IVisualElementScheduledItem _refresh;
        private string _localError;
        private Label _target, _progress;
        private TextField _pin;
        private readonly Dictionary<string, BigBangSection> _sections = new Dictionary<string, BigBangSection>();
        private ScrollView _scroll;
        private bool _subscribed, _lifetimeEnded;
        private FoundationBridge _foundation;
        private Label _foundationStatus;
        private Label _steam, _steamOperation, _steamReason;
        private Label _cancelReason;
        private VisualElement _errorRow;
        private Button _steamAdd, _steamCheck, _steamCancel;

        /// <summary>Opens or reuses the BigBang window, preserving an existing arrangement.</summary>
        [MenuItem("Tools/Geurts Game Forge/BigBang")]
        public static void Open() => BigBangEditorTheme.OpenWindow<BigBangWindow>(new Vector2(360, 300), "BigBang");

        /// <summary>Subscribes the window to installer changes and Editor shutdown boundaries.</summary>
        private void OnEnable()
        {
            _lifetimeEnded = false; _foundation ??= new FoundationBridge(RefreshView); if (_subscribed) return; _subscribed = true;
            BigBangService.Changed += RefreshView;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.quitting += Release;
        }
        /// <summary>Releases the window's refresh and bridge resources when it closes.</summary>
        private void OnDisable() => Release();
        /// <summary>Stops pending refreshes and withdraws the window's service subscriptions.</summary>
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
            var scroll = new ScrollView { name = "bigbang_form" }; _scroll = scroll;
            scroll.AddToClassList("forge-scroll"); scroll.style.flexGrow = 1; scroll.style.minHeight = 0; root.Add(scroll);
            var header = new VisualElement(); header.AddToClassList("forge-header"); scroll.Add(header);
            header.Add(Text("Geurts Game Forge", "forge-eyebrow"));
            header.Add(Text("BigBang", "forge-title"));
            header.Add(Text("Complete the steps in order to prepare and install Geurts Game Forge God."));
            header.Add(Text("Red: action required. Orange: waiting or checking. Green: verified complete.", "forge-muted"));
            _progress = Text(""); _progress.name = "bigbang_step_progress"; header.Add(_progress);
            _status = Text("Not checked"); header.Add(_status);
            _details = Text(""); _details.name = "bigbang_operation_message"; header.Add(_details);
            var actions = new VisualElement { name = "bigbang_operation_controls" }; actions.AddToClassList("forge-card"); scroll.Add(actions);
            _cancel = ActionButton(actions, "Stop undispatched verification", () => BigBangService.Controller.Cancel()); _cancel.name = "bigbang_cancel";
            _cancelReason = Text(""); _cancelReason.name = "bigbang_cancel_reason"; actions.Add(_cancelReason);
            _errorRow = new VisualElement(); _errorRow.style.flexDirection = FlexDirection.Row; _errorRow.style.flexShrink = 0; actions.Add(_errorRow);
            var errorIcon = new Image { image = EditorGUIUtility.IconContent("console.erroricon.sml").image, name = "bigbang_action_error_icon" };
            errorIcon.style.width = errorIcon.style.height = 16; errorIcon.style.flexShrink = 0; errorIcon.style.marginRight = BigBangEditorTheme.RowGap; _errorRow.Add(errorIcon);
            _actionError = Text(""); _actionError.name = "bigbang_action_error"; _actionError.style.color = BigBangEditorTheme.Error;
            _actionError.style.flexShrink = 1; _actionError.style.minWidth = 0; _errorRow.Add(_actionError); _errorRow.style.display = DisplayStyle.None;

            var help = new Foldout { text = "Help", value = false, name = "bigbang_help" };
            help.Add(Text("BigBang is an independent installer. Odin Inspector, Quantum Console and the Steam API through Steamworks.NET are mandatory. Follow steps 1–3 to install and verify them, step 4 to get the latest released God source, step 5 to install God and step 6 to continue. An existing God installation is preserved, but Steam API verification is also required for BigBang's handoff. Local verification requires no Steam client, account or game App ID. Opening Help stays offline and changes nothing."));
            scroll.Add(help);
            var crunch = ActionButton(help, "Open BigCrunch — uninstall Forge", BigCrunchWindow.Open); crunch.style.color = BigBangEditorTheme.Error;
            var libraries = Card(scroll, "bigbang_libraries", "1. Install required libraries", expansion);
            libraries.Add(Text("Required: Odin Inspector and Quantum Console. If both are already installed, continue to step 2. Unity and the vendor manage your account, licence, download and import selection."));
            ActionButton(libraries, "Get Odin Inspector", () => NativeAcquisition.Vendor("Odin Inspector"));
            ActionButton(libraries, "Get Quantum Console", () => NativeAcquisition.Vendor("Quantum Console"));
            ActionButton(libraries, "Open Package Manager", NativeAcquisition.MyAssets);
            libraries.Add(Text("In Package Manager choose My Assets, sign in, then select each library's Download and Import actions. Keep its vendor-supported folder paths. Step 3 verifies the imported libraries and compilation."));
            libraries.Add(Text("Complete the vendor's Unity-package prerequisites first. Tested Quantum Console 2.6.7 requires Input System and TextMesh Pro (included in uGUI); its bundled Extras also use Unity's Screen Capture module. Use Unity Package Manager to enable missing vendor prerequisites, then import the library. See the package's Getting Started guide for tested versions. God declares its own dependencies and UPM resolves them."));
            var compatibilitySetup = ActionButton(libraries.parent, "Set up Compatibility", BeginCompatibility);
            compatibilitySetup.name = "bigbang_compatibility_setup";
            libraries.Add(Text("Begin with Set up Compatibility before importing libraries. It checks local prerequisites and opens their central preparation tool; changes require separate explicit actions."));
            _import = ActionButton(libraries, "Import licensed .unitypackage…", NativeAcquisition.Import);
            libraries.Add(Text("A project already unable to compile may need the manual route: Assets > Import Package > Custom Package. Resolve errors in Unity Console before reopening BigBang."));
            var steam = Card(scroll, "bigbang_steam", "2. Install required Steam API", expansion);
            steam.Add(Text("Required: Steamworks.NET 2025.164.1 supplies the managed Steam API and Windows x64 native-plugin files. It must be verified before Install God or BigBang's existing-God handoff. If it is already installed, use Check Steamworks.NET."));
            steam.Add(Text("Add the tested Git source below. No Steam client, login or App ID is required for this local check. The vendor import may create sample steam_appid.txt (480) and add STEAMWORKS_NET; these do not enable Steam or identify your game. Existing differing imports are preserved."));
            var steamSource = new TextField("Required Steam API Git source") { value = SteamPrerequisite.Source, isReadOnly = true, multiline = true, name = "bigbang_steam_source" };
            steamSource.AddToClassList("forge-field-stacked"); steam.Add(steamSource);
            _steamAdd = ActionButton(steam, "Add Steamworks.NET", SteamAcquisition.Add);
            _steamAdd.name = "bigbang_add_steamworks";
            _steamReason = Text(""); steam.Add(_steamReason);
            _steamCheck = ActionButton(steam, "Check Steamworks.NET", SteamAcquisition.Check);
            _steamCancel = ActionButton(steam, "Stop undispatched Steam validation", SteamAcquisition.Cancel);
            _steamOperation = Text(""); steam.Add(_steamOperation);

            var prerequisites = Card(scroll, "bigbang_prerequisites", "3. Verify all prerequisites", expansion);
            prerequisites.Add(Text("Supported host: Windows / Unity " + UnityVersion.Minimum + " or newer. Your Editor: " + Application.unityVersion));
            prerequisites.Add(Text("After steps 1 and 2, check the required APIs and successful project compilation. Resolve any red result before continuing."));
            prerequisites.Add(Text("Prepare compatible prerequisites explicitly before installing God. Compatibility owns source preparation and separately confirmed native API-profile changes."));
            _compatibility = Text("Compatibility: Not checked"); prerequisites.Add(_compatibility);
            _check = ActionButton(prerequisites, "Check prerequisites", () => BigBangService.Controller.Check());
            _odin = Text("Odin Inspector: Not checked"); prerequisites.Add(_odin);
            _quantum = Text("Quantum Console: Not checked"); prerequisites.Add(_quantum);
            _steam = Text("Required Steam API: Not checked"); prerequisites.Add(_steam);
            _compilation = Text("Compilation: Unknown"); prerequisites.Add(_compilation);

            var source = Card(scroll, "bigbang_source", "4. Get latest God source", expansion);
            source.Add(Text("Get the latest compatible published God release from its official Git repository. The selected source stays visible below. After a script reload, get it again. Install God checks for a newer release immediately before downloading."));
            _getSource = ActionButton(source.parent, "Get Latest Git Source", () => BigBangService.Controller.GetLatestSource());
            _target = Text("Latest published God: Not checked. Select Get Latest Git Source."); source.parent.Add(_target);
            _pin = new TextField("God Git source") { name = "bigbang_source_pin", isReadOnly = true, multiline = true };
            _pin.AddToClassList("forge-field-stacked"); source.parent.Add(_pin);
            var foundation = Card(scroll, "bigbang_installation", "5. Install and verify God", expansion);
            _installed = Text("Existing God: Not checked"); foundation.Add(_installed);
            _install = ActionButton(foundation.parent, "Install God", () => BigBangService.Controller.Install()); _install.name = "bigbang_install"; _install.AddToClassList("forge-primary");
            _installReason = Text(""); foundation.parent.Add(_installReason);
            foundation.Add(Text("An active Unity Package Manager request continues when this window closes. BigBang preserves existing installations and never removes or downgrades God."));

            var continuation = Card(scroll, "bigbang_continuation", "6. Continue with God", expansion);
            _open = ActionButton(continuation.parent, "Open Game Forge God", () => BigBangService.Controller.OpenGod()); _open.name = "bigbang_open"; _open.AddToClassList("forge-primary");
            _openReason = Text(""); continuation.parent.Add(_openReason);
            _handoff = Text(""); continuation.parent.Add(_handoff);
            continuation.Add(Text("God performs Commandments acquisition through its public API and its own cancel-default four-target confirmation. After local foundation is ready, open God for the separate bootstrap step. Optional project tools belong to Angels and the console belongs to Diagnostics."));
            _foundationStatus = Text(""); _foundationStatus.name = "bigbang_foundation_status"; continuation.Add(_foundationStatus);
            _foundationCheck = ActionButton(continuation, "Check local foundation", () => _foundation.Inspect());
            _foundationUpdate = ActionButton(continuation, "Set up Commandments through God", () => _foundation.Update());
            _foundationOpen = ActionButton(continuation, "Open Commandments in God", () => _foundation.Open());
            scroll.scrollOffset = offset;
            RefreshView(); _refresh?.Pause(); _refresh = root.schedule.Execute(RefreshView).Every(500);
        }

        /// <summary>Creates a selectable, wrapped label using the maintained spacing tokens.</summary>
        /// <param name="text">The explanation shown in the selectable label.</param>
        /// <param name="style">The optional shared CSS class for the label.</param>
        /// <returns>The configured label for the setup view.</returns>
        private static Label Text(string text, string style = null)
        {
            var label = new Label(text) { enableRichText = false }; label.style.whiteSpace = WhiteSpace.Normal; label.style.flexShrink = 0;
            label.style.minWidth = 0; label.style.marginBottom = BigBangEditorTheme.RowGap;
            label.selection.isSelectable = true;
            label.tabIndex = -1;
            if (style != null) label.AddToClassList(style);
            return label;
        }
        /// <summary>Adds an owned workflow step and restores its saved expansion choice.</summary>
        /// <param name="parent">The view receiving the new workflow section or action.</param>
        /// <param name="id">The stable identity of the selected step or package.</param>
        /// <param name="title">The visible step or action title.</param>
        /// <param name="expansion">Previously observed foldout states keyed by stable step identity.</param>
        /// <returns>The step's foldout receiving its controls.</returns>
        private VisualElement Card(VisualElement parent, string id, string title, IReadOnlyDictionary<string, bool> expansion)
        {
            var card = new BigBangSection(id, title, !expansion.TryGetValue(id, out var prior) || prior);
            _sections.Add(id, card); parent.Add(card); return card.Foldout;
        }
        /// <summary>Starts the user-requested central preflight and opens its preparation UI before dependent package installation.</summary>
        private void BeginCompatibility()
        {
            var report = Geurts.GameForge.Compatibility.Editor.CompatibilityPreflight.InspectInstalledPrerequisites();
            _compatibility.text = string.Join(" ", report.Findings ?? Array.Empty<string>());
            Geurts.GameForge.Compatibility.Editor.CompatibilityWindow.Open();
        }

        /// <summary>Adds an explicit setup action and presents its result through the retained window.</summary>
        /// <param name="parent">The view receiving the new workflow section or action.</param>
        /// <param name="title">The visible step or action title.</param>
        /// <param name="action">The explicit callback invoked by the setup button.</param>
        /// <returns>The attached action button.</returns>
        private Button ActionButton(VisualElement parent, string title, Action action)
        {
            var button = new Button(() =>
            {
                try { _localError = ""; action(); } catch (Exception exception) { _localError = "Action failed: " + exception.GetBaseException().Message; }
                RefreshView();
            }) { text = title };
            parent.Add(button); return button;
        }
        /// <summary>Refreshes the window using the shared installer controller.</summary>
        private void RefreshView() => RefreshView(BigBangService.Controller);
        /// <summary>Projects the controller and current host availability into the existing setup controls.</summary>
        /// <param name="controller">The installation or removal controller driven by this operation.</param>
        internal void RefreshView(InstallationController controller)
        {
            if (_lifetimeEnded || _status == null) return;
            if (controller == null)
            {
                _status.text = "Unavailable"; _details.text = BigBangService.InitializationError;
                _progress.text = "Setup unavailable. Resolve the initialization error below.";
                foreach (var section in _sections.Values) section.SetStatus("Error", BigBangService.InitializationError);
                foreach (var button in new[] { _check, _getSource, _install, _open, _import, _cancel, _foundationCheck, _foundationUpdate, _foundationOpen, _steamAdd, _steamCheck, _steamCancel }) button?.SetEnabled(false);
                return;
            }
            _foundation ??= new FoundationBridge(RefreshView);
            _foundation.Connect(controller.CanOpen);
            string busy = PrerequisiteChecker.BusyReason();
            bool idle = string.IsNullOrEmpty(busy);
            _foundationStatus.text = "Local foundation: " + (_foundation.Ready ? "Ready (" + _foundation.Version + "). " : "Needs check or setup. ") + _foundation.Reason;
            bool foundationAction = controller.CanOpen && !controller.Active && _foundation.Available && !_foundation.Busy && idle;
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
            _compatibility.text = readiness?.CompatibilityDetails ?? "Compatibility: Not checked";
            _odin.text = readiness?.OdinDetails ?? "Odin Inspector: Not checked";
            _quantum.text = readiness?.QuantumDetails ?? "Quantum Console: Not checked";
            _steam.text = readiness?.SteamDetails ?? "Steamworks.NET: Not checked";
            _steamOperation.text = SteamAcquisition.Message;
            _steamReason.text = SteamAcquisition.AddReason;
            _steamAdd.SetEnabled(string.IsNullOrEmpty(_steamReason.text));
            bool steamBusy = SteamAcquisition.Busy;
            _steamCheck.SetEnabled(!controller.Active && !steamBusy && idle);
            _steamCancel.SetEnabled(steamBusy);
            _compilation.text = "Compilation: " + (readiness?.Compilation.ToString() ?? "UNKNOWN") + ". " + readiness?.CompileDetails;
            _installed.text = controller.Installed == null ? "Existing God: " + (record.inventoryKnown ? "Not installed" : "Not checked") : "Existing God: " + controller.Installed.Description;
            _check.SetEnabled(idle && !controller.Active);
            _getSource.SetEnabled(idle && !controller.Active);
            _import.SetEnabled(idle && !controller.Active);
            _install.SetEnabled(idle && controller.CanInstall); _open.SetEnabled(idle && controller.CanOpen);
            _install.text = record.dispatched && record.stage != INSTALL_STAGE.READY ? "Retry God installation" : "Install God";
            _installReason.text = idle ? controller.InstallReason : busy;
            _openReason.text = idle ? controller.OpenReason : busy;
            _cancel.SetEnabled(controller.Active && (record.requestCompleted || record.stage == INSTALL_STAGE.CHECKING));
            _cancel.style.display = controller.Active ? DisplayStyle.Flex : DisplayStyle.None;
            _cancelReason.text = controller.ResolvingRelease ? "Wait for the Git source check to return. This view does not expose cancellation for that lookup." :
                record.dispatched && !record.requestCompleted ? "The dispatched Unity package request cannot be cancelled. It continues if this window closes." : "This check has no cancellable work at its current stage. Wait for it to return.";
            _cancelReason.style.display = controller.Active && !_cancel.enabledSelf ? DisplayStyle.Flex : DisplayStyle.None;
            _handoff.text = record.handoffError ?? "";
            _actionError.text = !string.IsNullOrEmpty(_localError) ? _localError : controller.StorageError ?? "";
            _actionError.style.display = string.IsNullOrEmpty(_actionError.text) ? DisplayStyle.None : DisplayStyle.Flex;
            _errorRow.style.display = _actionError.style.display;
            Color operationBorder = string.IsNullOrEmpty(_actionError.text) ? BigBangEditorTheme.Border : BigBangEditorTheme.Error;
            _cancel.parent.style.borderTopColor = _cancel.parent.style.borderRightColor = _cancel.parent.style.borderBottomColor = _cancel.parent.style.borderLeftColor = operationBorder;
            _cancel.parent.style.display = controller.Active || !string.IsNullOrEmpty(_actionError.text) ? DisplayStyle.Flex : DisplayStyle.None;
            RefreshSteps(controller, steamBusy, _steamOperation.text);
        }
        /// <summary>Updates all six step summaries and derives progress from their actual states.</summary>
        /// <param name="controller">The installation or removal controller driven by this operation.</param>
        /// <param name="steamBusy">Whether an owned Steam package request is currently busy.</param>
        /// <param name="steamMessage">The observed text for the current Steam prerequisite operation.</param>
        private void RefreshSteps(InstallationController controller, bool steamBusy, string steamMessage)
        {
            var readiness = controller.Readiness; var record = controller.Record;
            bool librariesReady = readiness != null && readiness.Odin && readiness.Quantum;
            _sections["bigbang_libraries"].SetStepStatus(readiness == null ? STEP_STATE.PENDING : librariesReady ? STEP_STATE.COMPLETE : STEP_STATE.ACTION_REQUIRED,
                readiness == null ? "Not checked. Install the required libraries, then verify in step 3." : librariesReady ? "Required Odin Inspector and Quantum Console APIs are available. Licence ownership is not inferred." : "Install or repair the required libraries. Step 3 shows each library's reason.");
            _sections["bigbang_steam"].SetStepStatus(steamBusy || readiness == null ? STEP_STATE.PENDING : readiness.Steam ? STEP_STATE.COMPLETE : STEP_STATE.ACTION_REQUIRED,
                steamBusy ? steamMessage : readiness == null ? "Not checked. Add or check the required Steam API, then verify in step 3." : readiness.Steam ? "Required Steam API and Windows x64 plugin files are verified locally. No native session is implied." : readiness.SteamDetails ?? "Steam API is required. Add Steamworks.NET and check prerequisites.");
            bool prerequisiteFailure = readiness != null && (!readiness.SupportedHost || !readiness.SupportedUnity || !librariesReady || !readiness.Steam || readiness.Compilation == COMPILE_STATE.FAILED);
            bool prerequisitesReady = readiness != null && readiness.SupportedHost && readiness.SupportedUnity && librariesReady && readiness.Steam && readiness.Compilation == COMPILE_STATE.SUCCEEDED && string.IsNullOrEmpty(readiness.BusyReason);
            _sections["bigbang_prerequisites"].SetStepStatus(prerequisiteFailure ? STEP_STATE.ACTION_REQUIRED : prerequisitesReady ? STEP_STATE.COMPLETE : STEP_STATE.PENDING,
                readiness == null ? "Not checked. Select Check prerequisites after steps 1 and 2." : prerequisitesReady ? "All required local APIs and successful project compilation are verified." : readiness.BlockReason);
            bool sourceFailure = controller.SelectedRelease == null && (record.stage == INSTALL_STAGE.UNKNOWN || record.stage == INSTALL_STAGE.INSTALLATION_FAILED);
            _sections["bigbang_source"].SetStepStatus(controller.ResolvingRelease ? STEP_STATE.PENDING : sourceFailure ? STEP_STATE.ACTION_REQUIRED : controller.SelectedRelease != null ? STEP_STATE.COMPLETE : STEP_STATE.PENDING,
                controller.ResolvingRelease ? "Getting the latest compatible published release." : sourceFailure ? record.message : controller.SelectedRelease != null ? "Latest compatible published God " + controller.SelectedRelease.version + " is verified. The Git source is shown below." : "Not checked. Select Get Latest Git Source; opening this window stays offline.");
            bool installationFailure = record.stage == INSTALL_STAGE.INSTALLATION_FAILED || record.stage == INSTALL_STAGE.COMPILATION_FAILED || record.stage == INSTALL_STAGE.EXISTING_UNSUPPORTED || !string.IsNullOrEmpty(controller.StorageError);
            _sections["bigbang_installation"].SetStepStatus(installationFailure ? STEP_STATE.ACTION_REQUIRED : controller.CanOpen ? STEP_STATE.COMPLETE : STEP_STATE.PENDING,
                !string.IsNullOrEmpty(controller.StorageError) ? controller.StorageError : installationFailure ? record.message : controller.CanOpen ? "God installation, source and compilation are verified." : controller.Active ? record.message : controller.CanInstall ? "Ready to install. Select Install God below." : controller.InstallReason);
            bool handoffFailure = !string.IsNullOrEmpty(record.handoffError);
            _sections["bigbang_continuation"].SetStepStatus(handoffFailure ? STEP_STATE.ACTION_REQUIRED : controller.CanOpen && _foundation.Ready ? STEP_STATE.COMPLETE : STEP_STATE.PENDING,
                handoffFailure ? "Error: " + record.handoffError : controller.CanOpen && _foundation.Ready ? "God and local Commandments are ready. Open Game Forge God to continue." : controller.CanOpen ? "Check the local foundation or set up Commandments through God's separate confirmation." : controller.OpenReason);
            int complete = 0;
            BigBangSection next = null;
            foreach (var section in _sections.Values)
            {
                if (section.State == STEP_STATE.COMPLETE) complete++;
                else next ??= section;
            }
            _progress.text = complete + " of " + _sections.Count + " steps verified complete." + (next == null ? " Setup is ready." : " Next: " + next.Foldout.text + ".");
        }
        /// <summary>Returns the accessible user-facing text for a recorded installation stage.</summary>
        /// <param name="stage">The current operation stage.</param>
        /// <returns>The stage caption used by the status label.</returns>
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
