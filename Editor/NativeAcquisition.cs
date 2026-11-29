// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Owns explicit links and Unity's supported native import route for required libraries.</summary>
    [InitializeOnLoad]
    internal static class NativeAcquisition
    {
        private const string ImportKey = "Geurts.GameForge.BigBang.ImportPending";
        internal static bool ImportPending => SessionState.GetBool(ImportKey, false);
        /// <summary>Tracks completion and failure of the initiated Unity native import workflow.</summary>
        static NativeAcquisition()
        {
            AssetDatabase.importPackageCompleted += Ended;
            AssetDatabase.importPackageCancelled += Ended;
            AssetDatabase.importPackageFailed += Failed;
        }
        /// <summary>Clears the import-pending observation when Unity finishes or cancels import.</summary>
        /// <param name="package">The package metadata or name supplied by the owning Unity operation.</param>
        private static void Ended(string package) => SessionState.SetBool(ImportKey, false);
        /// <summary>Clears the pending import observation after Unity reports a failed import.</summary>
        /// <param name="package">The package metadata or name supplied by the owning Unity operation.</param>
        /// <param name="error">The actionable failure from the owned operation.</param>
        private static void Failed(string package, string error) => Ended(package);
        /// <summary>Opens the native Package Manager for the user's licensed My Assets workflow.</summary>
        internal static void MyAssets()
        {
            if (!EditorApplication.ExecuteMenuItem("Window/Package Management/Package Manager"))
                throw new InvalidOperationException("Open Window > Package Management > Package Manager manually, then select My Assets.");
        }
        /// <summary>Opens the supported native package chooser only when setup admission allows it.</summary>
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
        /// <summary>Opens the official acquisition page for the selected required library.</summary>
        /// <param name="library">The supported licensed library whose official information to open.</param>
        internal static void Vendor(string library) => Application.OpenURL(library == "Odin Inspector" ?
            "https://assetstore.unity.com/packages/tools/utilities/odin-inspector-and-serializer-89041" :
            "https://assetstore.unity.com/packages/tools/utilities/quantum-console-211046");
    }
}
