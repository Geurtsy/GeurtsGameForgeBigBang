// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
// Generated dependency-free UI Toolkit subset. Source God commit: e826284337e729fcbafee45d8d1a6b5f626e8095. Regenerate with Tools~/SyncEditorTheme.ps1.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Generated canonical Forge tokens, window geometry and UI Toolkit theme; excludes IMGUI/Odin integration.</summary>
    public static class BigBangEditorTheme
    {
        /// <summary>Revision of the shared visual contract, independent of package version.</summary>
        public const string StandardVersion = "1.3.0";
        private const string StyleSheetPath = "Packages/com.geurts.gameforge.bigbang/Editor/BigBangEditorTheme.uss";
        /// <summary>Root class that confines UI Toolkit styling to the owning Forge surface.</summary>
        public const string RootClass = "geurts-forge";
        /// <summary>Minimum inset around owned content, in Editor points.</summary>
        public const int ContentInset = 12;
        /// <summary>Minimum separation between control rows and their guidance, in Editor points.</summary>
        public const int RowGap = 8;
        /// <summary>Minimum separation between independent content sections, in Editor points.</summary>
        public const int SectionGap = 16;
        /// <summary>Width below which labelled Toolkit fields stack vertically, in Editor points.</summary>
        public const int CompactWidth = 540;
        /// <summary>Near-black canvas.</summary>
        public static readonly Color Background = new Color32(10, 16, 18, 255);
        /// <summary>Primary card surface.</summary>
        public static readonly Color Panel = new Color32(18, 28, 30, 255);
        /// <summary>Raised or hovered surface.</summary>
        public static readonly Color Raised = new Color32(23, 36, 37, 255);
        /// <summary>Quiet structural border.</summary>
        public static readonly Color Border = new Color32(43, 67, 63, 255);
        /// <summary>Primary action, selection and success accent.</summary>
        public static readonly Color Green = new Color32(110, 242, 157, 255);
        /// <summary>Primary readable text.</summary>
        public static readonly Color Text = new Color32(222, 236, 231, 255);
        /// <summary>Secondary readable text.</summary>
        public static readonly Color Muted = new Color32(143, 168, 161, 255);
        /// <summary>Warning accent. Always pair with a written state.</summary>
        public static readonly Color Warning = new Color32(255, 230, 109, 255);
        /// <summary>Error/destructive/development-warning accent. Always pair with text.</summary>
        public static readonly Color Error = new Color32(255, 107, 107, 255);

        /// <summary>Opens a resizable Forge window with a spacious initial size; an existing window keeps its layout.</summary>
        /// <param name="minimumSize">The window's smallest supported content size, in Editor points.</param>
        /// <param name="title">Optional title for a newly created window.</param>
        /// <returns>The existing or newly opened window.</returns>
        /// <typeparam name="T">Type of the owned value or target required by this operation.</typeparam>
        public static T OpenWindow<T>(Vector2 minimumSize, string title = null) where T : EditorWindow
        {
            bool alreadyOpen = EditorWindow.HasOpenInstances<T>();
            T window = EditorWindow.GetWindow<T>(title);
            if (alreadyOpen || window.docked || window.maximized) return window;

            window.minSize = minimumSize;
            SetInitialSize(window, minimumSize);
            return window;
        }

        /// <summary>Fits the canonical initial size for a newly created modal utility; existing windows should keep their position.</summary>
        /// <param name="window">Caller-supplied EditorWindow input selecting the window for this operation.</param>
        /// <param name="minimumSize">Caller-supplied Vector2 input selecting the minimum size for this operation.</param>
        public static void SetInitialSize(EditorWindow window, Vector2 minimumSize)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            window.minSize = minimumSize;
            // Fit the preferred size to the main Editor area while retaining the window's supported minimum.
            Rect editor = EditorGUIUtility.GetMainWindowPosition();
            var size = new Vector2(
                Mathf.Max(minimumSize.x, Mathf.Min(1000f, editor.width - 40f)),
                Mathf.Max(minimumSize.y, Mathf.Min(760f, editor.height - 80f)));
            window.position = new Rect(editor.center - size * 0.5f, size);
        }

        /// <summary>Attaches the common USS theme without changing any other Unity or vendor surface.</summary>
        /// <param name="root">Owning window, modal, inspector, or package-extension subtree.</param>
        public static void ApplyToolkit(VisualElement root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            root.AddToClassList(RootClass);
            root.AddToClassList("forge-spacious");
            // A preclassified root still needs resize handling; Unity ignores duplicate registrations.
            root.RegisterCallback<GeometryChangedEvent>(UpdateToolkitWidth);
            root.EnableInClassList("forge-compact", root.resolvedStyle.width > 0 && root.resolvedStyle.width < CompactWidth);
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            if (sheet != null && !root.styleSheets.Contains(sheet)) root.styleSheets.Add(sheet);
        }

        private static void UpdateToolkitWidth(GeometryChangedEvent evt)
        {
            if (evt.target is VisualElement root && evt.newRect.width > 0)
                root.EnableInClassList("forge-compact", evt.newRect.width < CompactWidth);
        }
    }
}
