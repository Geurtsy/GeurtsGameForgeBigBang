// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Native boxed foldout with written status and icon, independent of whether content was opened.</summary>
    internal sealed class BigBangSection : VisualElement
    {
        internal readonly Foldout Foldout;
        internal readonly Label Status;
        internal readonly Image Icon;
        internal BigBangSection(string id, string title, bool expanded)
        {
            name = id; AddToClassList("forge-card");
            var header = new VisualElement(); header.style.flexDirection = FlexDirection.Row;
            Icon = new Image { name = id + "_icon" }; Icon.style.width = 16; Icon.style.height = 16; header.Add(Icon);
            Status = new Label { name = id + "_status", enableRichText = false }; Status.style.whiteSpace = WhiteSpace.Normal; Status.style.flexGrow = 1; header.Add(Status);
            Foldout = new Foldout { text = title, value = expanded, viewDataKey = id + "_expanded" };
            Add(header); Add(Foldout);
            SetStatus("Not checked", "This scope has not been checked.");
        }
        internal void SetStatus(string severity, string summary)
        {
            string text = severity + (string.IsNullOrEmpty(summary) ? "" : ": " + summary);
            if (Status.text == text) return;
            Status.text = text;
            Icon.image = EditorGUIUtility.IconContent(severity == "Error" ? "console.erroricon.sml" : severity == "Warning" ? "console.warnicon.sml" : "console.infoicon.sml").image;
            Status.style.color = severity == "Error" ? BigBangEditorTheme.Error : severity == "Warning" ? BigBangEditorTheme.Warning : BigBangEditorTheme.Text;
            tooltip = text;
        }
    }
}
