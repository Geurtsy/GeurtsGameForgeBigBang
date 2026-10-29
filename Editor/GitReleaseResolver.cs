// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor
{
    internal sealed class ReleaseResult
    {
        internal InstallationTarget Target;
        internal string Error;
    }
    internal interface IReleaseResolver : IDisposable
    {
        bool Busy { get; }
        void Begin();
        bool Poll(out ReleaseResult result);
        void Cancel();
    }

    /// <summary>Reads stable release tags from the official repository only after an explicit action.</summary>
    internal sealed class GitReleaseResolver : IReleaseResolver
    {
        internal sealed class ReleaseTag
        {
            internal string Name, Commit;
            internal Version Version;
        }
        /// <summary>Root package identity read from the exact stable Git revision.</summary>
        [Serializable] private sealed class Manifest { public string name = "", version = "", unity = "", unityRelease = ""; }
        private sealed class Snapshot { internal ReleaseTag Tag; internal string Manifest; }
        private readonly InstallationTarget _profile;
        private readonly string _root;
        private readonly string _unityVersion;
        private CancellationTokenSource _cancellation;
        private Task<Snapshot> _task;
        private ReleaseTag[] _tags;
        private int _index;
        private string _cache;
        private InstalledGod _installedSelection;
        private readonly object _processLock = new object();
        private Process _process;
        public bool Busy => _task != null;

        internal GitReleaseResolver(InstallationTarget profile, string projectRoot)
        { _profile = profile.Freeze(); _root = Path.GetFullPath(projectRoot); _unityVersion = Application.unityVersion; }

        /// <summary>Starts an explicit repository read; never submits a package installation.</summary>
        public void Begin()
        {
            if (Busy) throw new InvalidOperationException("A God release check is already running.");
            _cancellation = new CancellationTokenSource(); _index = 0;
            _cache = Path.Combine(_root, "Library", "GeurtsGameForgeBigBang", "ReleaseCache", "metadata");
            ValidateCachePath();
            _task = Task.Run(() =>
            {
                string refs = Git("ls-remote", "--tags", _profile.repository);
                _tags = ParseTags(refs).Where(tag => tag.Version >= Version.Parse(_profile.version)).ToArray();
                if (_installedSelection != null)
                    _tags = _tags.Where(tag => tag.Commit == _installedSelection.Commit && tag.Version.ToString() == _installedSelection.Version).ToArray();
                if (_tags.Length == 0) throw new IOException("No supported stable God release tags were found.");
                ValidateCachePath(); Directory.CreateDirectory(_cache); ValidateCachePath();
                Git("init", "--bare", _cache);
                return Fetch(_tags[0]);
            });
        }

        /// <summary>Verifies an existing official stable installation without selecting a newer or lower release.</summary>
        internal void BeginInstalled(InstalledGod installed)
        {
            if (installed == null || installed.Source != "Git" || installed.Repository != _profile.repository)
                throw new InvalidOperationException("Existing God uses an unsupported source. Preserve it and reconcile through Unity Package Manager separately.");
            _installedSelection = installed;
            Begin();
        }

        /// <summary>Returns a verified release or a visible failure on the Editor thread.</summary>
        public bool Poll(out ReleaseResult result)
        {
            result = null;
            if (_task == null || !_task.IsCompleted) return false;
            Task<Snapshot> completed = _task; _task = null;
            try
            {
                Snapshot snapshot = completed.GetAwaiter().GetResult();
                if (!TryTarget(snapshot.Tag, snapshot.Manifest, _profile, _unityVersion, out InstallationTarget target))
                {
                    if (++_index >= _tags.Length) throw new IOException("No published God release supports the current Unity " + _unityVersion + " Editor and this API profile. BigBang requires " + UnityVersion.Minimum + " or newer.");
                    _task = Task.Run(() => Fetch(_tags[_index])); return false;
                }
                result = new ReleaseResult { Target = target };
            }
            catch (Exception exception) { result = new ReleaseResult { Error = "God release check failed. " + exception.Message + " Check Git access, then check again. No bundled or cached target will be installed." }; }
            _cancellation.Dispose(); _cancellation = null;
            return true;
        }

        private Snapshot Fetch(ReleaseTag tag)
        {
            Git("-C", _cache, "fetch", "--depth=1", "--no-tags", _profile.repository, "refs/tags/" + tag.Name);
            string fetched = Git("-C", _cache, "rev-parse", "FETCH_HEAD^{commit}").Trim();
            if (fetched != tag.Commit) throw new IOException("The release tag changed during verification. Check again before installing.");
            var snapshot = new Snapshot { Tag = tag, Manifest = Git("-C", _cache, "show", tag.Commit + ":package.json") };
            // Only this fixed, private metadata repository is compacted; live Unity caches are never touched.
            Git("-C", _cache, "gc", "--prune=now");
            return snapshot;
        }

        internal static ReleaseTag[] ParseTags(string refs)
        {
            var tags = new Dictionary<string, ReleaseTag>(StringComparer.Ordinal);
            foreach (string line in (refs ?? "").Split('\n'))
            {
                Match match = Regex.Match(line.Trim(), @"^(?<hash>[a-f0-9]{40})\s+refs/tags/(?<name>v(?<version>\d+\.\d+\.\d+))(?<peeled>\^\{\})?$");
                if (!match.Success || !Version.TryParse(match.Groups["version"].Value, out Version version)) continue;
                string name = match.Groups["name"].Value;
                if (!tags.ContainsKey(name) || match.Groups["peeled"].Success)
                    tags[name] = new ReleaseTag { Name = name, Version = version, Commit = match.Groups["hash"].Value };
            }
            return tags.Values.OrderByDescending(tag => tag.Version).ToArray();
        }

        internal static bool TryTarget(ReleaseTag tag, string json, InstallationTarget profile, out InstallationTarget target)
            => TryTarget(tag, json, profile, Application.unityVersion, out target);

        internal static bool TryTarget(ReleaseTag tag, string json, InstallationTarget profile, string currentUnity, out InstallationTarget target)
        {
            target = null;
            Manifest manifest = JsonUtility.FromJson<Manifest>(json);
            if (manifest == null || manifest.name != profile.packageId || manifest.version != tag.Version.ToString())
                throw new IOException("The published God tag and package identity/version do not match.");
            if (!UnityVersion.TryManifestMinimum(manifest.unity, manifest.unityRelease, out string minimum))
                throw new IOException("God's manifest has no valid Unity minimum.");
            if (!UnityVersion.IsAtLeast(currentUnity, profile.unity) || !UnityVersion.IsAtLeast(currentUnity, minimum)) return false;
            target = profile.Freeze(); target.version = manifest.version; target.commit = tag.Commit;
            // Preserve the selected release's stricter minimum for dispatch, reload and readiness revalidation.
            if (UnityVersion.IsAtLeast(minimum, profile.unity)) target.unity = minimum;
            target.Validate();
            return true;
        }

        private string Git(params string[] arguments)
        {
            _cancellation.Token.ThrowIfCancellationRequested(); ValidateCachePath();
            var start = new ProcessStartInfo("git", string.Join(" ", arguments.Select(value => "\"" + value + "\"")))
            { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = _root };
            start.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
            start.EnvironmentVariables["GCM_INTERACTIVE"] = "Never";
            using (var process = Process.Start(start))
            {
                if (process == null) throw new IOException("Git could not start. Install Git for Windows and restart Unity.");
                lock (_processLock)
                {
                    _process = process;
                    if (_cancellation.IsCancellationRequested && !process.HasExited) process.Kill();
                }
                try
                {
                Task<string> output = process.StandardOutput.ReadToEndAsync(), error = process.StandardError.ReadToEndAsync();
                var timer = Stopwatch.StartNew();
                while (!process.WaitForExit(100))
                    if (_cancellation.IsCancellationRequested || timer.Elapsed.TotalSeconds > 90)
                    { process.Kill(); process.WaitForExit(); throw new IOException("Git release check cancelled or timed out."); }
                string stdout = output.GetAwaiter().GetResult(), stderr = error.GetAwaiter().GetResult();
                if (process.ExitCode != 0) throw new IOException("Git returned " + process.ExitCode + ": " + stderr.Substring(0, Math.Min(stderr.Length, 2048)));
                return stdout;
                }
                finally { lock (_processLock) { if (_process == process) _process = null; } }
            }
        }

        private void ValidateCachePath()
        {
            if (!_cache.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || _cache.Contains('"'))
                throw new IOException("Invalid release cache path.");
            string path = _cache;
            while (path != null)
            {
                if ((Directory.Exists(path) || File.Exists(path)) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("God release cache refuses reparse points.");
                if (string.Equals(path, _root, StringComparison.OrdinalIgnoreCase)) break;
                path = Path.GetDirectoryName(path);
            }
        }
        /// <summary>Cancels the read and terminates only its owned Git process.</summary>
        public void Cancel()
        {
            _cancellation?.Cancel();
            lock (_processLock)
            {
                try { if (_process != null && !_process.HasExited) _process.Kill(); }
                catch (InvalidOperationException) { /* The owned process already exited. */ }
            }
        }
        /// <summary>Stops owned work before an Editor reload or shutdown.</summary>
        public void Dispose()
        {
            Cancel();
            _task?.ContinueWith(completed => { var ignored = completed.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
        }
    }
}
