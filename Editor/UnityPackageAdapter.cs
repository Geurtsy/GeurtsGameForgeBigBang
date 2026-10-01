// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.BigBang.Editor
{
    internal sealed class UnityPackageAdapter : IPackageAdapter
    {
        private ListRequest _list;
        private AddRequest _add;
        public bool Busy => _list != null || _add != null;
        public void List()
        {
            if (Busy) throw new InvalidOperationException("A BigBang package request is already active.");
            _list = Client.List(true, true);
        }
        public void Add(string source)
        {
            if (Busy) throw new InvalidOperationException("A BigBang package request is already active.");
            _add = Client.Add(source);
        }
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
        public InstalledGod ReadLocal() => Convert(PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == "com.geurts.gameforge.god"));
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

    internal sealed class GodHandoff : IGodHandoff
    {
        public bool Open(string menuPath) => EditorApplication.ExecuteMenuItem(menuPath);
    }
}
