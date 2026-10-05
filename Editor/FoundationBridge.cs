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
        internal FoundationBridge(Action changed) { _onChanged = () => { Inspect(); changed?.Invoke(); }; }
        internal void Connect(bool godVerified)
        {
            if (!godVerified) { Dispose(); Ready = false; Reason = "Verify the installed and compiled God before checking Commandments."; return; }
            if (_attempted) return;
            Type api = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(item => item.GetName().Name == "Geurts.GameForge.God.Editor")?.GetType("Geurts.GameForge.God.Editor.CommandmentsIntegration");
            if (api == _api) return;
            Dispose(); _attempted = true;
            if (api == null || !System.Version.TryParse(api.GetField("ApiVersion", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string, out var version) || version < new System.Version(1, 1, 0) || version.Major != 1)
            { Reason = "God's public foundation API 1.1 is unavailable. Update God to 0.34.0 or newer through God."; return; }
            _api = api; _changed = api.GetEvent("Changed", BindingFlags.Public | BindingFlags.Static);
            if (_changed != null && _changed.EventHandlerType == typeof(Action)) _changed.AddEventHandler(null, _onChanged);
            Reason = "God compiled. Check local foundation explicitly; remote comparison is separate.";
        }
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
        internal void Update()
        {
            RequireAction(); _api.GetMethod("UpdateCommandments", Type.EmptyTypes).Invoke(null, null);
        }
        internal void Open() { if (_api == null) throw new InvalidOperationException(Reason); _api.GetMethod("OpenWindow", Type.EmptyTypes).Invoke(null, null); }
        private void RequireAction()
        {
            if (_api == null) throw new InvalidOperationException(Reason);
            string blocked = _api.GetProperty("ActionUnavailableReason").GetValue(null) as string;
            if (!string.IsNullOrEmpty(blocked)) throw new InvalidOperationException(blocked);
        }
        public void Dispose()
        {
            if (_changed != null && _api != null && _changed.EventHandlerType == typeof(Action)) _changed.RemoveEventHandler(null, _onChanged);
            _changed = null; _api = null; _attempted = false; Ready = false; Version = null;
        }
    }
}
