using System.Collections;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test]
        public void OilPressOpensTheProvisionersTradeScreenFromAnOccupiedTile()
        {
            Open(64, true, 50, true, renewable: true);
            var shop = service.Home;
            var press = shop.GetPart<LocalSupplyPart>().Station;
            var cell = Meet(press);
            var zone = shop.SpatialZone;
            var here = zone.GetEntityCell(player);
            FieldOfView.Compute(zone, here.X, here.Y, 6);
            var oil = scope.Factory.CreateEntity("FrogOil");
            Assert.True(player.GetPart<InventoryPart>().AddObject(oil));
            var host = new GameObject("Oil press trade test");
            var trade = host.AddComponent<TradeUI>();
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var input = host.AddComponent<InputHandler>();
                input.CurrentZone = zone;
                input.PlayerEntity = player;
                input.TurnManager = clock;
                input.ZoneManager = map;
                input.TradeUI = trade;
                var row = WorldMenuLayout.Pile(cell, player).Single(a => a.Command == ProductionBenchPart.TradeCommand);
                void Select() => typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", flags).Invoke(input,
                    new object[] { row, WorldInteractionSystem.ResolveTarget(cell, player), cell, true });
                var counter = zone.GetEntityCell(shop);
                Assert.True(counter.IsVisible);
                counter.IsVisible = false;
                Select();
                Assert.False(trade.IsOpen);
                counter.IsVisible = true;
                Select();
                Assert.True(trade.IsOpen);
                Assert.AreSame(shop, typeof(TradeUI).GetField("_trader", flags).GetValue(trade));
                var rows = (IList)typeof(TradeUI).GetField("_rightRows", flags).GetValue(trade);
                int index = Enumerable.Range(0, rows.Count).Single(i =>
                    rows[i].GetType().GetField("Item").GetValue(rows[i]) == oil);
                typeof(TradeUI).GetField("_panel", flags).SetValue(trade, 1);
                typeof(TradeUI).GetField("_rightCursor", flags).SetValue(trade, index);
                typeof(TradeUI).GetMethod("ShowConfirmation", flags).Invoke(trade, null);
                typeof(TradeUI).GetMethod("ConfirmTrade", flags).Invoke(trade, null);
                Assert.AreSame(shop, oil.GetPart<PhysicsPart>().InInventory);
            }
            finally
            {
                trade.Close();
                Object.DestroyImmediate(host);
            }
        }
    }
}
