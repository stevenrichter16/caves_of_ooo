using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Goods a working trader wants (Docs/NPC-LIVELIHOOD-ECONOMY.md). Reading a need or a quote changes nothing.
    /// <see cref="TradeSystem.GetSellPrice(Entity, double, Entity, int)"/> is the only place the better rate is paid.
    /// </summary>
    public static class Livelihoods
    {
        public const string ResourcePath = "Content/Data/Livelihoods";
        /// <summary>Days of use settled after a long absence. Longer gaps are forgiven, not saved up.</summary>
        public const int MaxCatchUpDays = 4;
        /// <summary>The cheapest any shop sells at before performance: a Loved faction (0.85) at the best place
        /// discount (0.90, below every authored combination). No need pays more than this buys for.</summary>
        public const double CheapestShelf = 0.85 * 0.90;

        [Serializable] public sealed class Need
        {
            public string Id, GoodsText, Ask, Short, Full, Filled;
            public List<string> Goods = new List<string>();
            /// <summary>Plural names, in step with Goods; empty where the singular serves.</summary>
            public List<string> Names = new List<string>();
            public int Target, UsedPerDay;
            /// <summary>Units daily use leaves alone, for the trader's own cooking or repairs.</summary>
            public int KeepBack;
            public double Extra;
        }
        [Serializable] public sealed class Row { public string Id, Who; public List<Need> Needs = new List<Need>(); }
        [Serializable] public sealed class FileData { public List<Row> Livelihoods = new List<Row>(); }

        static Dictionary<string, Row> rows;
        static readonly Need[] None = new Need[0];

        public static IEnumerable<Row> All { get { Load(); return rows.Values; } }
        static void Load()
        {
            if (rows != null) return;
            rows = new Dictionary<string, Row>(StringComparer.Ordinal);
            var asset = Resources.Load<TextAsset>(ResourcePath);
            var file = asset == null ? null : JsonUtility.FromJson<FileData>(asset.text);
            if (file?.Livelihoods == null) return;
            foreach (var row in file.Livelihoods)
                if (!string.IsNullOrEmpty(row?.Id) && row.Needs != null) rows[row.Id] = row;
        }

        public static IReadOnlyList<Need> NeedsOf(Entity trader)
        {
            string id = trader?.GetPart<LivelihoodPart>()?.Id;
            if (string.IsNullOrEmpty(id) || ChoirOffering.KeepsNoShop(trader)) return None;
            Load();
            return rows.TryGetValue(id, out var row) ? row.Needs : (IReadOnlyList<Need>)None;
        }

        public static Need NeedFor(Entity trader, Entity good)
        {
            if (good == null) return null;
            var needs = NeedsOf(trader);
            for (int i = 0; i < needs.Count; i++) if (needs[i].Goods.Contains(good.BlueprintName)) return needs[i];
            return null;
        }

        // ---- What the player has been told ----

        static string HeardKey(Row row, Need need) => "HeardWant." + row.Id + "." + need.Id;

        /// <summary>The listener now knows what this trader's kind pays more for. Talk and the trade screen teach it.</summary>
        public static void Learn(Entity listener, Entity trader)
        {
            string id = trader?.GetPart<LivelihoodPart>()?.Id;
            if (listener == null || NeedsOf(trader).Count == 0 || !rows.TryGetValue(id, out var row)) return;
            foreach (var need in row.Needs) listener.SetIntProperty(HeardKey(row, need), 1);
        }

        /// <summary>True when someone has told this holder they pay more for the good. Allocates nothing.</summary>
        public static bool IsHeardWanted(Entity holder, Entity good)
        {
            if (holder == null || good?.BlueprintName == null || holder.IntProperties.Count == 0) return false;
            Load();
            foreach (var row in rows.Values)
                foreach (var need in row.Needs)
                    if (need.Goods.Contains(good.BlueprintName) && holder.GetIntProperty(HeardKey(row, need)) > 0) return true;
            return false;
        }

        /// <summary>Who has said they pay more for the good, such as "Innkeepers", or null.</summary>
        public static string HeardWanters(Entity holder, Entity good)
        {
            if (!IsHeardWanted(holder, good)) return null;
            var who = new List<string>();
            foreach (var row in rows.Values)
                if (!string.IsNullOrEmpty(row.Who) && !who.Contains(row.Who)
                    && row.Needs.Any(n => n.Goods.Contains(good.BlueprintName) && holder.GetIntProperty(HeardKey(row, n)) > 0)) who.Add(row.Who);
            return who.Count == 0 ? null : string.Join(" and ", who);
        }

        /// <summary>A good's name for a count: the plural where the data gives one.</summary>
        public static string GoodName(Need need, string blueprint, string single, int count)
        {
            int index = need.Goods.IndexOf(blueprint);
            return count != 1 && index >= 0 && index < need.Names.Count && !string.IsNullOrEmpty(need.Names[index]) ? need.Names[index] : single;
        }

        /// <summary>A line added to a greeting. Where the greeting is narration with quoted speech, the line is quoted the same way.</summary>
        public static string Spoken(string before, string line)
        {
            if (before == null) return line;
            if (before.Contains(" '") && before.TrimEnd().EndsWith("'")) return "'" + line + "'";
            if (before.Contains(" \"") && before.TrimEnd().EndsWith("\"")) return "\"" + line + "\"";
            return line;
        }

        /// <summary>Units still wanted: the target less what the trader holds and what a booked porter is bringing.</summary>
        public static int Remaining(Entity trader, Need need)
        {
            if (need == null || trader?.GetPart<InventoryPart>() is not { } stock) return 0;
            long held = Held(stock, need);
            if (trader.GetPart<MerchantPickupPart>() is { Active: true } coming && need.Goods.Contains(coming.MaterialBlueprint))
                held += coming.Units;
            return (int)Math.Max(0, need.Target - held);
        }

        static long Held(InventoryPart stock, Need need)
        {
            long held = 0;
            foreach (var item in stock.Objects)
                if (item != null && need.Goods.Contains(item.BlueprintName)) held += Math.Max(0, BarterDeal.Units(item));
            return held;
        }

        /// <summary>The share of a good's worth paid for a wanted unit, given the ordinary share.</summary>
        public static double Rate(Need need, double performance, double ordinary)
        {
            double limit = Math.Min(1.0, CheapestShelf / Math.Max(0.01, performance));
            return Math.Max(ordinary, Math.Min(ordinary + need.Extra, limit));
        }

        /// <summary>How many units of each offered line get the better rate. Lines share a need; the dearest goods
        /// are counted first, so the order they were added never matters.</summary>
        internal static int[] Wanted(Entity trader, IReadOnlyList<BarterDeal.Line> lines)
        {
            var result = new int[lines.Count];
            if (NeedsOf(trader).Count == 0) return result;
            var left = new Dictionary<Need, int>();
            foreach (int i in Enumerable.Range(0, lines.Count).OrderByDescending(n => TradeSystem.GetItemValue(lines[n].Item, 1)))
            {
                var need = NeedFor(trader, lines[i].Item);
                if (need == null) continue;
                if (!left.TryGetValue(need, out int room)) room = Remaining(trader, need);
                result[i] = Math.Min(room, lines[i].Count);
                left[need] = room - result[i];
            }
            return result;
        }

        public static int Wanted(Entity trader, Entity good, int count)
            => Math.Min(Math.Max(0, count), Remaining(trader, NeedFor(trader, good)));

        /// <summary>Use up bought stock for each whole day that has passed. Called when the trader is met, when
        /// their zone is entered and while they are idle; never by a quote or a repaint.</summary>
        public static void UseStock(Entity trader, int tick)
        {
            var part = trader?.GetPart<LivelihoodPart>();
            if (part == null || tick < 0) return;
            if (part.LastUseTick < 0 || part.LastUseTick > tick) { part.LastUseTick = tick; return; }
            int days = (tick - part.LastUseTick) / WorldClock.DayLengthTicks;
            if (days < 1) return;
            part.LastUseTick += days * WorldClock.DayLengthTicks;
            if (trader.GetPart<InventoryPart>() is not { } stock || trader.GetStatValue("Hitpoints", 1) <= 0) return;
            foreach (var need in NeedsOf(trader))
            {
                int used = 0, due = need.UsedPerDay * Math.Min(days, MaxCatchUpDays);
                while (used < due && Held(stock, need) > need.KeepBack && NextToUse(stock, need) is { } item && stock.TryConsumeOne(item)) used++;
                if (used > 0)
                    Diag.Record("trade", "WorkStockUsed", actor: trader, target: trader, payload: new { need = need.Id, used, days });
            }
        }

        static Entity NextToUse(InventoryPart stock, Need need)
        {
            foreach (var item in stock.Objects)
                if (item != null && need.Goods.Contains(item.BlueprintName) && !item.HasTag("NoTrade")
                    && !LocalPorterReservationPart.Blocks(item) && stock.CanConsumeOne(item)) return item;
            return null;
        }

        /// <summary>After a committed sale: the trader says whether that is enough.</summary>
        internal static void Thank(Entity seller, Entity trader, IReadOnlyList<(Need need, int units)> bought)
        {
            foreach (var group in bought.Where(b => b.need != null && b.units > 0).GroupBy(b => b.need))
            {
                int left = Remaining(trader, group.Key), units = group.Sum(b => b.units);
                MessageLog.Add($"{trader.GetDisplayName()}: \"{(left == 0 ? group.Key.Filled : $"Good. {Amount(left)} more would do.")}\"");
                Diag.Record("trade", "NeedSupplied", actor: seller, target: trader, payload: new { need = group.Key.Id, units, left });
            }
        }

        /// <summary>Old saves hold traders made before this part. Their blueprint says what it should be; stock and purse are untouched.</summary>
        public static void UpgradeExistingTrader(Entity trader, EntityFactory factory)
        {
            if (trader?.BlueprintName == null || factory == null || trader.HasPart<LivelihoodPart>()
                || !factory.Blueprints.TryGetValue(trader.BlueprintName, out var blueprint)
                || !blueprint.Parts.TryGetValue("Livelihood", out var values) || !values.TryGetValue("Id", out string id)) return;
            trader.AddPart(new LivelihoodPart { Id = id });
        }

        /// <summary>The trade screen's line, or empty when nothing is wanted.</summary>
        public static string Describe(Entity trader)
        {
            string text = "";
            foreach (var need in NeedsOf(trader))
            {
                int left = Remaining(trader, need);
                if (left > 0) text += (text.Length == 0 ? "Pays more for " : "; ") + $"{left} more of: {need.GoodsText}";
            }
            return text.Length == 0 ? "" : text + ".";
        }

        /// <summary>How a quoted sale divides, or null when no unit gets the better rate.</summary>
        public static string DescribeSale(Entity trader, Entity good, double performance, int count)
            => DescribeSale(trader, good, performance, count, Wanted(trader, good, count));

        internal static string DescribeSale(Entity trader, Entity good, double performance, int count, int wanted)
        {
            if (wanted == 0) return null;
            int ordinary = TradeSystem.GetOrdinarySellPrice(good, performance, trader, count);
            if (TradeSystem.GetSellPrice(good, performance, trader, count, wanted) <= ordinary)
                return "Wanted. Sell a few together to gain by it.";
            return (wanted == count ? "Wanted: better rate" : $"{wanted} of {count} at the better rate") + $". Usual price: {ordinary}.";
        }

        static readonly string[] Words = { "None", "One", "Two", "Three", "Four", "Five", "Six" };
        static string Amount(int n) => n < Words.Length ? Words[n] : n.ToString();

        static string Price(int amount, bool barter) => amount + (barter ? " in goods" : amount == 1 ? " dram" : " drams");

        // ---- Conversation ----

        internal const string AskAction = "AskLivelihoodNeeds";
        const string Topic = "LivelihoodNeeds";

        static bool CanAsk(Entity speaker, Entity listener) => ConversationManager.CurrentNode?.ID == "Start"
            && listener?.HasTag("Player") == true && NeedsOf(speaker).Count > 0 && ConversationManager.CanTrade(speaker);

        internal static void AppendChoice(List<ChoiceData> choices)
        {
            if (!CanAsk(ConversationManager.Speaker, ConversationManager.Listener)) return;
            choices.Insert(Math.Min(1, choices.Count), new ChoiceData
            {
                Text = "What are you short of?", Target = "",
                Actions = new List<ConversationParam> { new ConversationParam { Key = AskAction, Value = "" } }
            });
        }

        internal static string AppendText(string text, Entity speaker, Entity listener)
        {
            if (!CanAsk(speaker, listener)) return text;
            var need = NeedsOf(speaker).FirstOrDefault(n => Remaining(speaker, n) > 0);
            return need == null ? text : text + "\n\n" + Spoken(text, need.Ask);
        }

        internal static string Ask(Entity speaker, Entity listener, string unused)
        {
            if (!CanAsk(speaker, listener)) return "needs_unavailable";
            Learn(listener, speaker);
            double performance = TradeSystem.GetTradePerformance(listener);
            bool barter = Tender.For(speaker) == TenderKind.Barter;
            var lines = new List<string>();
            foreach (var need in NeedsOf(speaker))
            {
                int left = Remaining(speaker, need);
                lines.Add(left == 0 ? need.Full : need.Short.Replace("{n}", Amount(left)));
                if (left == 0) continue;
                // Quotes use a private sample that never enters the world.
                foreach (string good in need.Goods)
                {
                    var sample = TraderRestockSystem.Factory?.CreateEntity(good);
                    if (sample?.GetPart<CommercePart>() == null) continue;
                    lines.Add($"{left} {GoodName(need, good, InventoryPart.GetUnitDisplayName(sample), left)}: {Price(TradeSystem.GetSellPrice(sample, performance, speaker, left), barter)}"
                        + $" (usually {TradeSystem.GetOrdinarySellPrice(sample, performance, speaker, left)})");
                }
            }
            var page = new NodeData { ID = Topic, Text = string.Join("\n", lines) };
            page.Choices.Add(new ChoiceData { Text = "[Back]", Target = "Start" });
            ConversationManager.CurrentNode = page;
            return null;
        }
    }
}
