// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
// Maintenance-only native UI fixture. Requires the isolated marker and explicit interactive authorization.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Validation
{
    /// <summary>Supplies the isolated unity visual validation validation workflow; it is not imported as ordinary package functionality.</summary>
    public static class UnityVisualValidation
    {
        private static EditorWindow _window;
        private static string _root, _lastCommand = "", _focus = "";
        private static double _next;

        /// <summary>Opens the real package menu in the explicitly isolated interactive project.</summary>
        public static void Run()
        {
            if (!File.Exists("Assets/BigBangValidationMarker.txt")) throw new InvalidOperationException("Isolated validation marker required.");
            _root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library", "BigBangVisualValidation");
            Directory.CreateDirectory(_root);
            if (!EditorApplication.ExecuteMenuItem("Tools/Geurts Game Forge/BigBang")) throw new InvalidOperationException("BigBang menu unavailable.");
            _window = Resources.FindObjectsOfTypeAll<EditorWindow>().Single(item => item.GetType().FullName == "Geurts.GameForge.BigBang.Editor.BigBangWindow");
            _window.rootVisualElement.RegisterCallback<FocusInEvent>(evt =>
            {
                var element = evt.target as VisualElement;
                _focus = element is Button button ? button.text : element is TextField field ? field.label : element?.GetType().Name;
            });
            _window.Focus();
            EditorApplication.update += Update;
        }

        private static void Update()
        {
            if (_window == null || EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 0.3;
            string commandPath = Path.Combine(_root, "command.txt");
            string command = File.Exists(commandPath) ? File.ReadAllText(commandPath).Trim() : "";
            if (command != _lastCommand)
            {
                _lastCommand = command;
                Rect rectangle = _window.position;
                if (command == "normal") { rectangle.width = 1000; rectangle.height = 760; _window.position = rectangle; }
                if (command == "narrow") { rectangle.width = 360; rectangle.height = 600; _window.position = rectangle; }
                if (command == "scroll-end") _window.rootVisualElement.Q<ScrollView>().scrollOffset = new Vector2(0, 10000);
                if (command == "scroll-top") _window.rootVisualElement.Q<ScrollView>().scrollOffset = Vector2.zero;
                if (command == "reopen") EditorApplication.ExecuteMenuItem("Tools/Geurts Game Forge/BigBang");
                if (command == "quit") { EditorApplication.update -= Update; EditorApplication.Exit(0); return; }
            }
            var buttons = _window.rootVisualElement.Query<Button>().ToList().Select(item => item.text + "|" + item.enabledInHierarchy + "|" + item.worldBound).ToArray();
            var labels = _window.rootVisualElement.Query<Label>().ToList().Select(item => item.text + "|" + item.worldBound).ToArray();
            var report = new Report { unity = Application.unityVersion, darkHost = EditorGUIUtility.isProSkin,
                pixelsPerPoint = EditorGUIUtility.pixelsPerPoint, position = _window.position.ToString(), focus = _focus,
                command = command, buttons = buttons, labels = labels };
            File.WriteAllText(Path.Combine(_root, "state.json"), JsonUtility.ToJson(report, true));
        }

        [Serializable] private sealed class Report
        { public string unity, position, focus, command; public bool darkHost; public float pixelsPerPoint; public string[] buttons, labels; }
    }
}
