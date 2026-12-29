        private sealed class RefusalProbe : Part
        {
            public string Reason;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "CommandUnready" && Reason != null)
                    MessageLog.Add(Reason);
                return true;
            }
        }

        [TestCase("No creature on that square.", false)]
        [TestCase("You need more ink.", true)]
        [TestCase(null, false)]
        public void RefusalKeepsOneReasonAndNoCooldownAcrossRepeatedAttempts(string reason, bool fromMouse)
        {
            using (var r = new Rig())
            {
                r.Player.AddPart(new RefusalProbe { Reason = reason });
                var action = r.Ability(1);
                action.Command = "CommandUnready";
                action.DisplayName = "Night Call";
                action.SourcePowerClass = "";
                Vector2 point = r.CardPoint(1);
                for (int repeat = 0; repeat < 2; repeat++)
                {
                    r.Frame(point);
                    if (fromMouse) r.Frame(point, left: true);
                    else r.Frame(point, key: Key.Digit2);
                    r.AssertTargeting(1);
                    r.Frame(point);
                    string expected = reason ?? "Night Call didn't activate. No turn spent.";
                    MessageLog.Add(expected); // The same text can legitimately occur again.
                    long before = MessageLog.Revision;
                    r.Frame(point, key: Key.UpArrow);
                    r.AssertNormal(1);
                    r.AssertUnspent();
                    Assert.AreEqual(expected, MessageLog.GetLast());
                    Assert.AreEqual(before + 1, MessageLog.Revision);
                }
            }
        }

        [Test]
        public void EveryEmptySlotNamesTheCorrectHotkeyAndHowToAssignIt()
        {
            using (var r = new Rig())
            {
                var abilities = r.Player.GetPart<ActivatedAbilitiesPart>();
                var first = r.Ability(1);
                for (int i = 0; i < 10; i++) abilities.AssignAbilityToSlot(Guid.Empty, i);
                var point = new Vector2(-100, -100);
                for (int i = 0; i < 10; i++)
                {
                    r.Frame(point);
                    char key = (char)('0' + (i + 1) % 10);
                    r.Frame(point, key: (Key)Enum.Parse(typeof(Key), "Digit" + key));
                    Assert.That(MessageLog.GetLast(), Does.Contain("Slot [" + key + "] is empty")
                        .And.Contain("Abilities").And.Contain("press " + key));
                    Assert.IsNull(r.Ability(i));
                }
                Assert.Zero(first.CooldownRemaining);
                Assert.AreEqual(17, r.Input.TurnManager.TickCount);
                Assert.AreEqual(1000, r.Input.TurnManager.GetEnergy(r.Player));
            }
        }

