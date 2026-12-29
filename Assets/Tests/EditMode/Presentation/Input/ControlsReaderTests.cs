using System.Linq;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    public class ControlsReaderTests : LookKeyFixture
    {
        [Test]
        public void QuestionMarkOnShiftSlashLayoutsUsesTheKeyboardGuide()
        {
            var input = Input();
            var reader = input.AnnouncementUI = Component<AnnouncementUI>();
            Keys(Key.LeftShift, Key.Slash);
            Tick(input);
            Assert.AreEqual("AnnouncementOpen", Mode(input));
            StringAssert.Contains("C then direction", string.Join(" ", reader.VisibleLines));
        }

        [TestCase(Key.F1, true)]
        [TestCase(Key.Slash, false)]
        [TestCase(Key.Slash, true)]
        [TestCase(Key.None, true)]
        public void OpeningCommandDeterminesFirstPageAndPagingNeverReordersIt(Key key, bool pad)
        {
            var input = Input();
            var reader = input.AnnouncementUI = Component<AnnouncementUI>();
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            var device = pad ? InputSystem.AddDevice<Gamepad>() : null;
            void Send(GamepadState state)
            {
                InputSystem.QueueStateEvent(device, state);
                InputSystem.Update();
                Tick(input);
            }

            Keys();
            Tick(input);
            bool controller = key == Key.None;
            if (controller) Send(new GamepadState { leftTrigger = 1 }.WithButton(GamepadButton.Start));
            else Press(key, () => Tick(input));
            Assert.AreEqual("AnnouncementOpen", Mode(input));
            string start = string.Join("\n", reader.VisibleLines);
            StringAssert.Contains(controller ? "Left stick" : "C then direction", start);
            StringAssert.Contains(controller ? "LT + Menu" : "Look can replace C", start);
            StringAssert.Contains(controller ? "[RB]" : "[Right]", reader.FooterText);
            if (controller) Send(default);
            if (pad) Send(new GamepadState().WithButton(GamepadButton.RightShoulder));
            else Press(Key.PageDown, () => Tick(input));
            Assert.AreEqual(1, reader.CurrentPage);
            Press(Key.LeftArrow, () => Tick(input));
            Assert.AreEqual(start, string.Join("\n", reader.VisibleLines));
            var pages = ControlsReference.Pages(controller).ToArray();
            Assert.AreEqual(pages.Length, reader.PageCount, "keep each task on one page");
            for (int i = 0; i < pages.Length; ++i)
            {
                Assert.True(reader.GoToPage(i));
                Assert.AreEqual(pages[i][0].What, reader.VisibleLines[0]);
                Assert.LessOrEqual(reader.VisibleLines.Max(s => s.Length), 52);
                Assert.LessOrEqual(reader.FooterText.Length, 52);
            }
            if (controller) Send(new GamepadState().WithButton(GamepadButton.East));
            else Press(Key.Escape, () => Tick(input));
            Assert.AreEqual("Normal", Mode(input));
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
        }
    }
}
