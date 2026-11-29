// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.BigBang.Editor.Tests
{
    /// <summary>Exercises strict comparisons and manifest admission for supported Unity Editor versions.</summary>
    internal sealed class UnityVersionTests
    {
        /// <summary>Verifies that the floor and numerically newer Editor releases satisfy minimum-version admission.</summary>
        /// <param name="current">The candidate Editor version.</param>
        [TestCase("6000.6.3f1")][TestCase("6000.6.3f2")][TestCase("6000.6.3p1")]
        [TestCase("6000.6.5f1")][TestCase("6000.6.10f1")][TestCase("6000.7.0f1")][TestCase("6001.0.0f1")]
        public void MinimumAndNewerEditorsAreAccepted(string current) =>
            Assert.That(UnityVersion.IsAtLeast(current, UnityVersion.Minimum), Is.True);

        /// <summary>Verifies that older cores and prereleases below the final minimum remain blocked.</summary>
        /// <param name="current">The candidate Editor version.</param>
        [TestCase("6000.6.2f99")][TestCase("6000.6.3f0")][TestCase("6000.6.3a99")]
        [TestCase("6000.6.3b99")][TestCase("6000.6.3c99")][TestCase("6000.5.99f99")][TestCase("2023.2.99f99")]
        public void OlderEditorsAndPreFinalMinimumAreRejected(string current) =>
            Assert.That(UnityVersion.IsAtLeast(current, UnityVersion.Minimum), Is.False);

        /// <summary>Verifies that incomplete, malformed and overflowing version evidence cannot authorize setup.</summary>
        /// <param name="current">The untrusted version text.</param>
        [TestCase(null)][TestCase("")][TestCase("6000.6")][TestCase("6000.6.3")]
        [TestCase("6000.6.3f1junk")][TestCase("6000.6.3f1\n")][TestCase("6000.6.-3f1")]
        [TestCase("6000.6.3x1")][TestCase("999999999999.6.3f1")][TestCase("6000.6.3f999999999999")]
        public void UnknownVersionsFailClosed(string current) =>
            Assert.That(UnityVersion.IsAtLeast(current, UnityVersion.Minimum), Is.False);

        /// <summary>Verifies that persisted installation metadata cannot lower or erase the Forge floor.</summary>
        /// <param name="minimum">The invalid frozen minimum.</param>
        [TestCase("6000.6.2f1")][TestCase("not_a_version")]
        public void PersistedTargetsCannotLowerTheForgeMinimum(string minimum)
        {
            var target = Profile(); target.unity = minimum;
            Assert.Throws<InvalidOperationException>(() => target.Validate());
        }

        /// <summary>Verifies that serialization retains a stricter release minimum and its actionable readiness explanation.</summary>
        [Test] public void FrozenReleaseMinimumSurvivesSerializationAndBlocksAnOlderHost()
        {
            var target = Profile(); target.unity = "6000.6.5f1"; target.Validate();
            var frozen = target.Freeze();
            Assert.That(frozen.unity, Is.EqualTo("6000.6.5f1"));
            Assert.That(UnityVersion.IsAtLeast("6000.6.4f1", frozen.unity), Is.False);
            Assert.That(UnityVersion.IsAtLeast("6000.6.5f1", frozen.unity), Is.True);
            var readiness = new Readiness { SupportedHost = true, Unity = "6000.6.4f1", MinimumUnity = frozen.unity };
            Assert.That(readiness.GodBlockReason, Does.Contain("6000.6.5f1 or newer"));
        }

        /// <summary>Reads the maintained installer profile for Unity version assertions.</summary>
        /// <returns>The configured installation profile under test.</returns>
        private static InstallationTarget Profile() => JsonUtility.FromJson<InstallationTarget>(
            File.ReadAllText("Packages/com.geurts.gameforge.bigbang/Editor/GodInstallation.json"));
    }
}
