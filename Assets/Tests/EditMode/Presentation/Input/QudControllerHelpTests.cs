using System.Collections.Generic;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    /// <summary>Player guidance must teach the paid-step boundary and reachable menus.</summary>
    public sealed class QudControllerHelpTests
    {
        [Test]
        public void ReaderSeparatesDirectionFromStepAndDropsObsoleteAbilityChords()
        {
            string text = ControlsReference.BuildReaderText();
            StringAssert.Contains("Left stick — Select a direction", text);
            StringAssert.Contains("LB — Attack the indicated adjacent enemy", text);
            StringAssert.Contains("Center the stick for the nearest enemy", text);
            StringAssert.Contains("LT + LB — Force attack", text);
            StringAssert.Contains("RT — Step", text);
            StringAssert.Contains("Neutral stick waits one turn", text);
            StringAssert.Contains("D-pad left/right — Select ability", text);
            StringAssert.DoesNotContain("D-pad/left stick move", text);
            StringAssert.DoesNotContain("activate slots 1/2/3", text);
        }

        [Test]
        public void ReaderDistinguishesRecoveryWaitingAndUnavailableSystems()
        {
            string text = ControlsReference.BuildReaderText();
            StringAssert.Contains("B — Recover at a nearby bed or campfire", text);
            StringAssert.Contains("LT + B — Wait 1, 10 or 100 turns", text);
            StringAssert.Contains("Waiting does not heal", text);
            StringAssert.Contains("One page of ten slots", text);
            StringAssert.Contains("Reserved controls", text);
            StringAssert.Contains("RB fire, right stick click reload", text);
            StringAssert.Contains("stick click replace cell are unavailable", text);
            StringAssert.DoesNotContain("RT wait/underfoot", text);
        }

        [Test]
        public void ReaderShowsSeparateCharacterPauseAndHelpPaths()
        {
            string text = ControlsReference.BuildReaderText();
            StringAssert.Contains("Menu — Character", text);
            StringAssert.Contains("View — Pause", text);
            StringAssert.Contains("LT + Menu — Controls", text);
            StringAssert.Contains("LT + RT — Item details", text);
            StringAssert.Contains("LT + X — Balance the offer with salt.", text);
            StringAssert.Contains("Press RS — Read trade receipts.", text);
            StringAssert.Contains("LT + X — Renounce lost work on Quests.", text);
            StringAssert.DoesNotContain("Menu pause; View help", text);
            foreach (var row in ControlsReference.Bindings)
            {
                StringAssert.Contains(row.Key, text);
                StringAssert.Contains(row.What, text);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BootGuidanceShowsControllerLayoutOnlyWhenConnected(bool connected)
        {
            var scope = new InputTestFixture();
            scope.Setup();
            try
            {
                if (connected) InputSystem.AddDevice<Gamepad>().MakeCurrent();
                InputSystem.Update();
                var lines = new List<string>();
                ControlsReference.PrintBootSummary(lines.Add);
                string text = string.Join("\n", lines);
                Assert.AreEqual(connected, text.Contains("Controller:"));
                StringAssert.Contains("F1", text);
                StringAssert.Contains("quest", text);
                if (connected)
                {
                    StringAssert.Contains("RT step/wait", text);
                    StringAssert.Contains("Menu character", text);
                    StringAssert.Contains("View pause", text);
                    StringAssert.DoesNotContain("D-pad/stick move", text);
                }
                else Assert.LessOrEqual(lines.Count, 4);
            }
            finally { scope.TearDown(); }
        }
    }
}
