namespace CavesOfOoo.Core
{
    /// <summary>
    /// SPELLCRAFT SM7 (Docs/SPELLCRAFT-STATUS-SYNERGY.md §4.1, pillar 3)
    /// — ink charges on a grimoire.
    ///
    /// <para><b>The third "oomph" pillar.</b> Skill spells cost only a
    /// cooldown. A rite additionally spends a charge from any carried inked
    /// grimoire, which is what stops rites from simply being
    /// better skills.</para>
    ///
    /// <para><b>Why the book still matters after you read it.</b>
    /// <see cref="GrimoirePart"/> does NOT destroy a grimoire on reading
    /// — the book stays in the inventory. That turns out to be exactly
    /// the right behaviour for this design: reading TEACHES the rite,
    /// but carrying the inked book is what lets you CAST it. A grimoire
    /// is a physical thing you keep and maintain, not a one-time unlock,
    /// and a depleted one is a real inventory problem.</para>
    ///
    /// <para><b>Rhythmic, not precious</b> (user decision, 2026-08-09):
    /// ~10 charges with cheap re-inking. The prime→detonate loop should
    /// become a habit before it becomes a ration.</para>
    /// </summary>
    public class GrimoireChargePart : Part, IDescribeState, IInventoryActionReceiptOwner
    {
        public override string Name => "GrimoireCharge";
        public const string ReinkCommand = "ReinkGrimoire";
        internal const string QuotedReinkPrefix = ReinkCommand + "|";
        public static bool IsReinkCommand(string command) => command == ReinkCommand
            || command?.StartsWith(QuotedReinkPrefix, System.StringComparison.Ordinal) == true;
        public bool OwnsInventoryReceipt(string command) => IsReinkCommand(command);

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 30;
        public string DescribeState(DescribeContext context) =>
            MaxCharges > 0 && Charges >= 0 && Charges <= MaxCharges
                ? $"Ink charges: {Charges}/{MaxCharges}" : null;

        /// <summary>Ink remaining. Public field so the reflection-based
        /// save path round-trips it without special handling.</summary>
        public int Charges = 10;

        /// <summary>Ceiling for re-inking.</summary>
        public int MaxCharges = 10;

        /// <summary>Charges restored per <c>InkVial</c> consumed.</summary>
        public int ChargesPerVial = 5;

        public bool HasCharge => Charges > 0;

        /// <summary>Spends one charge. False when empty — callers must
        /// treat that as a refusal, not a free cast.</summary>
        public bool TrySpend()
        {
            if (Charges <= 0) return false;
            Charges--;
            return true;
        }

        /// <summary>Refills, clamped. Returns how many were actually
        /// added, so a caller can decline to consume a vial that would
        /// be wasted on a nearly-full book.</summary>
        public int Refill(int amount)
        {
            if (amount <= 0 || Charges < 0 || MaxCharges <= 0 || Charges >= MaxCharges) return 0;
            int before = Charges;
            Charges = (int)System.Math.Min((long)MaxCharges, (long)Charges + amount);
            return Charges - before;
        }

        public override bool HandleEvent(GameEvent e)
        {
            var actor=e.GetParameter<Entity>("Actor");
            if(e.ID=="GetInventoryActions")
            {
                var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                GrimoireInkService.AddAction(actor, this, zone, e.GetParameter<InventoryActionList>("Actions"));
                return true;
            }
            var command = e.GetStringParameter("Command");
            if(e.ID!="InventoryAction"||!IsReinkCommand(command))return true;
            if(e.GetParameter<bool>("GrimoireReinkAttempted"))return true;
            e.SetParameter("GrimoireReinkAttempted",true);
            if(!GrimoireInkService.TryReink(actor,this,e.GetParameter<Zone>("Zone"),
                e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"), command))return true;
            e.Handled=true;return false;
        }
    }
}
