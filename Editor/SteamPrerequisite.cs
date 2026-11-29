// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Assembly = System.Reflection.Assembly;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Passive local admission for the original official or exact centrally admitted maintained wrapper; never invokes vendor or native methods.</summary>
    internal static class SteamPrerequisite
    {
        internal const string Id = "com.rlabrecque.steamworks.net", Version = "2025.164.1";
        internal const string Commit = "c21a8f0e31c56ae8707130967faf491f7dd7c0d8";
        internal const string Repository = "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net";
        internal const string Source = Repository + "#" + Commit;

        /// <summary>Inspects the installed wrapper and its current native importer and managed participation without activating Steam.</summary>
        internal static bool Inspect(string[] paths, UnityEditor.Compilation.Assembly[] graph, out string detail, ILookup<string, Assembly> loaded = null)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { detail = "Steam prerequisite evidence is pending while Unity imports or compiles. Check again when Unity is idle."; return false; }
            try
            {
                var package = PackageInfo.GetAllRegisteredPackages().SingleOrDefault(item => item.name == Id);
                if (package == null) { detail = "Missing Steamworks.NET. Use Add Steamworks.NET, or add the displayed immutable source through Package Manager. No Steam client or App ID is required."; return false; }
                bool official = package.version == Version && package.source == UnityEditor.PackageManager.PackageSource.Git && package.git?.hash == Commit &&
                    (package.packageId ?? "").StartsWith(Id + "@" + Repository + "#", StringComparison.Ordinal);
                if (!official && (package.version != "2025.164.2-geurts.1" || package.source != UnityEditor.PackageManager.PackageSource.Git ||
                    string.IsNullOrEmpty(package.git?.hash) || !MaintainedSourceAdmitted(package.resolvedPath, out detail)))
                { detail = "Unsupported Steamworks.NET source/version or maintained-profile admission. Preserve the installation; use the original official pin or Compatibility's exact reviewed Windows x64 prepared source. BigBang will not replace it."; return false; }
                string nativePath = "Packages/" + Id + "/Plugins/steam_api64.dll";
                var copies = paths.Where(path => string.Equals(Path.GetFileName(path), "steam_api64.dll", StringComparison.OrdinalIgnoreCase)).ToArray();
                string root = Path.GetDirectoryName(UnityEngine.Application.dataPath);
                if (copies.Length != 1 || copies[0] != nativePath || File.Exists(Path.Combine(root, "steam_api64.dll")) || File.Exists(Path.Combine(root, "steam_api.dll")) ||
                    paths.Any(path => path.StartsWith("Assets/", StringComparison.Ordinal) && (Path.GetFileName(path) == "SteamManager.cs" || Path.GetFileName(path) == "Steam.cs")))
                { detail = "Conflicting or legacy Steam import detected. Review duplicate SDK/SteamManager files manually; BigBang never deletes or takes over them."; return false; }
                var importer = AssetImporter.GetAtPath(nativePath) as PluginImporter;
                if (importer == null || !importer.isNativePlugin || importer.isPreloaded || !importer.GetCompatibleWithEditor() ||
                    importer.GetEditorData("OS") != "Windows" || importer.GetEditorData("CPU") != "x86_64" || !importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64) ||
                    importer.GetPlatformData(BuildTarget.StandaloneWindows64, "CPU") != "x86_64")
                { detail = "Steam native-plugin settings are incompatible or preloaded. Restore the pinned wrapper's Windows x64 importer settings and recompile; do not load it during preparation."; return false; }
                string binary = Path.Combine(package.resolvedPath, "Plugins/steam_api64.dll");
                if (!NativeMatches(binary)) { detail = "Steam x64 binary is unreadable, or has the wrong architecture. Restore the selected official Git package."; return false; }
                var matches = loaded != null ? loaded[Id] : UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().Where(item => item.GetName().Name == Id);
                var assemblies = matches.Take(2).ToArray();
                var participant = graph.SingleOrDefault(item => item.name == Id);
                if (assemblies.Length != 1 || participant == null || participant.sourceFiles.Length == 0 || !participant.sourceFiles.All(File.Exists) ||
                    !participant.sourceFiles.All(path => Path.GetFullPath(path).StartsWith(Path.GetFullPath(package.resolvedPath) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) ||
                    !string.Equals(Path.GetFullPath(participant.outputPath), Path.GetFullPath(UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(assemblies[0])), StringComparison.OrdinalIgnoreCase))
                { detail = "Unknown Steam managed participation. Finish imports and successful current compilation, then check prerequisites again."; return false; }
                var assembly = assemblies[0];
                if (!HasApi(assembly)) { detail = "Incompatible Steamworks.NET managed API. Restore the tested source and compile successfully."; return false; }
                detail = "Available locally: Steamworks.NET " + package.version + ", SDK 1.64, " + (official ? "official Git pin" : "Compatibility-admitted maintained Git source") + ", current managed APIs and Windows x64 native-plugin metadata. Compilation is checked separately; native session, account and overlay are not checked.";
                if (File.Exists(Path.Combine(root, "steam_appid.txt"))) detail += " A development steam_appid.txt exists; it does not enable Steam or identify your game.";
                return true;
            }
            catch (Exception error) { detail = "Unknown Steam prerequisite evidence: " + error.Message + ". Restore readable package/import metadata and recheck."; return false; }
        }

        /// <summary>Requires the central exact prepared-source profile and fresh native target, without importing or initializing Steam.</summary>
        private static bool MaintainedSourceAdmitted(string sourceRoot, out string detail)
        {
            const string profile = "steamworks_net_2025_164_1_unity66_windows_x64";
            var target = Geurts.GameForge.Compatibility.Editor.CompatibilityPreflight.InspectNativeRequirements(profile);
            if (!target.Satisfied) { detail = target.Reason; return false; }
            var result = Geurts.GameForge.Compatibility.Editor.CompatibilityPreflight.Validate(profile, sourceRoot);
            detail = string.Join(" ", result.Findings ?? Array.Empty<string>());
            return result.Admitted && result.AlreadyCompatible;
        }

        /// <summary>Checks required managed Steamworks.NET types and signatures without invoking them.</summary>
        internal static bool HasApi(System.Reflection.Assembly assembly)
        {
            var api = assembly.GetType("Steamworks.SteamAPI", false);
            var init = api?.GetMethod("InitEx", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string).MakeByRefType() }, null);
            return init?.ReturnType.FullName == "Steamworks.ESteamAPIInitResult" &&
                api.GetMethod("RunCallbacks", Type.EmptyTypes)?.ReturnType == typeof(void) && api.GetMethod("Shutdown", Type.EmptyTypes)?.ReturnType == typeof(void) &&
                assembly.GetType("Steamworks.SteamUser", false)?.GetMethod("GetSteamID", Type.EmptyTypes)?.ReturnType.FullName == "Steamworks.CSteamID" &&
                assembly.GetType("Steamworks.SteamFriends", false)?.GetMethod("GetPersonaName", Type.EmptyTypes)?.ReturnType == typeof(string) &&
                assembly.GetType("Steamworks.GameOverlayActivated_t", false)?.GetField("m_bActive")?.FieldType == typeof(byte) &&
                (string)assembly.GetType("Steamworks.Version", false)?.GetField("SteamworksNETVersion")?.GetRawConstantValue() == Version;
        }

        /// <summary>Checks that the readable native file declares the expected Windows x64 portable executable machine.</summary>
        internal static bool NativeMatches(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var reader = new BinaryReader(stream))
            {
                if (stream.Length < 64 || reader.ReadUInt16() != 0x5a4d) return false;
                stream.Position = 0x3c; int offset = reader.ReadInt32();
                if (offset < 64 || offset > stream.Length - 6) return false;
                stream.Position = offset;
                if (reader.ReadUInt32() != 0x4550 || reader.ReadUInt16() != 0x8664) return false;
                return true;
            }
        }
    }
}
