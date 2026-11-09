// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Assembly = System.Reflection.Assembly;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Checks current local capability surfaces; licensing remains the vendor's responsibility.</summary>
    internal sealed class PrerequisiteChecker : IReadinessProbe
    {
        /// <summary>Inspects the current host against the frozen release minimum and local prerequisite evidence without acquiring packages.</summary>
        /// <param name="target">The verified installation target and required capability profile.</param>
        /// <returns>Current readiness, including the detected Editor and required minimum.</returns>
        public Readiness Inspect(InstallationTarget target)
        {
            var result = new Readiness
            {
                Host = SystemInfo.operatingSystem, Unity = Application.unityVersion, MinimumUnity = target.unity,
                SupportedHost = Application.platform == RuntimePlatform.WindowsEditor,
                SupportedUnity = UnityVersion.IsAtLeast(Application.unityVersion, target.unity),
                BusyReason = BusyReason(),
                CompilationSerial = CompilationEvidence.Record.serial
            };
            // A busy host cannot authorize setup and must not read compilation fingerprints or library inventories.
            if (!string.IsNullOrEmpty(result.BusyReason))
            {
                result.Compilation = COMPILE_STATE.UNKNOWN; result.CompileDetails = result.BusyReason; return result;
            }
            result.Compilation = CompilationEvidence.State;
            result.CompileDetails = result.Compilation == COMPILE_STATE.SUCCEEDED ? "Successful compilation observed in this Unity session." :
                result.Compilation == COMPILE_STATE.FAILED ? "Resolve Unity Console compilation errors, then compile successfully and recheck.\n" + CompilationEvidence.Record.errors :
                result.Compilation == COMPILE_STATE.RUNNING ? "Wait for Unity's compilation and script reload to finish." :
                !string.IsNullOrEmpty(CompilationEvidence.Record.inputError) ? "Compilation evidence is Unknown. " + CompilationEvidence.Record.inputError :
                "Compilation evidence is Unknown. Check prerequisites can request one readiness compilation after both libraries are technically available.";
            var compatibility = Geurts.GameForge.Compatibility.Editor.CompatibilityPreflight.InspectInstalledPrerequisites();
            result.Compatibility = compatibility.Admitted;
            result.CompatibilityDetails = string.Join(" ", compatibility.Findings ?? Array.Empty<string>());
            string[] paths = AssetDatabase.GetAllAssetPaths();
            UnityEditor.Compilation.Assembly[] graph = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
            result.Odin = CheckLibrary(target, "Odin Inspector", paths, graph, out result.OdinDetails);
            result.Quantum = CheckLibrary(target, "Quantum Console", paths, graph, out result.QuantumDetails);
            result.Steam = SteamPrerequisite.Inspect(paths, graph, out result.SteamDetails);
            result.Entry = VerifyEntry(target, graph, out result.EntryDetails);
            return result;
        }

        public void RequestCompilation() => CompilationEvidence.Request();

        internal static string BusyReason()
        {
            if (BigCrunchService.Active) return "Wait for BigCrunch's package request to finish.";
            if (SteamAcquisition.Busy) return "Wait for the Steamworks.NET package request and compilation to finish.";
            if (NativeAcquisition.ImportPending) return "Finish or cancel Unity's native asset-package import selection.";
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode before setup.";
            if (BuildPipeline.isBuildingPlayer) return "Wait for the current build to finish.";
            if (EditorApplication.isCompiling) return "Wait for compilation and script reload to finish.";
            if (EditorApplication.isUpdating) return "Wait for Unity's asset import to finish.";
            return "";
        }

        private static bool CheckLibrary(InstallationTarget target, string library, string[] paths,
            UnityEditor.Compilation.Assembly[] graph, out string details)
        {
            foreach (var capability in target.capabilities.Where(item => item.library == library))
            {
                Assembly[] assemblies = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().Where(item => item.GetName().Name == capability.assembly).ToArray();
                if (assemblies.Length != 1)
                { details = "Unavailable: " + library + " needs " + capability.assembly + ". Import your licensed library through My Assets or a local .unitypackage, then recheck."; return false; }
                Assembly assembly = assemblies[0];
                if (!CurrentAssembly(assembly, paths, graph))
                { details = "Unknown: " + library + " has no current Editor-compatible imported assembly evidence. Complete the import, compile successfully and recheck."; return false; }
                Type type = assembly.GetType(capability.type, false);
                if (type == null || capability.members.Any(member => type.GetMember(member,
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy).Length == 0))
                { details = "Incompatible API: " + library + " needs " + capability.type + " (" + string.Join(", ", capability.members) + "). Use a compatible vendor release, compile and recheck."; return false; }
            }
            details = "Available: required " + library + " assemblies and APIs. Compilation is checked separately; imported files do not establish licence ownership.";
            return true;
        }

        private static bool CurrentAssembly(Assembly assembly, string[] paths, UnityEditor.Compilation.Assembly[] graph)
        {
            string location;
            try { location = Path.GetFullPath(UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(assembly)); } catch (NotSupportedException) { return false; }
            if (!File.Exists(location)) return false;
            var script = graph.FirstOrDefault(item => item.name == assembly.GetName().Name);
            if (script != null) return script.sourceFiles.Length > 0 && script.sourceFiles.All(File.Exists) &&
                string.Equals(Path.GetFullPath(script.outputPath), location, StringComparison.OrdinalIgnoreCase);
            return paths.Where(path => Path.GetFileName(path) == assembly.GetName().Name + ".dll").Any(path =>
                AssetImporter.GetAtPath(path) is PluginImporter importer && importer.GetCompatibleWithEditor() &&
                string.Equals(Path.GetFullPath(path), location, StringComparison.OrdinalIgnoreCase));
        }

        internal static bool VerifyEntry(InstallationTarget target, UnityEditor.Compilation.Assembly[] graph, out string reason)
        {
            reason = "God's verified Editor entry point is unavailable. Complete imports and compilation, then recheck.";
            Assembly assembly = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().FirstOrDefault(item => item.GetName().Name == target.entryAssembly);
            var compiled = graph.FirstOrDefault(item => item.name == target.entryAssembly);
            var package = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == target.packageId);
            if (assembly == null || compiled == null || package == null || !compiled.sourceFiles.Any(path =>
                Path.GetFullPath(path).StartsWith(Path.GetFullPath(package.resolvedPath) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) ||
                !string.Equals(Path.GetFullPath(compiled.outputPath), Path.GetFullPath(UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(assembly)), StringComparison.OrdinalIgnoreCase)) return false;
            Type type = assembly.GetType(target.entryType, false);
            MethodInfo method = type?.GetMethod(target.entryMethod, BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
            if (method == null || method.ReturnType != typeof(void)) return false;
            MenuItem menu = method.GetCustomAttributes<MenuItem>().SingleOrDefault(item => !item.validate && item.menuItem == target.menuPath);
            if (menu == null) return false;
            int routes = TypeCache.GetMethodsWithAttribute<MenuItem>().Count(item => item.GetCustomAttributes<MenuItem>()
                .Any(attribute => !attribute.validate && attribute.menuItem == target.menuPath));
            if (routes != 1) { reason = "God's menu route is ambiguous. Resolve the duplicate menu provider and recheck."; return false; }
            reason = "Available: " + target.menuPath; return true;
        }
    }
}
