// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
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
            result.CompileDetails = DescribeCompilation(result.Compilation);
            var compatibility = Geurts.GameForge.Compatibility.Editor.CompatibilityPreflight.InspectInstalledPrerequisites();
            result.Compatibility = compatibility.Admitted;
            result.CompatibilityDetails = string.Join(" ", compatibility.Findings ?? Array.Empty<string>());
            string[] paths = AssetDatabase.GetAllAssetPaths();
            UnityEditor.Compilation.Assembly[] graph = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
            var loaded = IndexLoadedAssemblies();
            result.Odin = CheckLibrary(target, "Odin Inspector", paths, graph, loaded, out result.OdinDetails);
            result.Quantum = CheckLibrary(target, "Quantum Console", paths, graph, loaded, out result.QuantumDetails);
            result.Steam = SteamPrerequisite.Inspect(paths, graph, out result.SteamDetails, loaded);
            result.Entry = VerifyEntry(target, graph, out result.EntryDetails, loaded);
            return result;
        }

        /// <summary>Groups the current loaded assemblies for one readiness observation, retaining duplicates.</summary>
        internal static ILookup<string, Assembly> IndexLoadedAssemblies() => UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()
            .ToLookup(assembly => assembly.GetName().Name, StringComparer.Ordinal);

        /// <summary>Describes the observed compiler state and retains any actionable input failure.</summary>
        internal static string DescribeCompilation(COMPILE_STATE compilation) =>
            compilation == COMPILE_STATE.SUCCEEDED ? "Successful compilation observed in this Unity session." :
            compilation == COMPILE_STATE.FAILED ? "Resolve Unity Console compilation errors, then compile successfully and recheck.\n" + CompilationEvidence.Record.errors :
            compilation == COMPILE_STATE.RUNNING ? "Wait for Unity's compilation and script reload to finish." :
            !string.IsNullOrEmpty(CompilationEvidence.Record.inputError) ? "Compilation evidence is Unknown. " + CompilationEvidence.Record.inputError :
            "Compilation evidence is Unknown. Check prerequisites can request one readiness compilation after both libraries are technically available.";

        /// <summary>Requests a native Unity compilation through the session evidence owner.</summary>
        public void RequestCompilation() => CompilationEvidence.Request();

        /// <summary>Reports the first current host activity that prevents readiness inspection or setup.</summary>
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

        /// <summary>Verifies current assembly participation once per vendor identity and checks every required API.</summary>
        internal static bool CheckLibrary(InstallationTarget target, string library, string[] paths,
            UnityEditor.Compilation.Assembly[] graph, ILookup<string, Assembly> loaded, out string details)
        {
            var admitted = new Dictionary<string, Assembly>(StringComparer.Ordinal);
            foreach (var capability in target.capabilities.Where(item => item.library == library))
            {
                if (!admitted.TryGetValue(capability.assembly, out Assembly assembly))
                {
                    var assemblies = loaded[capability.assembly].Take(2).ToArray();
                    if (assemblies.Length != 1)
                    { details = "Unavailable: " + library + " needs " + capability.assembly + ". Import your licensed library through My Assets or a local .unitypackage, then recheck."; return false; }
                    assembly = assemblies[0];
                    if (!CurrentAssembly(assembly, capability.assembly, paths, graph))
                    { details = "Unknown: " + library + " has no current Editor-compatible imported assembly evidence. Complete the import, compile successfully and recheck."; return false; }
                    admitted.Add(capability.assembly, assembly);
                }
                Type type = assembly.GetType(capability.type, false);
                if (type == null || capability.members.Any(member => type.GetMember(member,
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy).Length == 0))
                { details = "Incompatible API: " + library + " needs " + capability.type + " (" + string.Join(", ", capability.members) + "). Use a compatible vendor release, compile and recheck."; return false; }
            }
            details = "Available: required " + library + " assemblies and APIs. Compilation is checked separately; imported files do not establish licence ownership.";
            return true;
        }

        /// <summary>Matches a loaded binary to current Editor compilation or an Editor-compatible plug-in import.</summary>
        private static bool CurrentAssembly(Assembly assembly, string assemblyName, string[] paths, UnityEditor.Compilation.Assembly[] graph)
        {
            string location;
            try { location = Path.GetFullPath(UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(assembly)); } catch (NotSupportedException) { return false; }
            if (!File.Exists(location)) return false;
            var script = graph.FirstOrDefault(item => item.name == assemblyName);
            if (script != null) return script.sourceFiles.Length > 0 && script.sourceFiles.All(File.Exists) &&
                string.Equals(Path.GetFullPath(script.outputPath), location, StringComparison.OrdinalIgnoreCase);
            string fileName = assemblyName + ".dll";
            return paths.Any(path => Path.GetFileName(path) == fileName && AssetImporter.GetAtPath(path) is PluginImporter importer && importer.GetCompatibleWithEditor() &&
                string.Equals(Path.GetFullPath(path), location, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Verifies God’s current installed assembly, static entry point and unique menu route.</summary>
        internal static bool VerifyEntry(InstallationTarget target, UnityEditor.Compilation.Assembly[] graph, out string reason, ILookup<string, Assembly> loaded = null)
        {
            reason = "God's verified Editor entry point is unavailable. Complete imports and compilation, then recheck.";
            var assembly = loaded != null ? loaded[target.entryAssembly].FirstOrDefault() :
                UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().FirstOrDefault(item => item.GetName().Name == target.entryAssembly);
            var compiled = graph.FirstOrDefault(item => item.name == target.entryAssembly);
            var package = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == target.packageId);
            if (assembly == null || compiled == null || package == null) return false;
            string packagePrefix = Path.GetFullPath(package.resolvedPath) + Path.DirectorySeparatorChar;
            if (!compiled.sourceFiles.Any(path => Path.GetFullPath(path).StartsWith(packagePrefix, StringComparison.OrdinalIgnoreCase)) ||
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
