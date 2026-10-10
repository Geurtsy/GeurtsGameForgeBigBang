// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using NUnit.Framework;
using Geurts.GameForge.BigBang.Editor;
namespace Geurts.GameForge.BigBang.Tests
{
    /// <summary>Exercises Foundation Bridge behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class FoundationBridgeTests
    {
        /// <summary>Asserts unverified God Blocks Foundation And Dispose Clears Readiness using isolated fixture state.</summary>
        [Test] public void UnverifiedGodBlocksFoundationAndDisposeClearsReadiness()
        {
            using (var bridge = new FoundationBridge(null))
            {
                bridge.Connect(false); Assert.That(bridge.Available, Is.False); Assert.That(bridge.Ready, Is.False);
                Assert.That(bridge.Reason, Does.Contain("Verify"));
                Assert.Throws<InvalidOperationException>(() => bridge.Update());
                bridge.Connect(true); bridge.Inspect(); bridge.Dispose();
                Assert.That(bridge.Available, Is.False); Assert.That(bridge.Ready, Is.False); Assert.That(bridge.Version, Is.Null);
            }
        }
        /// <summary>Asserts missing Or Older Api Explains Explicit Upgrade Without Acquisition using isolated fixture state.</summary>
        [Test] public void MissingOrOlderApiExplainsExplicitUpgradeWithoutAcquisition()
        {
            using (var bridge = new FoundationBridge(null))
            {
                bridge.Connect(true);
                if (!bridge.Available)
                {
                    Assert.That(bridge.Reason, Does.Contain("Update God"));
                    Assert.Throws<InvalidOperationException>(() => bridge.Open());
                    Assert.Throws<InvalidOperationException>(() => bridge.Update());
                }
                else { bridge.Inspect(); Assert.That(bridge.Reason, Is.Not.Null.And.Not.Empty); }
            }
        }
    }
}
