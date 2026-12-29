        [TestCase(GamepadButton.East)] [TestCase(GamepadButton.Start)]
        [TestCase(GamepadButton.South)] [TestCase(GamepadButton.LeftShoulder)]
        public void StoppingDoesNotDispatchTheInterruptingButton(GamepadButton button)
        {
            SelectWait(2);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            var press = new GamepadState().WithButton(button);
            State(press); State(press);
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            State(new GamepadState());
            State(new GamepadState().WithButton(GamepadButton.East));
            Assert.AreEqual("You are already fully healed.", MessageLog.GetLast());
        }

        [Test] public void AStopWithTheMovementTriggerNeedsASecondPressToMove()
        {
            SelectWait(2);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            var held = new GamepadState {leftStick = Vector2.right, rightTrigger = 1};
            State(held); State(held);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
            Assert.AreEqual(tick, turns.TickCount);
            State(new GamepadState()); State(held);
            Assert.AreEqual((11,10), zone.GetEntityPosition(player));
            Assert.Greater(turns.TickCount, tick);
        }

        [TestCase(Key.Period)] [TestCase(Key.Numpad5)] [TestCase(Key.D)] [TestCase(Key.RightArrow)]
        public void KeyboardStopMustBeReleasedBeforeItCanRepeat(Key key)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            void Send(KeyboardState keys)
            {
                InputSystem.QueueStateEvent(keyboard, keys);
                State(new GamepadState());
            }
            var held = new KeyboardState(key);
            Send(held); Send(held);
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
            Send(new KeyboardState()); Send(held);
            Assert.Greater(turns.TickCount, tick);
        }

