from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/Concerns/W3ContentTests.cs')
s=p.read_text()
key='        [Test] public void ASwornHostTakesTheCarrierUnderTheirOwnCloth()'
assert key in s
s=s.replace(key,'''        sealed class DeclineCloth : Part
        {
            public override string Name => "DeclineCloth";
            public override bool HandleEvent(GameEvent e) =>
                e.ID != "BeforeApplyEffect" || !(e.GetParameter<Effect>("Effect") is UnderTheClothEffect);
        }

        [Test] public void TheCarrierIsPresentWhenTheTravelerAgreesAndHasNoPreviousClock()
        {
            var tent = Place(FirstTentZone, "TentRightHost");
            var host = Who(tent, "TentRightHost");
            Assert.IsNull(Guest(tent));
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            var carrier = Guest(tent);
            Assert.NotNull(carrier, "No trip out of town should be required");
            Assert.IsNull(carrier.GetEffect<UnderTheClothEffect>());
            Assert.AreSame(tent, carrier.GetPart<BrainPart>().CurrentZone);
            var at = tent.GetEntityCell(carrier);
            Assert.LessOrEqual(Math.Max(Math.Abs(at.X - 12), Math.Abs(at.Y - 10)), 1);
            var work = ConcernRegistry.Get("firsttent.clan");
            var approach = work.Approaches.Single(a => a.HasHost);
            StringAssert.Contains("Extend the Cloth", approach.Label);
            StringAssert.Contains("Extend the Cloth", approach.Objective);
            StringAssert.DoesNotContain("when mine ends", approach.Label);
            StringAssert.DoesNotContain("four days ago", work.Pitch);
            StringAssert.DoesNotContain("third day ends", approach.Objective);
            ConcernWorld.OnZoneEntered(player, tent);
            Assert.AreSame(carrier, tent.GetAllEntities().Single(e => e.GetProperty(ConcernWorld.GuestProperty) != null));
        }

        [Test] public void ARefusedOathCannotSettleTheJobOrPromiseProtection()
        {
            var tent = Place(FirstTentZone, "TentRightHost");
            var host = Who(tent, "TentRightHost");
            Swear(host);
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            ConcernWorld.OnZoneEntered(player, tent);
            var guest = Guest(tent);
            var veto = new DeclineCloth();
            guest.AddPart(veto);
            int before = PlayerReputation.Get("TentRight");
            MessageLog.Clear();
            Assert.False(Extend(tent, guest));
            Assert.IsNull(guest.GetEffect<UnderTheClothEffect>());
            Assert.False(MessageLog.GetRecent(5).Any(m => m.Contains("takes the hem")));
            Assert.AreEqual(0, NarrativeStatePart.Current.GetFact(ConcernRegistry.HostedFact("firsttent.clan", "host")));
            Tick();
            Assert.AreEqual(0, Approach("firsttent.clan"));
            Assert.AreEqual(before, PlayerReputation.Get("TentRight"));
            guest.RemovePart(veto);
            Assert.True(Extend(tent, guest));
            Tick();
            Assert.AreEqual(1, Approach("firsttent.clan"));
            Assert.AreEqual(before + 10, PlayerReputation.Get("TentRight"));
        }

'''+key)
p.write_text(s)
