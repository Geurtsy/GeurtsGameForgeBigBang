// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    internal sealed class OperationStore : IOperationStore
    {
        private readonly string _root, _directory;
        internal OperationStore(string projectRoot)
        {
            _root = Path.GetFullPath(projectRoot);
            _directory = Path.Combine(_root, "Library", "GeurtsGameForgeBigBang");
        }
        private string FilePath => Path.Combine(_directory, "operation.json");
        private void ValidatePath()
        {
            string path = _directory;
            while (path != null)
            {
                if ((Directory.Exists(path) || File.Exists(path)) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Operation storage refuses a reparse point: " + path);
                if (string.Equals(path, _root, StringComparison.OrdinalIgnoreCase)) break;
                path = Path.GetDirectoryName(path);
            }
            foreach (string file in new[] { FilePath, FilePath + ".tmp" })
                if (File.Exists(file) && (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Operation storage refuses a linked file.");
        }
        public OperationRecord Load()
        {
            ValidatePath();
            if (!File.Exists(FilePath)) return null;
            if (new FileInfo(FilePath).Length > 256 * 1024) throw new IOException("Operation record exceeds its supported size.");
            string json = File.ReadAllText(FilePath);
            OperationRecord record = JsonUtility.FromJson<OperationRecord>(json);
            if (record == null || record.schemaVersion != 1 || !Enum.IsDefined(typeof(INSTALL_STAGE), record.stage))
                throw new IOException("Malformed or unsupported saved BigBang operation.");
            // Unity serializes a null inline class as an empty object. A read-only check has no target.
            InstallationTarget target = record.target;
            if (!record.dispatched && target != null && target.schemaVersion == 0 &&
                new[] { target.packageId, target.version, target.repository, target.commit, target.unity,
                    target.menuPath, target.entryAssembly, target.entryType, target.entryMethod,
                    target.testedOdin, target.testedQuantumConsole }.All(string.IsNullOrEmpty) &&
                (target.capabilities == null || target.capabilities.Length == 0)) record.target = null;
            if (record.dispatched && record.target == null) throw new IOException("Dispatched operation has no frozen target.");
            record.target?.Validate();
            return record;
        }
        /// <summary>Commits complete operation state, retaining the prior record if safe replacement cannot finish.</summary>
        /// <param name="record">The controller-owned intent or result to persist before further installation work.</param>
        public void Save(OperationRecord record)
        {
            ValidatePath(); Directory.CreateDirectory(_directory); ValidatePath();
            File.WriteAllText(FilePath + ".tmp", JsonUtility.ToJson(record, true), new UTF8Encoding(false));
            Promote(FilePath + ".tmp", FilePath, ValidatePath);
        }

        // Windows error 1175 leaves both names intact. A short-lived delete-sharing conflict
        // can clear without rewriting or deleting either record; other failures are not retried.
        internal static void Promote(string temporary, string destination, Action validate,
            Action<string, string> replace = null, Action<int> pause = null)
        {
            for (int attempt = 0; ; attempt++)
            {
                validate();
                try
                {
                    if (File.Exists(destination)) (replace ?? Replace)(temporary, destination);
                    else File.Move(temporary, destination);
                    return;
                }
                catch (IOException error) when ((error.HResult & 0xffff) == 1175 && attempt < 4 &&
                    File.Exists(destination) && File.Exists(temporary))
                {
                    (pause ?? System.Threading.Thread.Sleep)(20);
                }
            }
        }

        private static void Replace(string temporary, string destination) => File.Replace(temporary, destination, null);
    }
}
