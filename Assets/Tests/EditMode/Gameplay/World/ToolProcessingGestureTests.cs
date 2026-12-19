using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ToolProcessingGestureTests : FiftyWorldFixture
    {
        [TestCase(ToolGesture.BrewWardOil)]
        [TestCase(ToolGesture.PatchRig)]
        [TestCase(ToolGesture.SettleMire)]
        public void PaidWorkReportsOneStationEvenForSeveralFlasks(ToolGesture use)
        {
            var old = ForgePart.Factory;
            var calls = new List<(Cell,ToolGesture,string)>();
            void Observe(Entity actor,Zone zone,Cell site,ToolGesture action,string stock) => calls.Add((site,action,stock));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                ForgePart.Factory = Factory;
                MaterialProcessRegistry.ResetForTests();
                foreach (var c in Zone.Cells) c.IsVisible=c.Explored=true;
                var station=Place(use == ToolGesture.PatchRig ? "AbandonedFieldWorkRig" : "AlchemyStill");
                var source=station;
                string command, material;
                if (use == ToolGesture.BrewWardOil)
                {
                    source=Carry("LampOil"); Carry("PaleSalt"); Carry("FireMoss");
                    command=Choice(source,"MaterialProcess|make_ward_oil|");
                    material="LampOil";
                }
                else if (use == ToolGesture.PatchRig)
                {
                    Carry("FireClay"); Carry("FireClay");
                    command=RepairablePart.RepairCommand;
                    material="FireClay";
                }
                else
                {
                    var fire=Place("SpreadCookingCoals",9,10);
                    fire.GetPart<FuelPart>().FuelMass=25; fire.GetPart<ThermalPart>().Temperature=500;
                    Flask(8,"bog-mire"); Flask(4,"bog-mire");
                    command="SettleAll|oil"; material="oil";
                }
                Assert.IsEmpty(calls);
                Assert.True(Act(source,command),string.Join(" / ",MessageLog.GetRecent(3)));
                Assert.False(Act(source,command));
                CollectionAssert.AreEqual(new[] { (Zone.GetEntityCell(station),use,material) },calls);
                if (use == ToolGesture.BrewWardOil)
                {
                    Assert.AreEqual(1,Count("WardOil"));
                    Assert.Zero(Count("FireMoss")+Count("LampOil")+Count("PaleSalt"));
                }
                else if (use == ToolGesture.PatchRig)
                {
                    Assert.True(station.GetPart<RepairablePart>().Repaired);
                    Assert.Zero(Count("FireClay"));
                }
                else Assert.AreEqual(3,Pack.Objects.Where(o=>o.GetPart<LiquidVesselPart>()?.LiquidId=="oil")
                    .Sum(o=>o.GetPart<LiquidVesselPart>().Volume));
            }
            finally
            {
                EntityVisualHooks.ToolCallback -= Observe;
                ForgePart.Factory = old;
                MaterialProcessRegistry.ResetForTests();
            }
        }

        [TestCase(ToolGesture.DressWithHammer)]
        [TestCase(ToolGesture.DressWithMallet)]
        [TestCase(ToolGesture.ShapeNozzle)]
        public void WorkshopUsesThePaidStationAndTheResolvedHammer(ToolGesture expected)
        {
            var old = ForgePart.Factory;
            var calls = new List<(Cell,ToolGesture,string)>();
            void Observe(Entity actor,Zone zone,Cell site,ToolGesture action,string stock) => calls.Add((site,action,stock));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                ForgePart.Factory = Factory;
                MaterialProcessRegistry.ResetForTests();
                foreach (var c in Zone.Cells) c.IsVisible=c.Explored=true;
                bool nozzle = expected == ToolGesture.ShapeNozzle;
                var station = Place(nozzle ? "TinkersForge" : "SmithAnvil");
                var input = Carry(nozzle ? "IronSpikeComponent" : "RecoveredIronBlank");
                Entity hammer = null;
                if (nozzle) Carry("FireClay").GetPart<StackerPart>().StackCount=2;
                else if (expected == ToolGesture.DressWithHammer) hammer = Carry("Warhammer");
                else Assert.True(WeaponForgingService.TryForge(Actor,Factory,Carry("PeatMalletHeadComponent"),
                    Carry("FieldHaftComponent"),Carry("LeatherBindingComponent"),out hammer,out var reason),reason);
                string command = Choice(input,nozzle ? "MaterialProcess|make_hearth_nozzle|" : "MaterialProcess|point|");
                Assert.IsEmpty(calls);
                Assert.True(Act(input,command));
                Assert.False(Act(input,command));
                Assert.AreEqual(1,Count(nozzle ? "HearthNozzle" : "IronSpikeComponent"));
                if (nozzle) Assert.Zero(Count("FireClay"));
                else Assert.Contains(hammer,Pack.Objects.ToList());
                CollectionAssert.AreEqual(new[] { (Zone.GetEntityCell(station),expected,input.BlueprintName) },calls);
            }
            finally
            {
                EntityVisualHooks.ToolCallback -= Observe;
                ForgePart.Factory = old;
                MaterialProcessRegistry.ResetForTests();
            }
        }

        [TestCase("Dagger","cut_binding","CuredLeatherOffcut","LeatherBindingComponent",ToolGesture.CutWithDagger)]
        [TestCase("ShortSword","cut_binding","CuredLeatherOffcut","LeatherBindingComponent",ToolGesture.CutWithSword)]
        [TestCase("Dagger","reclaim_leather_armor","LeatherArmor","CuredLeatherOffcut",ToolGesture.CutWithDagger)]
        [TestCase("ShortSword","reclaim_leather_armor","LeatherArmor","CuredLeatherOffcut",ToolGesture.CutWithSword)]
        [TestCase("HandSieve","screen_quarry_sweepings","QuarrySweepings","PaleSalt",ToolGesture.Screen)]
        [TestCase("HandSieve","winnow_knotflax_seed","KnotflaxSeedHeads","KnotflaxSeed",ToolGesture.Screen)]
        public void OnlyCommitReportsTheActualImplementAndMaterial(string blueprint,string recipe,
            string material,string output,ToolGesture expected)
        {
            var old=ForgePart.Factory;
            var calls=new List<(Entity,Zone,Cell,ToolGesture,string,bool)>();
            void OnTool(Entity actor, Zone zone, Cell cell, ToolGesture action, string item)
                => calls.Add((actor,zone,cell,action,item,Pack.Objects.Any(o=>o.BlueprintName==output)));
            EntityVisualHooks.ToolCallback+=OnTool;
            try
            {
                ForgePart.Factory=Factory;
                MaterialProcessRegistry.ResetForTests();
                var tool=Carry(blueprint);
                var input=Carry(material);
                string command=Choice(input,"MaterialProcess|"+recipe+"|");
                Assert.IsEmpty(calls);
                Assert.True(Act(input,command));
                Assert.False(Act(input,command));
                Assert.True(Pack.Objects.Contains(tool));
                CollectionAssert.AreEqual(new[]{(Actor,Zone,Zone.GetEntityCell(Actor),expected,material,true)},calls);
            }
            finally
            {
                EntityVisualHooks.ToolCallback-=OnTool;
                ForgePart.Factory=old;
                MaterialProcessRegistry.ResetForTests();
            }
        }
    }
}
