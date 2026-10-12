// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    [InitializeOnLoad]
    internal static class NativeAcquisition
    {
        private const string ImportKey = "Geurts.GameForge.BigBang.ImportPending";
        internal static bool ImportPending => SessionState.GetBool(ImportKey, false);
        static NativeAcquisition()
        {
            AssetDatabase.importPackageCompleted += Ended;
            AssetDatabase.importPackageCancelled += Ended;
            AssetDatabase.importPackageFailed += Failed;
        }
        private static void Ended(string package) => SessionState.SetBool(ImportKey, false);
        private static void Failed(string package, string error) => Ended(package);
        internal static void MyAssets()
        {
            if (!EditorApplication.ExecuteMenuItem("Window/Package Management/Package Manager"))
                throw new InvalidOperationException("Open Window > Package Management > Package Manager manually, then select My Assets.");
        }
        internal static void Import()
        {
            if (!UnityVersion.IsAtLeast(Application.unityVersion, UnityVersion.Minimum))
                throw new NotSupportedException("Use Unity " + UnityVersion.Minimum + " or newer before importing libraries through BigBang. Current Editor: " + Application.unityVersion + ".");
#if UNITY_6000_6_OR_NEWER
            string busy = PrerequisiteChecker.BusyReason();
            if (!string.IsNullOrEmpty(busy)) throw new InvalidOperationException(busy);
            string path = EditorUtility.OpenFilePanel("Select a licensed library package", "", "unitypackage");
            if (string.IsNullOrEmpty(path)) return;
            if (!File.Exists(path) || !string.Equals(Path.GetExtension(path), ".unitypackage", StringComparison.OrdinalIgnoreCase))
                throw new IOException("Select an existing .unitypackage from your licensed vendor distribution.");
            SessionState.SetBool(ImportKey, true); CompilationEvidence.Invalidate();
            try { UnityEditor.AssetPackage.Package.Import(path, true); }
            catch { SessionState.SetBool(ImportKey, false); throw; }
#else
            throw new NotSupportedException("Use Unity " + UnityVersion.Minimum + " or newer before importing libraries through BigBang. Current Editor: " + Application.unityVersion + ".");
#endif
        }
        internal static void Vendor(string library) => Application.OpenURL(library == "Odin Inspector" ?
            "https://assetstore.unity.com/packages/tools/utilities/odin-inspector-and-serializer-89041" :
            "https://assetstore.unity.com/packages/tools/utilities/quantum-console-211046");
    }
}
