// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    internal enum INSTALL_STAGE { NOT_CHECKED, CHECKING, PREREQUISITES, INSTALLING, VALIDATING, COMPILATION_FAILED, INSTALLATION_FAILED, UNKNOWN, READY, CANCELLED, EXISTING_UNSUPPORTED }
    internal enum COMPILE_STATE { UNKNOWN, RUNNING, FAILED, SUCCEEDED }

    /// <summary>Declares the exact managed assembly and API shape required for one vendor capability.</summary>
    [Serializable]
    internal sealed class Capability
    {
        public string library, assembly, type;
        public string[] members;
    }

    /// <summary>Describes the supported God source, Unity floor and required local capabilities.</summary>
    [Serializable]
    internal sealed class InstallationTarget
    {
        public int schemaVersion;
        public string packageId, version, repository, commit, unity, menuPath;
        public string entryAssembly, entryType, entryMethod, testedOdin, testedQuantumConsole;
        public Capability[] capabilities;
        internal string Source => repository + "#" + commit;
        /// <summary>Copies the release target so a pending operation retains the exact selected source.</summary>
        /// <returns>The independently frozen installation target.</returns>
        internal InstallationTarget Freeze() => JsonUtility.FromJson<InstallationTarget>(JsonUtility.ToJson(this));
        /// <summary>Rejects an invalid installer schema, target identity or capability declaration.</summary>
        internal void Validate()
        {
            if (schemaVersion != 1 || packageId != "com.geurts.gameforge.god" ||
                repository != "https://github.com/Geurtsy/com.geurts.gameforge.god.git" ||
                !Regex.IsMatch(commit ?? "", "^[0-9a-f]{40}$") ||
                !Regex.IsMatch(version ?? "", "^\\d+\\.\\d+\\.\\d+$") || !UnityVersion.IsAtLeast(unity, UnityVersion.Minimum) ||
                menuPath != "Tools/Geurts Game Forge/Game Forge God" ||
                entryAssembly != "Geurts.GameForge.God.Editor" ||
                entryType != "Geurts.GameForge.God.Editor.BrickManagerWindow" || entryMethod != "Open" ||
                capabilities == null || capabilities.Length == 0 ||
                capabilities.Any(item => item == null || string.IsNullOrEmpty(item.assembly) || string.IsNullOrEmpty(item.type) ||
                    item.members == null || item.members.Any(string.IsNullOrEmpty) ||
                    item.library != "Odin Inspector" && item.library != "Quantum Console") ||
                !capabilities.Any(item => item.library == "Odin Inspector") || !capabilities.Any(item => item.library == "Quantum Console"))
                throw new InvalidOperationException("Unsupported BigBang installation definition. Reinstall the published BigBang package.");
        }
    }

    /// <summary>Stores the operation session, frozen source, native result and verification state.</summary>
    [Serializable]
    internal sealed class OperationRecord
    {
        public int schemaVersion = 1;
        public string session, operationId, message, nativeResult, error, handoffError;
        public InstallationTarget target;
        public INSTALL_STAGE stage;
        public bool dispatched, requestCompleted, requestSucceeded, compilationRequested, inventoryKnown;
        public int compilationAtStart;
    }

    /// <summary>Carries the observed version, source and Git identity of the installed God package.</summary>
    internal sealed class InstalledGod
    {
        internal string Id, Version, Source, Repository, Commit;
        /// <summary>Checks the resolved God identity against the exact frozen Git target.</summary>
        /// <param name="target">The exact God source and compatibility profile to inspect.</param>
        /// <returns>True only when package, version, source, repository and commit agree.</returns>
        internal bool Matches(InstallationTarget target) => Id == target.packageId && Version == target.version &&
            Source == "Git" && Repository == target.repository && Commit == target.commit;
        internal string Description => Version + " / " + Source + " / " + Repository + "#" + Commit;
    }

    /// <summary>Carries observed host, Unity, prerequisites, compilation and handoff evidence.</summary>
    internal sealed class Readiness
    {
        internal bool SupportedHost, SupportedUnity, Compatibility, Odin, Quantum, Steam, Entry;
        internal string Host, Unity, MinimumUnity, BusyReason, CompatibilityDetails, OdinDetails, QuantumDetails, SteamDetails, CompileDetails, EntryDetails;
        internal COMPILE_STATE Compilation;
        internal int CompilationSerial;
        internal string BlockReason => GodBlockReason;
        internal string GodBlockReason
        {
            get
            {
                if (!SupportedHost) return "Use the supported Windows Editor host. " + Host;
                if (!SupportedUnity) return "Use Unity " + (MinimumUnity ?? UnityVersion.Minimum) + " or newer. Detected: " + Unity;
                if (!string.IsNullOrEmpty(BusyReason)) return BusyReason;
                if (!Compatibility) return CompatibilityDetails ?? "Validate required prerequisites in Compatibility before installing God.";
                if (!Odin) return OdinDetails;
                if (!Quantum) return QuantumDetails;
                if (!Steam) return string.IsNullOrEmpty(SteamDetails) ? "Steam API is required. Add Steamworks.NET, then check prerequisites." : SteamDetails;
                if (Compilation != COMPILE_STATE.SUCCEEDED) return CompileDetails;
                return "";
            }
        }
    }

    /// <summary>Carries the terminal native package operation status and resolved God observation.</summary>
    internal sealed class PackageResult
    {
        internal bool Success;
        internal string Error, Description;
        internal InstalledGod God;
    }

    internal interface IPackageAdapter
    {
        bool Busy { get; }
        /// <summary>Requests a local package inventory for explicit setup validation.</summary>
        void List();
        /// <summary>Requests one Unity installation of the explicitly frozen source.</summary>
        /// <param name="source">The exact package source used by the request or fixture.</param>
        void Add(string source);
        /// <summary>Retrieves the completed native package result if one is available.</summary>
        /// <param name="result">Receives the completed package result, or null while pending.</param>
        /// <returns>True when a terminal request result was consumed.</returns>
        bool Poll(out PackageResult result);
        /// <summary>Reads the current registered God package without starting a network lookup.</summary>
        /// <returns>The observed God package or null when absent.</returns>
        InstalledGod ReadLocal();
    }
    internal interface IReadinessProbe
    {
        /// <summary>Inspects the prerequisites and compilation evidence for the specified God target.</summary>
        /// <param name="target">The exact God source and compatibility profile to inspect.</param>
        /// <returns>The local readiness report used by the controller.</returns>
        Readiness Inspect(InstallationTarget target);
        /// <summary>Requests one supported Unity compilation for explicit readiness verification.</summary>
        void RequestCompilation();
    }
    internal interface IOperationStore
    {
        /// <summary>Loads the previously saved installation operation record.</summary>
        /// <returns>The retained record or null when absent.</returns>
        OperationRecord Load();
        /// <summary>Records the current installation operation for reload recovery.</summary>
        /// <param name="record">The installer or removal state maintained by the owning controller.</param>
        void Save(OperationRecord record);
    }
    internal interface IGodHandoff {
    /// <summary>Invokes the verified God's supported Editor menu handoff.</summary>
    /// <param name="menuPath">The supported Editor menu path for the verified owner.</param>
    /// <returns>True if Unity executes the requested menu item.</returns>
    bool Open(string menuPath); }
}
