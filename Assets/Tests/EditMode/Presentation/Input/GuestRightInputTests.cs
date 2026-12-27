using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    public sealed class GuestRightInputTests : LookKeyFixture
    {
        InputHandler input;
        Entity other;
        TerritorySelfDefenseInputTests.TerritoryStrikeProbe swings;
        NarrativeStatePart oldNarrative;
        Dictionary<string, int> oldRep;

        [SetUp]
        public void Prepare()
        {
            oldNarrative = NarrativeStatePart.Current;
            NarrativeStatePart.Current = new NarrativeStatePart();
            oldRep = new Dictionary<string, int>(PlayerReputation.GetAll());
            PlayerReputation.Set(TentRightOath.Faction, 20);
            input = Input();
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            swings = new TerritorySelfDefenseInputTests.TerritoryStrikeProbe();
            Player.AddPart(swings); // veto actual damage, the swing alone still forfeits hospitality
        }

        [TearDown]
        public void Restore()
        {
            NarrativeStatePart.Current = oldNarrative;
            PlayerReputation.Restore(oldRep);
        }

        void Arrive(string blueprint = "DirtGnome")
        {
            var host = Item("TentRightHost");
            Assert.True(Player.ApplyEffect(new UnderTheClothEffect(host), host, null));
            other = Item(blueprint);
            Assert.True(Zone.AddEntity(other, 11, 10));
            if (blueprint == "BrittleHound") other.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            Assert.True(FactionManager.IsHostile(Player, other));
        }
        void Tap(Key key) => Press(key, () => Tick(input));
        void NoStrike()
        {
            Assert.Zero(swings.Strikes);
            Assert.Zero(swings.Ends);
            Assert.False(TentRightOath.IsOathbreaker());
            Assert.AreEqual(20, PlayerReputation.Get(TentRightOath.Faction));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
        }

        [Test]
        public void MovingIntoAPersonPausesAndMoreMovementNeverConsents()
        {
            Arrive();
            var tick = input.TurnManager.TickCount;
            Tap(Key.D);
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            var question = (string)Call(input, "AttackQuestion", other);
            Assert.That(question.ToLowerInvariant(), Does.Contain("guest-right").And.Contain("dirt gnome").And.Contain("-100"));
            AssertHeld(Key.D); Tick(input);
            Tap(Key.D); Tap(Key.Y); // Y is also northwest
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            Tap(Key.Escape);
            Assert.AreEqual("Normal", Mode(input));
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.True(Player.HasEffect<UnderTheClothEffect>());
            NoStrike();
        }

        [TestCase(Key.Enter)]
        [TestCase(Key.NumpadEnter)]
        public void IntentionalStrikeBreaksTheClothExactlyOnceEvenOnAMiss(Key key)
        {
            Arrive(); Tap(Key.D);
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            NoStrike();
            Tap(key);
            Assert.AreEqual(1, swings.Strikes);
            Assert.AreEqual(1, swings.Ends);
            Assert.AreSame(other, swings.Defender);
            Assert.True(TentRightOath.IsOathbreaker());
            Assert.False(Player.HasEffect<UnderTheClothEffect>());
            Assert.AreEqual(20 + UnderTheClothEffect.OathbreakRepLoss, PlayerReputation.Get(TentRightOath.Faction));
            Assert.False(other.GetPart<BrainPart>().IsPersonallyHostileTo(Player));
        }

        [TestCase("target")]
        [TestCase("player")]
        [TestCase("hidden")]
        [TestCase("oath")]
        public void PermissionCannotMoveOrOutliveTheOath(string changed)
        {
            Arrive(); Tap(Key.D);
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            if (changed == "target") Assert.True(Zone.MoveEntity(other, 11, 11));
            if (changed == "player") Assert.True(Zone.MoveEntity(Player, 10, 9));
            if (changed == "hidden") other.GetPart<RenderPart>().Visible = false;
            if (changed == "oath") Player.GetPart<StatusEffectsPart>().RemoveEffect<UnderTheClothEffect>();
            Tap(Key.Enter);
            Assert.Zero(swings.Strikes); Assert.Zero(swings.Ends);
            Assert.False(TentRightOath.IsOathbreaker());
        }

        [Test]
        public void OrdinaryBeastFightDoesNotAskOrCostReputation()
        {
            Arrive("BrittleHound"); Tap(Key.D);
            Assert.AreEqual(1, swings.Strikes); Assert.AreEqual(1, swings.Ends);
            Assert.True(Player.HasEffect<UnderTheClothEffect>());
            Assert.AreEqual(20, PlayerReputation.Get(TentRightOath.Faction));
        }

        [Test]
        public void ConcealedContactNeverNamesOrStrikesAPerson()
        {
            Arrive();
            Zone.GetCell(11, 10).IsVisible = false;
            Tap(Key.D);
            Assert.AreEqual("Normal", Mode(input));
            NoStrike();
        }

        [Test]
        public void AHostCanDeclineToStrikeTheirOwnGuest()
        {
            other = Item("DirtGnome");
            Assert.True(Zone.AddEntity(other, 11, 10));
            Assert.True(other.ApplyEffect(new UnderTheClothEffect(Player, sworn: true), Player, Zone));
            Call(input, "ControllerForceAttack", 1, 0);
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            Tap(Key.Escape);
            Assert.True(other.HasEffect<UnderTheClothEffect>());
            NoStrike();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AControllerAttackNeedsANewDecision(bool consent)
        {
            Arrive();
            var pad = InputSystem.AddDevice<Gamepad>();
            void Frame(GamepadState state)
            { InputSystem.QueueStateEvent(pad, state); InputSystem.Update(); Tick(input); }
            Frame(default);
            var point = new GamepadState { leftStick = UnityEngine.Vector2.right };
            Frame(point); Frame(point.WithButton(GamepadButton.LeftShoulder));
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            Frame(point.WithButton(GamepadButton.LeftShoulder)); Frame(default);
            NoStrike();
            Frame(new GamepadState().WithButton(consent ? GamepadButton.South : GamepadButton.East));
            Assert.AreEqual(consent ? 1 : 0, swings.Strikes);
            Assert.AreEqual(consent, TentRightOath.IsOathbreaker());
        }
    }
}
