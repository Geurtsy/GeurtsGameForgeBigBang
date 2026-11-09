// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    internal enum INSTALL_STAGE { NOT_CHECKED, CHECKING, PREREQUISITES, INSTALLING, VALIDATING, COMPILATION_FAILED, INSTALLATION_FAILED, UNKNOWN, READY, CANCELLED, EXISTING_UNSUPPORTED }
    internal enum COMPILE_STATE { UNKNOWN, RUNNING, FAILED, SUCCEEDED }

    [Serializable]
    internal sealed class Capability
    {
        public string library, assembly, type;
        public string[] members;
    }

    [Serializable]
    internal sealed class InstallationTarget
    {
        public int schemaVersion;
        public string packageId, version, repository, commit, unity, menuPath;
        public string entryAssembly, entryType, entryMethod, testedOdin, testedQuantumConsole;
        public Capability[] capabilities;
        internal string Source => repository + "#" + commit;
        internal InstallationTarget Freeze() => JsonUtility.FromJson<InstallationTarget>(JsonUtility.ToJson(this));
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

    internal sealed class InstalledGod
    {
        internal string Id, Version, Source, Repository, Commit;
        internal bool Matches(InstallationTarget target) => Id == target.packageId && Version == target.version &&
            Source == "Git" && Repository == target.repository && Commit == target.commit;
        internal string Description => Version + " / " + Source + " / " + Repository + "#" + Commit;
    }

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

    internal sealed class PackageResult
    {
        internal bool Success;
        internal string Error, Description;
        internal InstalledGod God;
    }

    internal interface IPackageAdapter
    {
        bool Busy { get; }
        void List();
        void Add(string source);
        bool Poll(out PackageResult result);
        InstalledGod ReadLocal();
    }
    internal interface IReadinessProbe
    {
        Readiness Inspect(InstallationTarget target);
        void RequestCompilation();
    }
    internal interface IOperationStore
    {
        OperationRecord Load();
        void Save(OperationRecord record);
    }
    internal interface IGodHandoff { bool Open(string menuPath); }
}
