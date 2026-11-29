// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Exercises the installer view's status, retained controls and local-only refresh behavior.</summary>
    internal sealed class BigBangAppearanceTests
    {
        /// <summary>Hosts the preclassified root used by the responsive theme fixture.</summary>
        private sealed class PreclassifiedLayoutWindow : EditorWindow
        {
            internal TextField Field;
            internal Button Following;

            /// <summary>Creates the test window tree before attaching the maintained theme repeatedly.</summary>
            public void CreateGUI()
            {
                rootVisualElement.AddToClassList(BigBangEditorTheme.RootClass);
                BigBangEditorTheme.ApplyToolkit(rootVisualElement);
                BigBangEditorTheme.ApplyToolkit(rootVisualElement);
                Field = new TextField("A descriptive configuration label") { value = "Retained authoring value" };
                Following = new Button { text = "The next action remains reachable" };
                rootVisualElement.Add(Field);
                rootVisualElement.Add(Following);
            }
        }

        /// <summary>Checks preclassified roots reflow and retain values with the independent generated theme.</summary>
        /// <returns>The rendered Editor validation routine.</returns>
        [UnityTest]
        public IEnumerator PreclassifiedRootReflowsAndPreservesValuesAfterRepeatedThemeAttachment()
        {
            var window = ScriptableObject.CreateInstance<PreclassifiedLayoutWindow>();
            window.Show();
            try
            {
                foreach (float width in new[] { 1000f, 360f, 1000f })
                {
                    window.position = new Rect(40, 40, width, 500);
                    for (int frame = 0; frame < 8; frame++) yield return null;
                    var input = window.Field.Q(className: "unity-text-field__input");
                    Assert.That(window.Field.value, Is.EqualTo("Retained authoring value"));
                    Assert.That(window.Following.worldBound.yMin, Is.GreaterThanOrEqualTo(window.Field.worldBound.yMax + 7));
                    if (width < BigBangEditorTheme.CompactWidth)
                        Assert.That(window.Field.labelElement.worldBound.yMax, Is.LessThanOrEqualTo(input.worldBound.yMin - 7));
                    else
                        Assert.That(input.worldBound.yMin, Is.LessThan(window.Field.labelElement.worldBound.yMax), "Wide rows must recover their horizontal layout.");
                    LogAssert.NoUnexpectedReceived();
                }
            }
            finally { window.Close(); }
        }

        /// <summary>Checks that library, Steam and compilation evidence independently control step status without starting requests.</summary>
        [Test] public void StepColorsSeparateLibraryAvailabilitySteamAndCompilationWithoutRequests()
        {
            var window = ScriptableObject.CreateInstance<BigBangWindow>();
            var probe = new InstallationControllerTests.FakeProbe(); var packages = new InstallationControllerTests.FakePackages();
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            var controller = new InstallationController(target, packages, probe, new InstallationControllerTests.FakeStore(), new InstallationControllerTests.FakeHandoff(), "step_fixture");
            try
            {
                window.CreateGUI(); probe.Value.Steam = false; controller.RefreshLocal(); window.RefreshView(controller);
                var root = window.rootVisualElement;
                Assert.That(root.Q<BigBangSection>("bigbang_libraries").State, Is.EqualTo(STEP_STATE.COMPLETE));
                Assert.That(root.Q<BigBangSection>("bigbang_steam").State, Is.EqualTo(STEP_STATE.ACTION_REQUIRED));
                Assert.That(root.Q<BigBangSection>("bigbang_prerequisites").State, Is.EqualTo(STEP_STATE.ACTION_REQUIRED));
                probe.Value.Steam = true; probe.Value.Compilation = COMPILE_STATE.UNKNOWN; controller.RefreshLocal(); window.RefreshView(controller);
                Assert.That(root.Q<BigBangSection>("bigbang_steam").State, Is.EqualTo(STEP_STATE.COMPLETE));
                Assert.That(root.Q<BigBangSection>("bigbang_prerequisites").State, Is.EqualTo(STEP_STATE.PENDING), "Installed APIs do not prove compilation.");
                probe.Value.Compilation = COMPILE_STATE.SUCCEEDED; controller.RefreshLocal(); window.RefreshView(controller);
                Assert.That(root.Q<BigBangSection>("bigbang_prerequisites").State, Is.EqualTo(STEP_STATE.COMPLETE));
                Assert.That(root.Q<BigBangSection>("bigbang_installation").State, Is.EqualTo(STEP_STATE.PENDING), "Prerequisites do not prove God installation.");
                Assert.That(root.Q<Label>("bigbang_step_progress").text, Does.Contain("of 6 steps"));
                Assert.That(packages.Adds, Is.Zero);
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        /// <summary>Checks that a collapsed step keeps its status and reflects a changed reason or severity.</summary>
        [Test] public void ClosedHeaderRetainsUncheckedWarningErrorAndCorrection()
        {
            var section = new BigBangSection("native_section", "Local status", false);
            Assert.That(section.Status.text, Does.Contain("Not checked"));
            Assert.That(section.Status.GetFirstAncestorOfType<Foldout>(), Is.Null);
            Assert.That(section.Icon.image, Is.Not.Null);
            var original = section.Icon.image;
            section.SetStatus("Warning", "Read the local reason."); Assert.That(section.Status.text, Does.Contain("Warning")); Assert.That(section.Icon.image, Is.SameAs(original));
            section.SetStatus("Error", "Recorded operation failed."); Assert.That(section.Status.text, Does.Contain("Error")); Assert.That(section.Icon.image, Is.Not.SameAs(original));
            Assert.That(section.Foldout.value, Is.False);
            section.SetStatus("Information", "Corrected local evidence."); Assert.That(section.Status.text, Does.Not.Contain("failed")); Assert.That(section.Foldout.value, Is.False);
            section.SetStepStatus(STEP_STATE.COMPLETE, "Verified local evidence.");
            Assert.That(section.style.borderTopColor.value, Is.EqualTo(BigBangEditorTheme.Green));
            Assert.That(section.Status.text, Does.StartWith("Complete"));
            section.SetStepStatus(STEP_STATE.PENDING, "Waiting for compilation.");
            Assert.That(section.style.borderLeftColor.value, Is.EqualTo(BigBangSection.PendingColor));
            section.SetStepStatus(STEP_STATE.ACTION_REQUIRED, "Required API missing.");
            Assert.That(section.style.borderRightColor.value, Is.EqualTo(BigBangEditorTheme.Error));
            Assert.That(section.Foldout.value, Is.False); Assert.That(section.Status.text, Does.Contain("Required API missing"));
        }
        /// <summary>Verifies that rebuilding the tool retains expansion and independent operation controls.</summary>
        [Test] public void ReconstructionRetainsFoldingAndOperationControlsOutsideSteps()
        {
            var window = ScriptableObject.CreateInstance<BigBangWindow>();
            try
            {
                window.CreateGUI(); var root = window.rootVisualElement;
                Assert.That(root.Query<BigBangSection>().ToList().Count, Is.EqualTo(6));
                var section = root.Q<BigBangSection>("bigbang_source"); section.Foldout.value = false;
                foreach (string name in new[] { "bigbang_install", "bigbang_cancel", "bigbang_open", "bigbang_source_pin", "bigbang_action_error" })
                {
                    var element = root.Q(name); Assert.That(element, Is.Not.Null, name);
                    Assert.That(element.GetFirstAncestorOfType<ScrollView>(), Is.SameAs(root.Q<ScrollView>("bigbang_form")), name);
                    Assert.That(element.GetFirstAncestorOfType<Foldout>(), Is.Null, name);
                }
                window.CreateGUI(); Assert.That(root.Q<BigBangSection>("bigbang_source").Foldout.value, Is.False);
                Assert.That(root.Query<BigBangSection>().ToList().Count, Is.EqualTo(6));
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        /// <summary>Verifies that failures remain visible while folded and clear after corrected evidence without another request.</summary>
        [Test] public void ClosedScopesShowActualRecordedFailureAndClearAfterCorrectionWithoutRequests()
        {
            var window = ScriptableObject.CreateInstance<BigBangWindow>(); var packages = new Packages(); var probe = new Probe(); var store = new Store(); var handoff = new Handoff();
            var target = JsonUtility.FromJson<InstallationTarget>(File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
            var controller = new InstallationController(target, packages, probe, store, handoff, "appearance_fixture");
            try
            {
                window.CreateGUI(); foreach (var section in window.rootVisualElement.Query<BigBangSection>().ToList()) section.Foldout.value = false;
                controller.Record.stage = INSTALL_STAGE.INSTALLATION_FAILED; controller.Record.message = "Recorded native request failed; inspect before retry.";
                controller.Record.handoffError = "The selected God route was not available.";
                window.RefreshView(controller);
                var source = window.rootVisualElement.Q<BigBangSection>("bigbang_installation"); var continuation = window.rootVisualElement.Q<BigBangSection>("bigbang_continuation");
                Assert.That(source.Status.text, Does.Contain("Action required").And.Contain("native request failed")); Assert.That(source.Icon.image, Is.Not.Null);
                Assert.That(continuation.Status.text, Does.Contain("Error").And.Contain("route was not available"));
                controller.Record.stage = INSTALL_STAGE.NOT_CHECKED; controller.Record.message = "Explicit check required."; controller.Record.handoffError = null;
                window.RefreshView(controller); Assert.That(source.Status.text, Does.Not.Contain("native request failed")); Assert.That(continuation.Status.text, Does.StartWith("Waiting / checking"));
                Assert.That(source.Foldout.value, Is.False); Assert.That(continuation.Foldout.value, Is.False);
                Assert.That(packages.Requests + probe.Requests + store.Saves + handoff.Opens, Is.Zero, "Presentation must not inspect, acquire, save or install to clear a badge.");
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        /// <summary>Verifies that an ended window lifetime cannot reacquire the discarded tree.</summary>
        [Test] public void EarlyReleasePreventsLateTreeReacquisition()
        {
            var window = ScriptableObject.CreateInstance<BigBangWindow>();
            try
            {
                window.CreateGUI(); var root = window.rootVisualElement; var controls = root.Q("bigbang_operation_controls");
                typeof(BigBangWindow).GetMethod("Release", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, null);
                window.CreateGUI(); Assert.That(root.Q("bigbang_operation_controls"), Is.SameAs(controls));
                Assert.That(typeof(BigBangWindow).GetField("_refresh", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window), Is.Null);
                Assert.That(typeof(BigBangWindow).GetField("_subscribed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        /// <summary>Checks header and source status without changing package or operation files.</summary>
        /// <returns>The coroutine exercising the retained Editor window.</returns>
        [UnityTest] public IEnumerator NativeClosedWindowKeepsHeadersAndSourcePinWithoutPackageOrOperationWrites()
        {
            string manifest = File.ReadAllText("Packages/manifest.json"), lockfile = File.ReadAllText("Packages/packages-lock.json");
            string operationPath = "Library/GeurtsGameForgeBigBang/operation.json"; string operation = File.Exists(operationPath) ? File.ReadAllText(operationPath) : null;
            var window = ScriptableObject.CreateInstance<BigBangWindow>();
            try
            {
                window.Show(); yield return null; window.CreateGUI(); yield return null;
                foreach (var section in window.rootVisualElement.Query<BigBangSection>().ToList())
                {
                    section.Foldout.value = false; yield return null;
                    Assert.That(section.Status.panel, Is.Not.Null); Assert.That(section.Status.visible, Is.True); Assert.That(section.Status.text, Is.Not.Empty); Assert.That(section.Icon.image, Is.Not.Null);
                }
                Assert.That(window.rootVisualElement.Q<TextField>("bigbang_source_pin").isReadOnly, Is.True);
                Assert.That(File.ReadAllText("Packages/manifest.json"), Is.EqualTo(manifest)); Assert.That(File.ReadAllText("Packages/packages-lock.json"), Is.EqualTo(lockfile));
                Assert.That(File.Exists(operationPath) ? File.ReadAllText(operationPath) : null, Is.EqualTo(operation));
                LogAssert.NoUnexpectedReceived();
            }
            finally { window.Close(); }
        }
        /// <summary>Starts the central prerequisite UI through the first-step action without acquiring packages or changing project settings.</summary>
        [UnityTest] public IEnumerator FirstSetupActionStartsCompatibilityWithoutInstallingOrApplying()
        {
            string manifest = File.ReadAllText("Packages/manifest.json");
            string settings = File.ReadAllText("ProjectSettings/ProjectSettings.asset");
            var existing = Resources.FindObjectsOfTypeAll<EditorWindow>();
            var window = ScriptableObject.CreateInstance<BigBangWindow>();
            try
            {
                window.Show(); yield return null; window.CreateGUI(); yield return null;
                var action = window.rootVisualElement.Q<Button>("bigbang_compatibility_setup");
                Assert.That(action, Is.Not.Null);
                Assert.That(action.GetFirstAncestorOfType<Foldout>(), Is.Null);
                action.Focus(); using (var evt = NavigationSubmitEvent.GetPooled()) action.SendEvent(evt);
                yield return null;
                Assert.That(Resources.FindObjectsOfTypeAll<EditorWindow>().Any(item => item.GetType().FullName == "Geurts.GameForge.Compatibility.Editor.CompatibilityWindow"), Is.True);
                Assert.That(File.ReadAllText("Packages/manifest.json"), Is.EqualTo(manifest));
                Assert.That(File.ReadAllText("ProjectSettings/ProjectSettings.asset"), Is.EqualTo(settings));
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                foreach (var item in Resources.FindObjectsOfTypeAll<EditorWindow>().Where(item => !existing.Contains(item))) item.Close();
            }
        }
        /// <summary>Checks that a failed action leaves its separate correction reachable.</summary>
        /// <returns>The coroutine exercising the failure presentation.</returns>
        [UnityTest] public IEnumerator UnexpectedActionKeepsIndependentVisibleCorrection()
        {
            var window = ScriptableObject.CreateInstance<BigBangWindow>();
            try
            {
                window.Show(); yield return null; window.CreateGUI(); yield return null;
                var parent = window.rootVisualElement.Q("bigbang_operation_controls");
                var button = (Button)typeof(BigBangWindow).GetMethod("ActionButton", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, new object[] { parent, "Private failure fixture", (Action)(() => throw new InvalidOperationException("Explicit action fixture failed")) });
                button.Focus(); using (var evt = NavigationSubmitEvent.GetPooled()) button.SendEvent(evt);
                yield return null;
                var error = window.rootVisualElement.Q<Label>("bigbang_action_error");
                Assert.That(error.text, Does.Contain("Action failed: Explicit action fixture failed"));
                Assert.That(error.GetFirstAncestorOfType<ScrollView>(), Is.SameAs(window.rootVisualElement.Q<ScrollView>("bigbang_form")));
                Assert.That(error.GetFirstAncestorOfType<Foldout>(), Is.Null);
                typeof(BigBangWindow).GetMethod("RefreshView", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(window, null);
                yield return null; Assert.That(error.text, Does.Contain("Explicit action fixture failed")); LogAssert.NoUnexpectedReceived();
            }
            finally { window.Close(); }
        }
        /// <summary>Checks layout space for wrapped status and contextual actions in the existing window fixture.</summary>
        /// <returns>The coroutine waiting for the window's layout pass.</returns>
        [UnityTest] public IEnumerator SmallWindowReservesWrappedStatusAndKeepsContextualActionsReachable()
        {
            var window = ScriptableObject.CreateInstance<BigBangWindow>(); window.Show();
            try
            {
                foreach (var size in new[] { new Vector2(360, 300), new Vector2(1000, 760) })
                {
                    window.position = new Rect(30, 30, size.x, size.y); window.CreateGUI();
                    var root = window.rootVisualElement;
                    var section = root.Q<BigBangSection>("bigbang_source");
                    section.SetStepStatus(STEP_STATE.PENDING, string.Join(" ", Enumerable.Repeat("A long local explanation must reserve its full rendered height.", 8)));
                    root.Q<Foldout>("bigbang_help").value = true;
                    for (int frame = 0; frame < 8; frame++) yield return null;
                    var status = section.Status;
                    float needed = status.MeasureTextSize(status.text, status.resolvedStyle.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y;
                    Assert.That(status.resolvedStyle.height, Is.GreaterThanOrEqualTo(needed - 1), "The full message must fit before the foldout.");
                    Assert.That(section.Foldout.worldBound.yMin, Is.GreaterThanOrEqualTo(status.worldBound.yMax + 7));
                    var scroll = root.Q<ScrollView>("bigbang_form");
                    Assert.That(scroll.contentViewport.resolvedStyle.height, Is.GreaterThan(200), "Pinned text must not starve a small window of its content area.");
                    foreach (var card in root.Query<BigBangSection>().ToList())
                        Assert.That(card.Status.worldBound.xMax, Is.LessThanOrEqualTo(card.worldBound.xMax - BigBangEditorTheme.ContentInset + 1), "Every status wraps inside its card, including the real prerequisite messages.");
                    Assert.That(scroll.horizontalScroller.highValue, Is.LessThanOrEqualTo(1), "Wrapped content must not require horizontal scrolling.");
                    var steamCopy = root.Q<BigBangSection>("bigbang_steam").Foldout.contentContainer.Children().OfType<Label>().Take(2).ToArray();
                    Assert.That(steamCopy[1].worldBound.yMin, Is.GreaterThanOrEqualTo(steamCopy[0].worldBound.yMax + 7), "Adjacent instructions retain the shared row gap.");
                    foreach (string id in new[] { "bigbang_install", "bigbang_open", "bigbang_source_pin" })
                    {
                        var control = root.Q(id); scroll.ScrollTo(control);
                        for (int frame = 0; frame < 3; frame++) yield return null;
                        Assert.That(control.worldBound.Overlaps(scroll.contentViewport.worldBound), Is.True, id + " remains scroll-reachable.");
                        Assert.That(control.GetFirstAncestorOfType<Foldout>(), Is.Null);
                    }
                    var field = root.Q<TextField>("bigbang_source_pin");
                    Assert.That(field.labelElement.worldBound.yMax, Is.LessThanOrEqualTo(field.Q(className: "unity-text-field__input").worldBound.yMin - 7), "Long source fields stack label and value.");
                    LogAssert.NoUnexpectedReceived();
                }
            }
            finally { window.Close(); }
        }
        /// <summary>Counts native package calls made by the isolated view fixture.</summary>
        private sealed class Packages : IPackageAdapter
        { internal int Requests; public bool Busy => false;
            /// <summary>Records an attempted local package list.</summary>
            public void List() => Requests++;
            /// <summary>Records an attempted package installation.</summary>
            /// <param name="source">The exact package source used by the request or fixture.</param>
            public void Add(string source) => Requests++;
            /// <summary>Supplies no terminal result to this display-only fixture.</summary>
            /// <param name="result">Receives the completed package result, or null while pending.</param>
            /// <returns>False because the fixture never completes a package request.</returns>
            public bool Poll(out PackageResult result) { result = null; return false; }
            /// <summary>Supplies no installed God to this display-only fixture.</summary>
            /// <returns>Null for the absent fixture package.</returns>
            public InstalledGod ReadLocal() => null; }
        /// <summary>Counts readiness inspection or compilation requests made by the window fixture.</summary>
        private sealed class Probe : IReadinessProbe
        { internal int Requests;
            /// <summary>Records an inspection and returns the default fixture evidence.</summary>
            /// <param name="target">The exact God source and compatibility profile to inspect.</param>
            /// <returns>The isolated prerequisite result.</returns>
            public Readiness Inspect(InstallationTarget target) { Requests++; return new Readiness(); }
            /// <summary>Records an attempted readiness compilation.</summary>
            public void RequestCompilation() => Requests++; }
        /// <summary>Counts writes to the owned installer operation store in the view fixture.</summary>
        private sealed class Store : IOperationStore
        { internal int Saves;
            /// <summary>Supplies an unused session record to the fixture.</summary>
            /// <returns>The isolated operation record.</returns>
            public OperationRecord Load() => new OperationRecord { session = "appearance_fixture" };
            /// <summary>Counts a persistence attempt without writing a file.</summary>
            /// <param name="record">The installer or removal state maintained by the owning controller.</param>
            public void Save(OperationRecord record) => Saves++; }
        /// <summary>Counts attempted handoff actions without opening God.</summary>
        private sealed class Handoff : IGodHandoff { internal int Opens;
        /// <summary>Records a handoff attempt and reports its simulated failure.</summary>
        /// <param name="route">The fixture menu route requested for handoff.</param>
        /// <returns>False for the simulated unavailable menu.</returns>
        public bool Open(string route) { Opens++; return false; } }
    }
}
