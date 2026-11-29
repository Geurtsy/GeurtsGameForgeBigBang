// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Compares complete Unity Editor versions without treating a minimum as an exact host requirement.</summary>
    internal static class UnityVersion
    {
        internal const string Minimum = "6000.6.3f1";
        private static readonly Regex _format = new Regex(@"\A([0-9]+)\.([0-9]+)\.([0-9]+)([abcfp])([0-9]+)\z", RegexOptions.CultureInvariant);

        /// <summary>Compares supported Unity version components and release channels numerically.</summary>
        /// <param name="current">The exact detected Unity version.</param>
        /// <param name="minimum">The declared minimum supported Unity version.</param>
        /// <returns>True when the current Editor satisfies the valid requested minimum.</returns>
        internal static bool IsAtLeast(string current, string minimum)
        {
            if (!TryParse(current, out Version currentCore, out int currentChannel, out int currentRevision) ||
                !TryParse(minimum, out Version minimumCore, out int minimumChannel, out int minimumRevision)) return false;
            int coreComparison = currentCore.CompareTo(minimumCore);
            if (coreComparison != 0) return coreComparison > 0;
            if (currentChannel != minimumChannel) return currentChannel > minimumChannel;
            return currentRevision >= minimumRevision;
        }

        /// <summary>Combines the manifest series and release into an eligible Unity minimum.</summary>
        /// <param name="unity">The supported Unity series from the package manifest.</param>
        /// <param name="unityRelease">The release portion paired with the manifest’s Unity series.</param>
        /// <param name="minimum">Receives the validated manifest minimum when parsing succeeds.</param>
        /// <returns>True when the declarations form a supported minimum version.</returns>
        internal static bool TryManifestMinimum(string unity, string unityRelease, out string minimum)
        {
            minimum = null;
            if (!Regex.IsMatch(unity ?? "", @"\A[0-9]+\.[0-9]+\z", RegexOptions.CultureInvariant)) return false;
            // An omitted unityRelease declares no patch/channel restriction within the named Editor series.
            string candidate = unity + "." + (string.IsNullOrEmpty(unityRelease) ? "0a0" : unityRelease);
            if (!TryParse(candidate, out _, out _, out _)) return false;
            minimum = candidate;
            return true;
        }

        /// <summary>Parses the Unity core version, channel and patch revision from its exact spelling.</summary>
        /// <param name="value">The supplied version text or fixture value to parse or vary.</param>
        /// <param name="core">Receives the major, minor and patch version.</param>
        /// <param name="channel">Receives the parsed release channel precedence.</param>
        /// <param name="revision">Receives the revision within the release channel.</param>
        /// <returns>True when the version has a supported parse.</returns>
        private static bool TryParse(string value, out Version core, out int channel, out int revision)
        {
            core = null; channel = 0; revision = 0;
            Match match = _format.Match(value ?? "");
            if (!match.Success || !TryNumber(match.Groups[1].Value, out int major) ||
                !TryNumber(match.Groups[2].Value, out int minor) || !TryNumber(match.Groups[3].Value, out int patch) ||
                !TryNumber(match.Groups[5].Value, out revision)) return false;
            core = new Version(major, minor, patch);
            channel = "abcfp".IndexOf(match.Groups[4].Value[0]);
            return true;
        }

        /// <summary>Parses a nonnegative version component with culture-independent decimal rules.</summary>
        /// <param name="value">The supplied version text or fixture value to parse or vary.</param>
        /// <param name="number">Receives the parsed numeric component.</param>
        /// <returns>True when the component fits the expected numeric format.</returns>
        private static bool TryNumber(string value, out int number) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }
}
