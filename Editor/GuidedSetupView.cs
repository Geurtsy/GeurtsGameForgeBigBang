// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Plain-language reviewed setup, adoption choices and local Help on the existing BigBang surface.</summary>
    internal sealed class GuidedSetupView : VisualElement, IDisposable
    {
        private readonly Label _status, _message, _review, _technical;
        private readonly Toggle _existing, _documentation, _scenes, _screenCapture;
        private readonly Button _start, _approve, _resume, _stop, _import;
        private readonly VisualElement _choices;
        private readonly HelpBox _finding;

        /// <summary>Builds local controls; it does not inspect a remote source or start setup.</summary>
        internal GuidedSetupView()
        {
            name = "guided_setup"; AddToClassList("forge-card");
            Add(Label("Guided setup", "forge-heading"));
            Add(Label("Start setup, review its effects, then let it prepare your selected foundation. It pauses for your licensed imports and required confirmations."));
            _status = Label("Not started"); _status.name = "guided_setup_status"; Add(_status);
            _message = Label(""); _message.name = "guided_setup_message"; Add(_message);
            _finding = new HelpBox("", HelpBoxMessageType.Info); Add(_finding);
            var choices = new Foldout { text = "Setup choices", value = true }; Add(choices); _choices = choices;
            _existing = new Toggle("Adopt into an existing game") { value = true }; choices.Add(_existing);
            choices.Add(Label("Existing-game mode preserves startup by default. It does not migrate saves, replace networking or prove compatibility with your game. Choose new-project mode only for an empty project."));
            _documentation = new Toggle("Acquire complete managed documentation") { value = true }; choices.Add(_documentation);
            _scenes = new Toggle("Create or repair the basic starting scenes") { value = false }; choices.Add(_scenes);
            _screenCapture = new Toggle("Prepare Screen Capture for the vendor's optional Extras") { value = false }; choices.Add(_screenCapture);
            choices.Add(Label("Input System, uGUI/TextMesh Pro and the supported Steam API are prepared when missing. Existing incompatible packages need a separate reviewed change. Keep vendor-supported import choices; Extras may need Screen Capture."));
            _existing.RegisterValueChangedCallback(change => { if (!change.newValue) { _scenes.value = true; _documentation.value = true; } else _scenes.value = false; });
            _scenes.RegisterValueChangedCallback(change => { if (change.newValue) _documentation.value = true; });
            _documentation.RegisterValueChangedCallback(change => { if (!change.newValue) _scenes.value = false; });
            _start = Button("Start setup", () => GuidedSetupService.Start(_existing.value, _documentation.value, _scenes.value, _screenCapture.value)); Add(_start);
            var review = new Foldout { text = "Proposed effects", value = true }; _review = Label(""); review.Add(_review); Add(review);
            _approve = Button("Approve setup", () => GuidedSetupService.Controller.Approve()); _approve.AddToClassList("forge-primary"); Add(_approve);
            _resume = Button("Resume / inspect interrupted setup", () => GuidedSetupService.Controller.Resume()); Add(_resume);
            _stop = Button("Stop future steps", GuidedSetupService.Stop); Add(_stop);
            _import = Button("Choose licensed package to import…", NativeAcquisition.Import); Add(_import);
            var acquisition = new Foldout { text = "Licensed files and sign-in", value = false };
            acquisition.Add(Label("Use the vendor or Unity My Assets to acquire your licensed files. BigBang never purchases assets, chooses import contents or infers licence ownership. Native import may ask you to confirm or select files."));
            acquisition.Add(Button("Open Unity Package Manager", NativeAcquisition.MyAssets));
            acquisition.Add(Button("Get Odin Inspector", () => NativeAcquisition.Vendor("Odin Inspector")));
            acquisition.Add(Button("Get Quantum Console", () => NativeAcquisition.Vendor("Quantum Console"))); Add(acquisition);
            var technical = new Foldout { text = "Technical details", value = false }; _technical = Label(""); technical.Add(_technical); Add(technical);
            var help = new Foldout { text = "Help — guided setup and existing games", value = false, name = "guided_setup_help" };
            help.Add(Label("New project: select new-project mode, Start setup, review and approve. BigBang prepares missing support packages and Steamworks.NET, waits for licensed library imports, verifies God, requests God's documentation confirmation and delegates the starting scenes to God."));
            help.Add(Label("Existing game: keep adoption mode selected. Review only the tools/content you want. Starting scenes remain unselected. If your existing SCN_BigBang owns startup, a separate project integration is required; this run will not insert another bootstrap. Matching Unity versions or scene names does not certify your saves, gameplay or networking."));
            help.Add(Label("Documentation confirmation: God names the complete GeurtsGameForgeCommandments folder and three Copilot files. Accepting replaces all local content in those targets without backup or rollback. AGENTS.md and game-design documents are outside that action. Cancelling pauses setup without repeating the request."));
            help.Add(Label("Progress shows real stages, not a guessed download percentage. Closing this window leaves your approved run and native requests active. Stop future steps retains completed changes and waits for an already dispatched owner operation. After restarting Unity, Resume first inspects the saved plan. Unknown content/scene results require a new review, never an automatic retry."));
            help.Add(Label("Compilation must succeed without warnings. Fix an incomplete import through Unity/vendor support, then Resume or start a fresh review. BigBang cannot repair vendor code or grant licences. Future package/content updates always require another explicit action. Optional bricks, console and guide installation stay separate."));
            help.Add(Label("After setup, use Tools > Geurts Game Forge > Build Forge or Commandments to inspect the owning results. The guided run does not open the older God dashboard, whose saved opening preferences may trigger updates. Update older God separately through Unity Package Manager before using that dashboard."));
            Add(help); GuidedSetupService.Changed += Refresh; Refresh();
        }

        /// <summary>Displays actual state without performing checks from repaint.</summary>
        private void Refresh()
        {
            var controller = GuidedSetupService.Controller; var record = controller?.Record;
            bool owns = GuidedSetupService.OwnsOperation;
            _choices.SetEnabled(!owns && record?.state != GUIDED_SETUP_STATE.REVIEWING);
            _start.SetEnabled(!owns);
            _approve.style.display = record?.state == GUIDED_SETUP_STATE.REVIEWING ? DisplayStyle.Flex : DisplayStyle.None;
            _resume.style.display = record != null && record.approved && (record.state == GUIDED_SETUP_STATE.WAITING && record.stage != GUIDED_SETUP_STAGE.LIBRARIES || record.state == GUIDED_SETUP_STATE.INTERRUPTED || record.state == GUIDED_SETUP_STATE.STOPPED || record.state == GUIDED_SETUP_STATE.FAILED) ? DisplayStyle.Flex : DisplayStyle.None;
            _stop.style.display = owns || record?.state == GUIDED_SETUP_STATE.REVIEWING ? DisplayStyle.Flex : DisplayStyle.None;
            _import.style.display = record?.stage == GUIDED_SETUP_STAGE.LIBRARIES && record.state == GUIDED_SETUP_STATE.WAITING ? DisplayStyle.Flex : DisplayStyle.None;
            _import.SetEnabled(string.IsNullOrEmpty(PrerequisiteChecker.BusyReason()));
            _status.text = GuidedSetupService.Reviewing ? "Inspecting project and published God release…" : (record?.state.ToString().Replace('_', ' ') ?? "Unavailable") + " — " + (record?.completedStages ?? 0) + " of 5 stages finished";
            _message.text = GuidedSetupService.Error ?? record?.message ?? "Guided setup could not initialize.";
            _review.text = record?.plan?.review ?? "Start setup to produce a concrete review. Nothing installs when this window opens.";
            _technical.text = record?.plan?.god == null ? "No frozen target." : "God " + record.plan.god.version + "\n" + record.plan.god.Source + "\n\nAdditions:\n" + string.Join("\n", record.plan.additions) + "\n\n" + record.nativeResult;
            _finding.text = record?.plan?.compatibility ?? "Information: future updates always require a separate action. Existing games retain their architecture.";
            _finding.messageType = record?.state == GUIDED_SETUP_STATE.FAILED || GuidedSetupService.Error != null ? HelpBoxMessageType.Error : record?.state == GUIDED_SETUP_STATE.WAITING || record?.state == GUIDED_SETUP_STATE.INTERRUPTED ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info;
            if (_finding.messageType == HelpBoxMessageType.Error || _finding.messageType == HelpBoxMessageType.Warning) _finding.text = _message.text;
        }

        /// <summary>Wraps an explicit user action with independently visible failure reporting.</summary>
        private Button Button(string text, Action action) => new Button(() =>
        {
            try { action(); Refresh(); }
            catch (Exception error) { _message.text = "Action failed: " + error.GetBaseException().Message; _finding.messageType = HelpBoxMessageType.Error; _finding.text = _message.text; }
        }) { text = text };

        /// <summary>Creates wrapping selectable text using the maintained canonical theme spacing.</summary>
        private static Label Label(string text, string style = null)
        {
            var label = new Label(text) { enableRichText = false }; label.style.whiteSpace = WhiteSpace.Normal; label.style.flexShrink = 0;
            label.style.marginBottom = BigBangEditorTheme.RowGap; label.selection.isSelectable = true;
            if (style != null) label.AddToClassList(style); return label;
        }

        /// <summary>Releases this view's listener; the approved operation belongs to the service.</summary>
        public void Dispose() => GuidedSetupService.Changed -= Refresh;
    }
}
