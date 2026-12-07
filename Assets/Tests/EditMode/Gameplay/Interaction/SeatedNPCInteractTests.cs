using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SeatedNPCInteractTests : FiftyWorldFixture
    {
        [Test] public void AChairAndASeatedNPCIsNotAPileWhenInteractingFromAside()
        {
            var chair = Factory.CreateEntity("Chair");
            chair.GetPart<PhysicsPart>().Solid = false;
            var npc = Factory.CreateEntity("Innkeeper");
            Assert.That(Zone.AddEntity(chair, 4, 4), Is.True);
            Assert.That(Zone.AddEntity(npc, 4, 4), Is.True, "Chairs are not solid; a seated NPC shares the cell.");
            var cell = Zone.GetCell(4, 4);
            Assert.That(WorldInteractionSystem.IsPileCell(cell, Actor), Is.False,
                "A seated NPC must not be hidden behind a 'pile of items' summary.");
            Assert.That(WorldInteractionSystem.ResolveTarget(cell, Actor), Is.SameAs(npc),
                "Interact resolves to the NPC, so chat is one keystroke away.");
        }

        [Test] public void TwoLooseObjectsAreStillAPile()
        {
            var one = Factory.CreateEntity("Dagger");
            var two = Factory.CreateEntity("Buckler");
            Assert.That(Zone.AddEntity(one, 5, 5), Is.True);
            Assert.That(Zone.AddEntity(two, 5, 5), Is.True);
            Assert.That(WorldInteractionSystem.IsPileCell(Zone.GetCell(5, 5), Actor), Is.True);
        }
    }
}
