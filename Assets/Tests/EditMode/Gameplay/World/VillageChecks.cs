using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    internal static class VillageChecks
    {
        internal static readonly (int x, int y)[] Steps = { (1,0), (-1,0), (0,-1), (0,1) };

        internal static bool Dry(Zone z, int x, int y) => z.GetCell(x,y) is Cell c &&
            !c.BlocksMovement() && !c.HasObjectWithPart<LiquidPoolPart>();

        internal static HashSet<(int,int)> Walk(Zone z, (int,int) start, int radius=0)
        {
            bool Fits(int x,int y)
            {
                for (int i=x-radius;i<=x+radius;i++)
                for (int j=y-radius;j<=y+radius;j++)
                    if (!Dry(z,i,j)) return false;
                return true;
            }
            Assert.True(Fits(start.Item1,start.Item2));
            var reached = new HashSet<(int,int)> { start };
            var queue = new List<(int,int)> { start };
            for (int i=0;i<queue.Count;i++)
            {
                var (x,y) = queue[i];
                foreach (var (dx,dy) in Steps)
                    if (Fits(x+dx,y+dy) && reached.Add((x+dx,y+dy))) queue.Add((x+dx,y+dy));
            }
            return reached;
        }

        internal static OverworldZoneManager RoundTrip(OverworldZoneManager world, Entity player, EntityFactory factory)
        {
            var turns = new TurnManager();
            turns.AddEntity(player);
            var state = GameSessionState.Capture("village-test","Village",world,turns,player);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            return GameSessionState.Load(new SaveReader(stream,factory)).ZoneManager;
        }


        internal static void Silent(GroveVillage plan, Zone zone, Entity player)
        {
            Assert.AreSame(plan,GroveVillage.Current(zone));
            Assert.AreEqual(plan.Cast.Length,zone.GetAllEntities().Count(e=>GroveVillage.Home(e)==plan));
            foreach (var key in plan.Cast)
            {
                string id = plan.Resident(key);
                var person = zone.GetAllEntities().Single(e=>e.BlueprintName==id);
                var cell = zone.GetEntityCell(person);
                var (x,y) = (cell.X,cell.Y);
                Assert.AreEqual(key,plan.Mark(x,y));
                Assert.AreSame(plan,GroveVillage.Home(person));
                Assert.True(person.HasPart<Body>());
                Assert.AreEqual("Villagers",person.GetTag("Faction"));
                Assert.False(person.HasTag("AllowIdleBehavior"));
                Assert.AreEqual(id,person.GetPart<RenderPart>().VisualID);
                Assert.AreEqual(plan.Facing(key),person.GetPart<RenderPart>().VisualFacing);
                var brain = person.GetPart<BrainPart>();
                Assert.True(brain.Staying && brain.Passive && !brain.Wanders && !brain.WandersRandomly,id);
                Assert.AreEqual((x,y),(brain.StartingCellX,brain.StartingCellY));
                Assert.False(person.HasPart<ConversationPart>() || person.HasPart<TraderPart>() ||
                    person.HasPart<QuestBeaconPart>());
                var step = Steps.Select(d=>zone.GetCell(x+d.x,y+d.y,cell.Level))
                    .First(c=>c != null && (cell.Level==WalkLevel.Upper ? !c.BlocksMovement() : Dry(zone,c.X,c.Y)));
                if (step.Level == WalkLevel.Upper)
                {
                    Assert.True(zone.RemoveEntity(player));
                    Assert.True(zone.AddEntity(player,step.X,step.Y,WalkLevel.Upper));
                }
                else Assert.True(zone.MoveEntity(player,step.X,step.Y));
                Assert.AreSame(person,WorldInteractionSystem.ResolveTarget(cell,player));
                foreach (var command in WorldInteractionSystem.GatherActions(person,player))
                    StringAssert.DoesNotMatch("(?i)talk|convers|trad(e|ing)|quest|hire|recruit|rent|shop",
                        command.Command+" "+command.Display);
                Assert.IsEmpty(RegionalGuidance.Build(zone,person,player));
                if (step.Level == WalkLevel.Upper)
                {
                    Assert.True(zone.RemoveEntity(player));
                    Assert.True(zone.AddEntity(player,40,12));
                }
                else Assert.True(zone.MoveEntity(player,40,12));
            }
        }
    }
}
