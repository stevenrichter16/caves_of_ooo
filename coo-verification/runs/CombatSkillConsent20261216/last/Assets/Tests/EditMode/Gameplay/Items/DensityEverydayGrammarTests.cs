using System;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DensityEverydayGrammarTests
    {
        Action<string> oldObserver;
        [SetUp]public void Setup(){oldObserver=MessageLog.OnMessage;MessageLog.OnMessage=null;MessageLog.Clear();}
        [TearDown]public void Cleanup(){MessageLog.OnMessage=oldObserver;MessageLog.Clear();}
        [TestCase("You needs an axe equipped to rend armor.", "You need an axe equipped to rend armor.")]
        [TestCase("you needs a cudgel-class weapon to slam.", "You need a cudgel-class weapon to slam.")]
        [TestCase("Sella needs an axe.", "Sella needs an axe.")]
        [TestCase("you is confused!","You are confused!")]
        [TestCase("You applies sumpsieve pad.","You apply sumpsieve pad.")]
        [TestCase("you has recovered.","You have recovered.")]
        [TestCase("you was stunned.","You were stunned.")]
        [TestCase("you does not resist.","You do not resist.")]
        [TestCase("you picks up tepuibone.","You pick up tepuibone.")]
        [TestCase("you heals 3 HP.","You heal 3 HP.")]
        [TestCase("You throws a dagger, but misses!","You throw a dagger, but misses!")]
        [TestCase("you's overload finds no conductors.","Your overload finds no conductors.")]
        [TestCase("you’s skin sears the marlback.","Your skin sears the marlback.")]
        [TestCase("you dies.","You die.")]
        [TestCase("you calms from the frenzy.","You calm from the frenzy.")]
        [TestCase("You kindles a gentle hearth aura.","You kindle a gentle hearth aura.")]
        public void PlayerLeadingClause_UsesSecondPerson(string before,string after)
        {string published=null;MessageLog.OnMessage=m=>published=m;MessageLog.Add(before);Assert.AreEqual(after,MessageLog.GetLast());Assert.AreEqual(after,published);}
        [TestCase("A marlback is confused!")][TestCase("You are already rested.")]
        [TestCase("Ressa applies sumpsieve pad.")]
        [TestCase("A marlback calms from the frenzy.")]
        [TestCase("Kesset kindles a gentle hearth aura.")]
        [TestCase("The keeper says, 'you is a stranger'.")][TestCase("\"you is unwelcome\"")]
        [TestCase("young moss is growing.")][TestCase("younger roots have spread.")]
        [TestCase("you is quoted lore.\nA second line.")][TestCase("Your sword falls to the ground.")]
        [TestCase("&Yyou is a colored quotation&y")]
        public void UnrelatedOrQuotedOrCorrectText_RemainsByteForByte(string text)
        {MessageLog.Add(text);Assert.AreSame(text,MessageLog.GetLast());}
        [Test]public void AnnouncementProse_RemainsRawInLogQueueAndCallback()
        {const string text="you is an intentionally recorded voice.";string published=null;MessageLog.OnMessage=m=>published=m;MessageLog.AddAnnouncement(text);Assert.AreSame(text,MessageLog.GetLast());Assert.AreSame(text,MessageLog.ConsumeAnnouncement());Assert.AreSame(text,published);}
        [TestCase(false, false)][TestCase(false, true)]
        [TestCase(true, false)][TestCase(true, true)]
        public void ActualBleedingAndSmolderingLifecycle_UsesItsDisplayedSubject(bool smoldering, bool playerSubject)
        {
            var target = new Entity();
            target.SetTag("Creature", "");
            MakeObservable(target, playerSubject);
            target.AddPart(new RenderPart { DisplayName = playerSubject ? "you" : "Sella" });
            var effects = new StatusEffectsPart(); target.AddPart(effects);
            Effect effect = smoldering ? (Effect)new SmolderingEffect() : new BleedingEffect();
            string published = null; MessageLog.OnMessage = message => published = message;
            Assert.True(target.ForceApplyEffect(effect));
            string subject = playerSubject ? "You" : "Sella";
            string applied = smoldering ? (playerSubject ? " smolder." : " smolders.")
                : (playerSubject ? " are bleeding!" : " is bleeding!");
            string applicationMessage = MessageLog.GetLast();
            Assert.True(effects.RemoveEffect(effect));
            Assert.AreEqual(0, effects.EffectCount, "Removal must actually occur.");
            string removed = subject + (playerSubject ? " stop " : " stops ")
                + (smoldering ? "smoldering." : "bleeding.");
            CollectionAssert.AreEqual(new[] { subject + applied, removed, removed },
                new[] { applicationMessage, MessageLog.GetLast(), published });
        }

        private static void MakeObservable(Entity actor, bool player)
        {
            if (player) { actor.SetTag("Player"); return; }
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 4, 5));
            zone.GetCell(4, 5).IsVisible = true;
        }

        [Test]public void RealParchedEffect_PlayerAndNpcAreDistinct()
        {
            var player=new Entity();player.AddPart(new RenderPart{DisplayName="you"});player.AddPart(new StatusEffectsPart());
            MakeObservable(player, true);
            player.ForceApplyEffect(new ParchedEffect());Assert.AreEqual("You are parched by the glare.",MessageLog.GetLast());
            var npc=new Entity();npc.AddPart(new RenderPart{DisplayName="Sella"});npc.AddPart(new StatusEffectsPart());
            MakeObservable(npc, false);
            npc.ForceApplyEffect(new ParchedEffect());Assert.AreEqual("Sella is parched by the glare.",MessageLog.GetLast());
        }
    }
}
