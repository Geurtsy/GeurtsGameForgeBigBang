// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Reflection;
namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Optional bridge to God's documented public API; no compile or package dependency.</summary>
    internal sealed class FoundationBridge : IDisposable
    {
        private Type _api;
        private bool _attempted;
        private EventInfo _changed;
        private readonly Action _onChanged;
        internal string Reason { get; private set; } = "Local Commandments: not checked. God must compile first.";
        internal string Version { get; private set; }
        internal bool Ready { get; private set; }
        internal bool Available => _api != null;
        internal bool Busy => _api != null && (bool)_api.GetProperty("IsBusy").GetValue(null);
        /// <summary>Retains an observer that refreshes current local evidence when God signals a change.</summary>
        /// <param name="changed">The observer notified when owned local state changes.</param>
        internal FoundationBridge(Action changed) { _onChanged = () => { Inspect(); changed?.Invoke(); }; }
        /// <summary>Discovers the compatible public foundation bridge only after the God installation is verified.</summary>
        /// <param name="godVerified">Whether the existing installed God and its compilation have been verified.</param>
        internal void Connect(bool godVerified)
        {
            if (!godVerified) { Dispose(); Ready = false; Reason = "Verify the installed and compiled God before checking Commandments."; return; }
            if (_attempted) return;
            Type api = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().FirstOrDefault(item => item.GetName().Name == "Geurts.GameForge.God.Editor")?.GetType("Geurts.GameForge.God.Editor.CommandmentsIntegration");
            Dispose(); _attempted = true;
            if (api == null || !System.Version.TryParse(api.GetField("ApiVersion", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string, out var version) || version < new System.Version(1, 3, 0) || version.Major != 1)
            { Reason = "God's public foundation API 1.3 is unavailable. Update God to 0.44.0 or newer through God."; return; }
            _api = api; _changed = api.GetEvent("Changed", BindingFlags.Public | BindingFlags.Static);
            if (_changed != null && _changed.EventHandlerType == typeof(Action)) _changed.AddEventHandler(null, _onChanged);
            Reason = "God compiled. Check local foundation explicitly; remote comparison is separate.";
        }
        /// <summary>Reads local Commandments readiness through God's public API and reports any failure.</summary>
        internal void Inspect()
        {
            Ready = false; Version = null;
            if (_api == null) return;
            if (Busy) { Reason = "God is updating Commandments; local readiness will be checked when the operation finishes."; return; }
            try
            {
                object result = _api.GetMethod("InspectLocalFoundation", Type.EmptyTypes).Invoke(null, null);
                var type = result.GetType(); Ready = (bool)type.GetProperty("Ready").GetValue(result);
                Version = type.GetProperty("Version").GetValue(result) as string; Reason = type.GetProperty("Reason").GetValue(result) as string;
            }
            catch (Exception error) { Reason = "Local foundation check failed: " + error.GetBaseException().Message; }
        }
        /// <summary>Invokes God's separately owned explicit Commandments update action after admission.</summary>
        internal void Update()
        {
            RequireAction(); _api.GetMethod("UpdateCommandments", Type.EmptyTypes).Invoke(null, null);
        }
        /// <summary>Opens the verified owner's Commandments window through its public API.</summary>
        internal void Open() { if (_api == null) throw new InvalidOperationException(Reason); _api.GetMethod("OpenWindow", Type.EmptyTypes).Invoke(null, null); }
        /// <summary>Rejects a foundation action when its public owner reports it unavailable.</summary>
        private void RequireAction()
        {
            if (_api == null) throw new InvalidOperationException(Reason);
            string blocked = _api.GetProperty("ActionUnavailableReason").GetValue(null) as string;
            if (!string.IsNullOrEmpty(blocked)) throw new InvalidOperationException(blocked);
        }
        /// <summary>Removes the God observer and clears the locally retained bridge state.</summary>
        public void Dispose()
        {
            if (_changed != null && _api != null && _changed.EventHandlerType == typeof(Action)) _changed.RemoveEventHandler(null, _onChanged);
            _changed = null; _api = null; _attempted = false; Ready = false; Version = null;
        }
    }
}
