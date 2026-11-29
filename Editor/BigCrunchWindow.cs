// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Review and confirmed removal of all Forge packages, including the independent BigBang installer.</summary>
    public sealed class BigCrunchWindow : EditorWindow
    {
        private Label _status, _reason, _targets, _pins;
        private Button _preview, _remove;
        private IVisualElementScheduledItem _refresh;
        /// <summary>Opens BigCrunch locally without starting inspection or removal.</summary>
        [MenuItem("Tools/Geurts Game Forge/BigCrunch")]
        public static void Open() => BigBangEditorTheme.OpenWindow<BigCrunchWindow>(new Vector2(360, 300), "BigCrunch");
        /// <summary>Subscribes the window to the retained removal controller's changes.</summary>
        private void OnEnable() { BigCrunchService.Changed += Refresh; }
        /// <summary>Withdraws the removal change callback and cancels scheduled view refresh.</summary>
        private void OnDisable() { BigCrunchService.Changed -= Refresh; _refresh?.Pause(); _refresh = null; }
        /// <summary>Builds the themed removal review without changing packages or project files.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); BigBangEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView { name = "bigcrunch_review" }; scroll.AddToClassList("forge-scroll");
            scroll.style.flexGrow = 1; scroll.style.minHeight = 0; rootVisualElement.Add(scroll);
            var header = new VisualElement(); header.AddToClassList("forge-header"); scroll.Add(header);
            header.Add(Label("Geurts Game Forge", "forge-eyebrow")); header.Add(Label("BigCrunch", "forge-title"));
            header.Add(Label("Uninstall all Forge packages, including BigBang. Review first, then confirm."));
            var scope = new BigBangSection("bigcrunch_scope", "1. Review what will be removed", true); scroll.Add(scope);
            scope.SetStepStatus(STEP_STATE.ACTION_REQUIRED, "Destructive operation. Preview and review the exact package list before confirming.");
            scope.Foldout.Add(Label("Targets: installed packages in the com.geurts.gameforge namespace and only their own ProjectSettings/GeurtsGameForge/<package-id>.json files. BigBang itself will be removed. Embedded/local source folders block automatic removal."));
            scope.Foldout.Add(Label("Preserved: game scenes, assets, scripts, build profiles, project documentation, AI guides, Odin Inspector, Quantum Console, Steamworks.NET and other third-party libraries. Game scripts that reference Forge may stop compiling after uninstall; existing scene/prefab references may need your manual cleanup."));
            _targets = Label("Package list: not checked."); _targets.name = "bigcrunch_targets"; scope.Foldout.Add(_targets);
            scope.Foldout.Add(Label("Registry packages and Unity modules retain their installed versions through exact package-manifest entries written only after confirmation. Indirect dependencies may become direct entries. Existing Git/local source entries remain unchanged."));
            _pins = Label("Retained version entries: not checked."); _pins.name = "bigcrunch_retained_pins"; scope.Foldout.Add(_pins);
            scope.Foldout.Add(Label("The result is saved in Library/GeurtsGameForgeBigBang/bigcrunch.json before BigBang closes. Distributed player saves are untouched. An active Unity request continues even when this window closes."));
            var actions = new VisualElement { name = "bigcrunch_actions" }; actions.AddToClassList("forge-card"); scroll.Add(actions);
            _status = Label(""); _status.name = "bigcrunch_status"; actions.Add(_status);
            _reason = Label(""); _reason.name = "bigcrunch_reason"; actions.Add(_reason);
            _preview = new Button(() => { BigCrunchService.Controller?.Preview(); Refresh(); }) { text = "Preview removal", name = "bigcrunch_preview" }; actions.Add(_preview);
            _remove = new Button(Confirm) { text = "Uninstall all Forge packages and settings…", name = "bigcrunch_uninstall" }; _remove.style.color = BigBangEditorTheme.Error; actions.Add(_remove);
            _refresh?.Pause(); _refresh = rootVisualElement.schedule.Execute(Refresh).Every(250); Refresh();
        }
        /// <summary>Creates a selectable label for the existing removal view.</summary>
        /// <param name="text">The explanation shown in the selectable label.</param>
        /// <param name="css">The optional shared CSS class on the explanation label.</param>
        /// <returns>The configured explanation label.</returns>
        private static Label Label(string text, string css = null) { var label = new Label(text); label.enableRichText = false; label.selection.isSelectable = true; label.style.whiteSpace = WhiteSpace.Normal; label.style.flexShrink = 0; label.style.minWidth = 0; label.style.marginBottom = BigBangEditorTheme.RowGap; if (css != null) label.AddToClassList(css); return label; }
        /// <summary>Requests explicit confirmation before dispatching a still-admitted removal review.</summary>
        private void Confirm()
        {
            var controller = BigCrunchService.Controller; if (controller?.CanRemove != true) return;
            string message = "Permanently remove these packages and each package's own saved Forge settings?\n\n" + string.Join("\n", controller.Record.targets) +
                "\n\nThe reviewed registry/module versions will be written to Packages/manifest.json to keep libraries installed. Indirect dependencies may become direct entries. BigBang and BigCrunch will close. Game assets, documentation, AI guides and third-party libraries stay. Existing Forge references may stop compiling or become missing components. Reinstallation uses fresh defaults. There is no automatic rollback.";
            // Default and Escape are both non-destructive; only the alternate button confirms removal.
            bool confirmed = EditorUtility.DisplayDialogComplex("BigCrunch — uninstall Geurts Game Forge", message, "Keep Forge", "Cancel", "Uninstall Forge") == 2;
            controller.Remove(confirmed); Refresh();
        }
        /// <summary>Projects the latest removal result and available actions into the retained controls.</summary>
        private void Refresh()
        {
            if (_status == null) return;
            var controller = BigCrunchService.Controller;
            _status.text = controller == null ? BigCrunchService.Error : controller.Record.stage + ": " + controller.Record.message;
            _status.style.color = controller?.Record.stage == CRUNCH_STAGE.SUCCEEDED ? BigBangEditorTheme.Green : controller?.Record.stage == CRUNCH_STAGE.FAILED || controller?.Record.stage == CRUNCH_STAGE.UNKNOWN ? BigBangEditorTheme.Error : BigBangEditorTheme.Text;
            _reason.text = controller?.Reason ?? BigCrunchService.Error;
            _targets.text = controller == null || controller.Record.targets.Length == 0 ? "Package list: not checked or no Forge packages found." : string.Join("\n", controller.Record.targets.Select(id => id + "\n  Settings: ProjectSettings/GeurtsGameForge/" + id + ".json (if present)"));
            _pins.text = controller == null || controller.Record.retainedPins.Length == 0 ? "Retained version entries: none reviewed." : "Retained version entries (written only after confirmation):\n" + string.Join("\n", controller.Record.retainedPins);
            _preview.SetEnabled(controller != null && controller.Reason.Length == 0);
            _remove.SetEnabled(controller?.CanRemove == true);
        }
    }
}
