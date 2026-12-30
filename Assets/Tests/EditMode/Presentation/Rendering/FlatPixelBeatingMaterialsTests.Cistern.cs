using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void WaysideRainwaterRepaintsOnThreeCommittedDrawsAndClosesAtZero()
        {
            Add("Sand");
            var source=Add("Cistern");
            var supply=source.GetPart<WellPart>();
            var actor=Add("Player",X,Y+1);
            var state=zone.TileState.ToSaveString();
            using var paint=new Paint(world,zone);
            paint.Step();
            var receipts=new List<string>();
            ZoneRenderHooks.CellDirtyCallback+=(x,y,reason)=>{
                if(x==X && y==Y && reason=="Cistern.SourceChanged") receipts.Add(reason);
            };
            var full=paint.At(X,Y);
            const string drink="DrawWaterAtWell";
            var canceled=new InventoryTransaction();
            try
            {
                Assert.True(WellDrinkingService.TryDrink(actor,supply,zone,canceled,drink));
                Assert.AreEqual(2,supply.Stock);
                Assert.IsEmpty(receipts);
            }
            finally { canceled.Rollback(); }
            Assert.AreEqual(3,supply.Stock);
            paint.Step();
            Assert.AreSame(full,paint.At(X,Y));
            var states=new HashSet<Tile>{full};
            for(int i=2;i>=0;i--)
            {
                Assert.True(InventorySystem.PerformAction(actor,source,drink,zone));
                Assert.AreEqual(i,supply.Stock);
                Assert.AreEqual(3-i,receipts.Count);
                paint.Step(); // Leave invalidation to the actual source.
                var image=paint.At(X,Y);
                Assert.True(states.Add(image));
                Assert.AreEqual(full.sprite.texture,image.sprite.texture);
                Assert.AreEqual(FilterMode.Point,image.sprite.texture.filterMode);
                Assert.AreEqual(new Vector2(16,24),image.sprite.rect.size);
                paint.Renderer.MarkDirty("All at current state");paint.Step();
                Assert.AreSame(image,paint.At(X,Y));
            }
            Assert.False(InventorySystem.PerformAction(actor,source,drink,zone));
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            Assert.AreEqual(3,receipts.Count);
            var dry=paint.At(X,Y);
            var cell=zone.GetCell(X,Y);
            cell.IsVisible=false;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(dry,paint.At(X,Y));
            cell.IsVisible=true;paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(dry,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(source));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(dry,paint.At(X,Y));
        }

        [TestCase("Waterskin","FillWater")]
        [TestCase("LiquidFlask","FillWellFlask")]
        public void WaysideRainwaterSpendsOnlyTheReserveOnARealFill(string vessel,string action)
        {
            Add("Sand");
            var source=Add("Cistern");
            var actor=Add("Player",X,Y+1);
            var item=content.Factory.CreateEntity(vessel);
            Assert.True(actor.GetPart<InventoryPart>().AddObject(item));
            using var paint=new Paint(world,zone);
            paint.Step();
            var full=paint.At(X,Y);
            string command=InventorySystem.GetActions(actor,item).Single(a=>a.Name==action).Command;
            Assert.True(InventorySystem.PerformAction(actor,item,command,zone));
            Assert.Zero(source.GetPart<WellPart>().Stock);
            Assert.AreEqual(3,item.GetPart<WaterskinPart>()?.Charges??item.GetPart<LiquidVesselPart>().Volume);
            paint.Step();
            Assert.AreNotSame(full,paint.At(X,Y));
            Assert.IsFalse(zone.TileState.Get(X,Y) is { IsEmpty:false });
        }

        [TestCase("Cistern")]
        [TestCase("Signpost")]
        public void WaysideRainwaterAndSignsRespectCustomArtAndVisibility(string kind)
        {
            Add("Sand");
            var owner=Add(kind);
            using var paint=new Paint(world,zone);
            paint.Step();
            var t=paint.At(X,Y);
            Assert.NotNull(t);
            Assert.AreEqual("The Beating",t.sprite.texture.name);
            var r=owner.GetPart<RenderPart>();
            r.VisualID="custom";paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(t,paint.At(X,Y));
            r.VisualID=null;r.Visible=false;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(t,paint.At(X,Y));
            r.Visible=true;paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(t,paint.At(X,Y));
            if(kind=="Signpost")return;
            var supply=owner.GetPart<WellPart>();
            supply.MeteredHydration=true;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(t,paint.At(X,Y));
            supply.MeteredHydration=false;supply.Stock=-1;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(t,paint.At(X,Y));
        }
    }
}
