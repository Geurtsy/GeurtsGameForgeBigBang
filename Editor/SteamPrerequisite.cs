// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Passive local admission for the exact tested wrapper; never invokes vendor or native methods.</summary>
    internal static class SteamPrerequisite
    {
        internal const string Id = "com.rlabrecque.steamworks.net", Version = "2025.164.1";
        internal const string Commit = "c21a8f0e31c56ae8707130967faf491f7dd7c0d8";
        internal const string Repository = "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net";
        internal const string Source = Repository + "#" + Commit;
        internal const string NativeHash = "eb17909a76668cf9ae0b92a618a34a50f6c73d3a6787cb4dd8ce36a8b10bfb75";

        internal static bool Inspect(string[] paths, UnityEditor.Compilation.Assembly[] graph, out string detail)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { detail = "Steam prerequisite evidence is pending while Unity imports or compiles. Check again when Unity is idle."; return false; }
            try
            {
                var package = PackageInfo.GetAllRegisteredPackages().SingleOrDefault(item => item.name == Id);
                if (package == null) { detail = "Missing Steamworks.NET. Use Add Steamworks.NET, or add the displayed immutable source through Package Manager. No Steam client or App ID is required."; return false; }
                if (package.version != Version || package.source != UnityEditor.PackageManager.PackageSource.Git || package.git?.hash != Commit ||
                    !(package.packageId ?? "").StartsWith(Id + "@" + Repository + "#", StringComparison.Ordinal))
                { detail = "Unsupported Steamworks.NET source/version. Preserve the current installation; deliberately reconcile it through Package Manager with the tested " + Version + " Git pin. BigBang will not replace it."; return false; }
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
                if (!NativeMatches(binary)) { detail = "Steam x64 binary is unreadable, wrong architecture or differs from the tested wrapper. Restore the selected official Git package."; return false; }
                var assemblies = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().Where(item => item.GetName().Name == Id).ToArray();
                var participant = graph.SingleOrDefault(item => item.name == Id);
                if (assemblies.Length != 1 || participant == null || participant.sourceFiles.Length == 0 || !participant.sourceFiles.All(File.Exists) ||
                    !participant.sourceFiles.All(path => Path.GetFullPath(path).StartsWith(Path.GetFullPath(package.resolvedPath) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) ||
                    !string.Equals(Path.GetFullPath(participant.outputPath), Path.GetFullPath(UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(assemblies[0])), StringComparison.OrdinalIgnoreCase))
                { detail = "Unknown Steam managed participation. Finish imports and successful current compilation, then check prerequisites again."; return false; }
                var assembly = assemblies[0];
                if (!HasApi(assembly)) { detail = "Incompatible Steamworks.NET managed API. Restore the tested source and compile successfully."; return false; }
                detail = "Available locally: Steamworks.NET " + Version + ", SDK 1.64, official Git pin, current managed APIs and Windows x64 native-plugin metadata. Compilation is checked separately; native session, account and overlay are not checked.";
                if (File.Exists(Path.Combine(root, "steam_appid.txt"))) detail += " A development steam_appid.txt exists; it does not enable Steam or identify your game.";
                return true;
            }
            catch (Exception error) { detail = "Unknown Steam prerequisite evidence: " + error.Message + ". Restore readable package/import metadata and recheck."; return false; }
        }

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

        internal static bool NativeMatches(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var reader = new BinaryReader(stream))
            using (var hash = SHA256.Create())
            {
                if (stream.Length != 317080 || reader.ReadUInt16() != 0x5a4d) return false;
                stream.Position = 0x3c; int offset = reader.ReadInt32();
                if (offset < 64 || offset > stream.Length - 6) return false;
                stream.Position = offset;
                if (reader.ReadUInt32() != 0x4550 || reader.ReadUInt16() != 0x8664) return false;
                stream.Position = 0;
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant() == NativeHash;
            }
        }
    }
}
