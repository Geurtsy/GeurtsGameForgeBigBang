// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    internal enum STEP_STATE { ACTION_REQUIRED, PENDING, COMPLETE }
    /// <summary>Native boxed foldout with written status and icon, independent of whether content was opened.</summary>
    internal sealed class BigBangSection : VisualElement
    {
        internal readonly Foldout Foldout;
        internal readonly Label Status;
        internal readonly Image Icon;
        internal STEP_STATE State { get; private set; }
        // Waiting is an orange blend of the canonical error/warning tokens; severity meanings stay distinct.
        internal static readonly Color PendingColor = Color.Lerp(BigBangEditorTheme.Error, BigBangEditorTheme.Warning, 0.5f);
        internal BigBangSection(string id, string title, bool expanded)
        {
            name = id; AddToClassList("forge-card");
            AddToClassList("forge-workflow");
            var header = new VisualElement(); header.style.flexDirection = FlexDirection.Row;
            header.style.flexShrink = 0; header.style.marginBottom = BigBangEditorTheme.RowGap;
            Icon = new Image { name = id + "_icon" }; Icon.style.width = 16; Icon.style.height = 16;
            Icon.style.flexShrink = 0; Icon.style.marginRight = BigBangEditorTheme.RowGap; header.Add(Icon);
            Status = new Label { name = id + "_status", enableRichText = false }; Status.style.whiteSpace = WhiteSpace.Normal;
            Status.style.minWidth = 0; Status.style.flexGrow = 1; Status.style.flexShrink = 1; header.Add(Status);
            Foldout = new Foldout { text = title, value = expanded, viewDataKey = id + "_expanded" };
            Add(header); Add(Foldout);
            style.borderTopWidth = style.borderRightWidth = style.borderBottomWidth = 2;
            style.borderLeftWidth = 4;
            SetStepStatus(STEP_STATE.PENDING, "Not checked. This step has not been verified.");
        }
        internal void SetStatus(string severity, string summary)
        {
            SetStepStatus(severity == "Error" ? STEP_STATE.ACTION_REQUIRED : severity == "Complete" ? STEP_STATE.COMPLETE : STEP_STATE.PENDING,
                severity + (string.IsNullOrEmpty(summary) ? "" : ": " + summary));
        }
        internal void SetStepStatus(STEP_STATE state, string summary)
        {
            string caption = state == STEP_STATE.ACTION_REQUIRED ? "Action required" : state == STEP_STATE.COMPLETE ? "Complete" : "Waiting / checking";
            string text = caption + (string.IsNullOrEmpty(summary) ? "" : ": " + summary);
            if (State == state && Status.text == text) return;
            State = state; Status.text = text;
            Color color = state == STEP_STATE.ACTION_REQUIRED ? BigBangEditorTheme.Error : state == STEP_STATE.COMPLETE ? BigBangEditorTheme.Green : PendingColor;
            style.borderTopColor = style.borderRightColor = style.borderBottomColor = style.borderLeftColor = color;
            Status.style.color = color;
            Icon.image = EditorGUIUtility.IconContent(state == STEP_STATE.ACTION_REQUIRED ? "console.erroricon.sml" : state == STEP_STATE.COMPLETE ? "console.infoicon.sml" : "console.warnicon.sml").image;
            Icon.tintColor = color;
            tooltip = text;
        }
    }
}
