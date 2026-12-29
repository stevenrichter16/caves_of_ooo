from pathlib import Path
import sys
ih,ic,cq=map(Path,sys.argv[1:])
def sub(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
s=ih.read_text()
sub('''            if (_controllerTravel != ControllerTravelMode.None &&
                (NativeGamepadInput.AnyPressed || UnityEngine.Input.anyKeyDown
                 || UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true
                 || !NativeGamepadInput.IsConnected))
                CancelControllerTravel("You stop.");''','''            if (_travelStopHeld)
            {
                if (TravelRepeatKeyHeld()) return;
                _travelStopHeld = false;
            }
            if (_controllerTravel != ControllerTravelMode.None &&
                (NativeGamepadInput.AnyPressed || UnityEngine.Input.anyKeyDown
                 || UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true
                 || !NativeGamepadInput.IsConnected))
            {
                // "Any input stops" consumes this press, including its held repeats.
                CancelControllerTravel("You stop.");
                NativeGamepadInput.QuarantineHeldControls();
                _travelStopHeld = TravelRepeatKeyHeld();
                return;
            }''')
sub('''        private bool GetMoveInput(out int dx, out int dy)
        {
            if (NativeGamepadInput.TryMoveDirection(out dx, out dy)) return true;
            dx = 0;''','''        private bool GetMoveInput(out int dx, out int dy)
            => NativeGamepadInput.TryMoveDirection(out dx, out dy) || GetKeyboardMoveInput(out dx, out dy);

        private static bool TravelRepeatKeyHeld()
            => InputHelper.GetKeyboardKey(KeyCode.Period) || InputHelper.GetKeyboardKey(KeyCode.Keypad5)
                || GetKeyboardMoveInput(out _, out _);

        private static bool GetKeyboardMoveInput(out int dx, out int dy)
        {
            dx = 0;''')
ih.write_text(s)
s=ic.read_text()
sub('''        private ControllerTravelMode _controllerTravel;''','''        private ControllerTravelMode _controllerTravel;
        private bool _travelStopHeld;''')
sub('''            NativeGamepadInput.QuarantineHeldControls();
            CancelControllerTravel(null);''','''            NativeGamepadInput.QuarantineHeldControls();
            _travelStopHeld = false;
            CancelControllerTravel(null);''')
sub('''? "enemy in sight" : "unsafe here";''','''? "Blocked - enemy in sight" : "Blocked - unsafe here";''')
ic.write_text(s)
s=cq.read_text()
anchor='        [Test] public void WaitMenuOpensWithoutSpendingTurn()'
sub(anchor,'''        [TestCase(Key.LeftShift)] [TestCase(Key.RightArrow)]
        public void ReleasingOnlyPartOfTheStopChordDoesNotWait(Key other)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(other, Key.Period));
            State(new GamepadState());
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Period));
            State(new GamepadState());
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
        }

        [Test] public void DisconnectDuringLongWaitStopsWithoutAnotherTurn()
        {
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            InputSystem.RemoveDevice(pad);
            InputSystem.Update();
            Invoke("Update");
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
        }

'''+anchor)
cq.write_text(s)
