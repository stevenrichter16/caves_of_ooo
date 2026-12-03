using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        IEnumerator WestBridgeMarkTradeRow(Entity item, bool buying, int quantity)
        {
            var ui = _input.TradeUI;
            int panel = buying ? 0 : 1;
            if ((int)Field(ui, "_panel") != panel) yield return Tap(Key.Tab);
            string side = buying ? "_left" : "_right";
            var rows = ((IList)Field(ui, side + "Rows")).Cast<object>().ToArray();
            int index = Array.FindIndex(rows, row => ReferenceEquals(Field(row, "Item"), item));
            if (index < 0)
            {
                _westBridgeStop = "Orrit's live trade screen did not offer " + item.BlueprintName + "#" + item.ID;
                yield break;
            }
            for (int i = 0; i < rows.Length; i++)
            {
                int cursor = (int)Field(ui, side + "Cursor");
                if (cursor == index) break;
                yield return Tap(cursor < index ? Key.DownArrow : Key.UpArrow);
            }
            Require((int)Field(ui, side + "Cursor") == index, "native selection reached the original merchandise");
            for (int i = 0; i < quantity; i++) yield return Tap(Key.RightArrow);
            if ((buying ? ui.Deal.Taking(item) : ui.Deal.Giving(item)) != quantity)
                _westBridgeStop = "The pending deal did not accept " + quantity + " units of " + item.BlueprintName;
        }

        IEnumerator WestBridgeShopArm()
        {
            const string wood = "SalvagedTimber", iron = "ChoirIron", seed = "EmberwheatSeed";
            const string merchantId = "morrowfast-owner:southwest-craftsperson";
            var seller = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == merchantId && e.BlueprintName == "MorrowfastOrrit");
            var pack = Player.GetPart<InventoryPart>();
            Entity Carried(string blueprint) => pack.Objects.FirstOrDefault(e => e.BlueprintName == blueprint && Owns(Player, e));
            int OnShelf(string blueprint) => seller.GetPart<InventoryPart>().Objects
                .Where(e => e.BlueprintName == blueprint && Owns(seller, e)).Sum(Units);
            var hatchet = Carried("Hatchet");
            if (seller == null || seller.GetStatValue("Hitpoints") <= 0 || hatchet == null || Packed(wood) != 1)
            {
                _westBridgeStop = "The expected live mender, the earned hatchet or the single starting board was unavailable.";
                yield break;
            }

            int start = Tick, inputStart = _localInputs;
            yield return WestBridgeApproach(seller, "shop-orrit");
            if (_westBridgeStop != null) yield break;
            yield return Chat(seller);
            yield return Choice(c => c.Actions?.Any(a => a.Key == "StartTrade") == true);
            var ui = _input.TradeUI;
            Require(State == "TradeOpen" && ReferenceEquals(Field(ui, "_trader"), seller), "Orrit's actual trade screen");
            if (!ui.IsDealMode) yield return Tap(Key.D);
            Require(ui.IsDealMode, "ordinary deal mode is open");
            var boards = TradeSystem.GetTraderStock(seller).FirstOrDefault(e => e.BlueprintName == wood && Units(e) >= 3);
            var choir = Carried(iron);
            var seeds = Carried(seed);
            int shelfWood = OnShelf(wood), shelfIron = OnShelf(iron), shelfSeed = OnShelf(seed);
            int oldIron = Packed(iron), oldSeed = Packed(seed), cash = TradeSystem.GetDrams(Player), till = TradeSystem.GetDrams(seller);
            if (boards == null || choir == null || seeds == null || Units(choir) < 2 || Units(seeds) < 2)
            {
                _westBridgeStop = $"Actual stock at Orrit's counter was {shelfWood} timber, with {oldIron} carried choir iron and {oldSeed} emberwheat seeds.";
                yield return CloseNormal();
                yield break;
            }

            yield return WestBridgeMarkTradeRow(boards, true, 3);
            if (_westBridgeStop == null) yield return WestBridgeMarkTradeRow(choir, false, 2);
            if (_westBridgeStop == null) yield return WestBridgeMarkTradeRow(seeds, false, 2);
            if (_westBridgeStop != null) { yield return CloseNormal(); yield break; }
            var deal = ui.Deal;
            int price = deal.TakeValue, credit = deal.GiveValue, difference = price - credit;
            string refusal = deal.Refusal();
            _observations.Add(new { phase = "west-bridge-shop-quote", start, tick = Tick, seller = seller.ID,
                boards = boards.ID, choir = choir.ID, seeds = seeds.ID, hatchet = hatchet.ID, shelfWood, shelfIron, shelfSeed,
                oldIron, oldSeed, cash, till, price, credit, difference, refusal,
                offer = deal.Gives.Select(line => new { line.Item.ID, line.Item.BlueprintName, line.Count }).ToArray() });
            yield return Tap(Key.O);
            yield return Capture("west-bridge-shop-deal");
            if (refusal != null || !(bool)Field(ui, "_confirmDeal") || !(bool)Field(ui, "_confirmActive"))
            {
                _westBridgeStop = $"Orrit's offered deal did not reach confirmation (three boards {price}, goods {credit}, purse {cash}, {ui.StatusMessage}).";
                yield return CloseNormal();
                yield break;
            }
            yield return Tap(Key.Y);
            int endCash = TradeSystem.GetDrams(Player), endTill = TradeSystem.GetDrams(seller);
            bool settled = Packed(wood) == 4 && OnShelf(wood) == shelfWood - 3
                && Packed(iron) == oldIron - 2 && OnShelf(iron) == shelfIron + 2
                && Packed(seed) == oldSeed - 2 && OnShelf(seed) == shelfSeed + 2
                && endCash == cash - difference && endTill == till + difference && Owns(Player, hatchet);
            _observations.Add(new { phase = "west-bridge-shop-settlement", tick = Tick, status = ui.StatusMessage,
                endCash, endTill, playerWood = Packed(wood), playerIron = Packed(iron), playerSeeds = Packed(seed),
                merchantWood = OnShelf(wood), merchantIron = OnShelf(iron), merchantSeeds = OnShelf(seed),
                carriedBoardStacks = pack.Objects.Where(e => e.BlueprintName == wood && Owns(Player, e))
                    .Select(e => new { e.ID, units = Units(e) }).ToArray(),
                merchantLots = seller.GetPart<InventoryPart>().Objects.Where(e => Owns(seller, e)
                    && (e.BlueprintName == wood || e.BlueprintName == iron || e.BlueprintName == seed))
                    .Select(e => new { e.ID, e.BlueprintName, units = Units(e) }).ToArray(), settled });
            Check("west_bridge_shop_settled", settled);
            yield return CloseNormal();
            if (!settled) { _westBridgeStop = "The confirmed native exchange failed conservation of goods or money."; yield break; }

            yield return WestBridgeWalk(21, 14, "shop-return");
            if (_westBridgeStop != null) yield break;
            var oldBoxes = pack.Objects.Where(e => e.BlueprintName == "CampBox").Select(e => e.ID).ToArray();
            yield return WestBridgeCraftBox("shop");
            if (_westBridgeStop != null) yield break;
            var box = pack.Objects.FirstOrDefault(e => e.BlueprintName == "CampBox" && e.ID == _westBridgeBoxId);
            bool returned = At.X == 21 && At.Y == 14 && Owns(Player, box) && !oldBoxes.Contains(box.ID)
                && Packed(wood) == 0 && Owns(Player, hatchet) && TradeSystem.GetDrams(Player) == endCash;
            _observations.Add(new { phase = "west-bridge-shop-return", start, end = Tick, localInputs = _localInputs - inputStart,
                hp = Player.GetStatValue("Hitpoints"), player = Zone.GetEntityPosition(Player).ToString(), box = box?.ID,
                cash = endCash, timber = Packed(wood), hatchet = hatchet.ID, returned });
            Check("west_bridge_shop_boxed_return", returned);
            yield return Capture("west-bridge-shop-boxed");
            if (!returned) _westBridgeStop = "The new camp box or its original material bill did not match at the west landing.";
        }
    }
}
