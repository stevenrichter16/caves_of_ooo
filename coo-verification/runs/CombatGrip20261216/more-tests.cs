        sealed class InterruptHaul : Part
        {
            public override string Name => "InterruptHaul";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "EntityEnteredCell")
                {
                    var entrant = e.GetParameter<Entity>("Actor");
                    MovementSystem.ForceMoveTo(entrant, ParentEntity.SpatialZone, 20, 12);
                }
                return true;
            }
        }

        [TestCase(true)] [TestCase(false)]
        public void AnInterruptedHaulCannotMoveTheOtherBody(bool holderFirst)
        {
            var monster = Beast("Riverwarden", 12, 10);
            var you = f.Target(13, 10);
            var hold = new GrappledEffect(monster, 0);
            Assert.True(you.ApplyEffect(hold, monster, f.Zone));
            var trap = Water(holderFirst ? 11 : 14, 10);
            trap.AddPart(new InterruptHaul());
            Assert.True(monster.GetPart<GrapplePart>().TryAct(you, f.Zone, new FixedRandom(), true));
            Assert.AreEqual(20, f.Zone.GetEntityCell(holderFirst ? monster : you).X);
            Assert.AreEqual(holderFirst ? 13 : 12, f.Zone.GetEntityCell(holderFirst ? you : monster).X);
            Assert.False(you.HasEffect<GrappledEffect>());
        }

        [Test]
        public void LethalSqueezeOnlyReportsRemainingHpAndNeverReportsFreedom()
        {
            var monster = Beast("CanopyStrangler", 12, 10);
            var you = f.Target(13, 10);
            you.GetStat("Hitpoints").BaseValue = 1;
            var hold = new GrappledEffect(monster, 4);
            Assert.True(you.ApplyEffect(hold, monster, f.Zone));
            MessageLog.Clear();
            hold.OnTurnStart(you);
            var log = MessageLog.GetMessages();
            Assert.AreEqual(1, log.Count(m => m.Contains("1 constriction damage")));
            Assert.False(log.Any(m => m.Contains("free of the grip")));
            Assert.True(CombatSystem.IsDeathHandled(you));
        }

