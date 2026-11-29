// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Owns the native Unity inventory and installation request handles used by BigBang.</summary>
    internal sealed class UnityPackageAdapter : IPackageAdapter
    {
        private ListRequest _list;
        private AddRequest _add;
        public bool Busy => _list != null || _add != null;
        /// <summary>Requests the local resolved package inventory while no installer request is active.</summary>
        public void List()
        {
            if (Busy) throw new InvalidOperationException("A BigBang package request is already active.");
            _list = Client.List(true, true);
        }
        /// <summary>Starts one supported Unity add request for the exact selected source.</summary>
        /// <param name="source">The exact package source used by the request or fixture.</param>
        public void Add(string source)
        {
            if (Busy) throw new InvalidOperationException("A BigBang package request is already active.");
            _add = Client.Add(source);
        }
        /// <summary>Consumes the completed native request and preserves its observed error or package data.</summary>
        /// <param name="result">Receives the completed package result, or null while pending.</param>
        /// <returns>True when a completed result was returned.</returns>
        public bool Poll(out PackageResult result)
        {
            result = null;
            if (_list != null && _list.IsCompleted)
            {
                result = new PackageResult { Success = _list.Status == StatusCode.Success,
                    Error = _list.Error?.message, Description = _list.Status.ToString(),
                    God = _list.Status == StatusCode.Success ? Convert(_list.Result.FirstOrDefault(item => item.name == "com.geurts.gameforge.god")) : null };
                _list = null; return true;
            }
            if (_add != null && _add.IsCompleted)
            {
                result = new PackageResult { Success = _add.Status == StatusCode.Success,
                    Error = _add.Error?.message, Description = _add.Status + ": " + (_add.Result?.packageId ?? _add.Error?.message),
                    God = _add.Status == StatusCode.Success ? Convert(_add.Result) : null };
                _add = null; return true;
            }
            return false;
        }
        /// <summary>Reads the installed God package from Unity's registered inventory.</summary>
        /// <returns>The current local God observation, or null when absent.</returns>
        public InstalledGod ReadLocal() => Convert(PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == "com.geurts.gameforge.god"));
        /// <summary>Extracts the version, package source, official repository and commit from Unity metadata.</summary>
        /// <param name="package">The package metadata or name supplied by the owning Unity operation.</param>
        /// <returns>The resolved God identity, or null when absent.</returns>
        internal static InstalledGod Convert(PackageInfo package)
        {
            if (package == null) return null;
            string repository = "";
            string packageId = package.packageId ?? "";
            int at = packageId.IndexOf('@');
            if (at >= 0) repository = packageId.Substring(at + 1).Split('#')[0];
            return new InstalledGod { Id = package.name, Version = package.version, Source = package.source.ToString(),
                Repository = repository, Commit = package.git?.hash ?? "" };
        }
    }

    /// <summary>Opens the verified God menu through Unity's native menu dispatcher.</summary>
    internal sealed class GodHandoff : IGodHandoff
    {
        /// <summary>Executes the supplied God menu handoff through Unity.</summary>
        /// <param name="menuPath">The supported Editor menu path for the verified owner.</param>
        /// <returns>True when the requested menu action ran.</returns>
        public bool Open(string menuPath) => EditorApplication.ExecuteMenuItem(menuPath);
    }
}
