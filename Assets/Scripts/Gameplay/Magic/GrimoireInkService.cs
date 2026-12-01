using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Re-ink one exact carried book inside the native inventory receipt.
    /// Rental ink and the existing any-inked-book casting authority are unchanged.</summary>
    public static class GrimoireInkService
    {
        public static int PreviewGain(Entity actor,GrimoireChargePart charge)
        {
            var book=charge?.ParentEntity;var pack=actor?.GetPart<InventoryPart>();
            return charge!=null&&book!=null&&book.GetPart<GrimoireChargePart>()==charge
                &&book.Parts.Count(p=>p is GrimoireChargePart)==1&&book.GetPart<GrimoirePart>()?.ParentEntity==book
                &&InkActionRules.Carried(actor,pack,book)&&(book.GetPart<StackerPart>()?.StackCount??1)==1
                &&charge.Charges>=0&&charge.MaxCharges>0&&charge.Charges<charge.MaxCharges&&charge.ChargesPerVial>0
                ?(int)Math.Min((long)charge.ChargesPerVial,(long)charge.MaxCharges-charge.Charges):0;
        }
        private static bool ReadyVial(Entity actor, InventoryPart pack, Entity vial)
            => vial?.BlueprintName == "InkVial" && InkActionRules.Carried(actor, pack, vial)
                && vial.GetPart<InkVialPart>()?.ParentEntity == vial && vial.Parts.Count(part => part is InkVialPart) == 1;

        private static int Count(Entity vial) => vial.GetPart<StackerPart>()?.StackCount ?? 1;

        private static string QuoteCommand(Entity actor, GrimoireChargePart charge, Entity vial)
            => GrimoireChargePart.QuotedReinkPrefix
                + $"{Uri.EscapeDataString(actor.ID)}|{Uri.EscapeDataString(charge.ParentEntity.ID)}|"
                + $"{charge.Charges}|{charge.MaxCharges}|{charge.ChargesPerVial}|{Count(vial)}|{Uri.EscapeDataString(vial.ID)}";

        internal static void AddAction(Entity actor, GrimoireChargePart charge, Zone zone, InventoryActionList actions)
        {
            int gain = PreviewGain(actor, charge);
            if (actions == null || gain <= 0) return;
            if (!InkActionRules.CurrentActor(actor, zone, zone?.GetEntityCell(actor)))
            {
                actions.AddDisabled("Reink", "re-ink", "unavailable", "You cannot re-ink this book right now.", 'i', 19);
                return;
            }
            var pack = actor.GetPart<InventoryPart>();
            var vial = pack.Objects.FirstOrDefault(item => ReadyVial(actor, pack, item));
            if (vial == null)
            {
                actions.AddDisabled("Reink", "re-ink (needs one ink vial)", "missing-ink", "Needs one carried ink vial.", 'i', 19);
                return;
            }
            string change = $"{charge.Charges}/{charge.MaxCharges} to {charge.Charges + gain}/{charge.MaxCharges}";
            string label = StorageLabels.Read(vial).Text;
            string named = string.IsNullOrEmpty(label) ? "" : $" [{label}]";
            actions.AddActionWithHint("Reink", $"re-ink ({change}; 1 ink vial{named})", QuoteCommand(actor, charge, vial),
                $"Ink charges: {change}. Spends 1 whole ink vial{named}.", 'i', 19, false, ActionTime.OneAction);
        }

        public static bool TryReink(Entity actor,GrimoireChargePart charge,Zone zone,InventoryTransaction transaction,
            string command = GrimoireChargePart.ReinkCommand)
        {
            var book=charge?.ParentEntity;var pack=actor?.GetPart<InventoryPart>();
            int gain=PreviewGain(actor,charge);var at=zone?.GetEntityCell(actor);
            if(transaction==null||gain<=0||!InkActionRules.CurrentActor(actor,zone,at))
                return Reject(actor,book,"unavailable","That book cannot be re-inked right now.");
            bool quoted = command != GrimoireChargePart.ReinkCommand;
            var vial = pack.Objects.FirstOrDefault(e => ReadyVial(actor, pack, e)
                && (!quoted || command == QuoteCommand(actor, charge, e)));
            if (quoted && vial == null) return Reject(actor, book, "quote-changed", "The quoted book or ink has changed. Reopen the item menu.");
            if(vial==null)return Reject(actor,book,"missing-ink","Re-inking needs one carried ink vial.");
            if(!transaction.TryClaim(actor,actor,GrimoireChargePart.ReinkCommand)
                ||!transaction.TryClaim(book,actor,GrimoireChargePart.ReinkCommand)
                ||!transaction.TryClaim(vial,actor,GrimoireChargePart.ReinkCommand))
                return Reject(actor,book,"in-progress","That book or ink is already in use.");
            int before=charge.Charges,maximum=charge.MaxCharges,perVial=charge.ChargesPerVial;
            int vialCount = Count(vial);
            var physics = vial.GetPart<PhysicsPart>();
            var stack = vial.GetPart<StackerPart>();
            var ink = vial.GetPart<InkVialPart>();
            string vialId = vial.ID;
            bool VialPaid() => vial.ID == vialId && vial.GetPart<PhysicsPart>() == physics
                && vial.GetPart<StackerPart>() == stack && vial.GetPart<InkVialPart>() == ink
                && (vialCount > 1 ? ReadyVial(actor, pack, vial) && Count(vial) == vialCount - 1
                    : !pack.Objects.Any(item => item?.ID == vialId) && vial.SpatialZone == null
                        && physics is { InInventory: null, Equipped: null });
            bool paid = false;
            var receipt=InventoryTransferSnapshot.Capture(pack);
            transaction.Do(null, () =>
            {
                // A separate callback may reclaim the consumed entity. Restore
                // only our changes that are still ours to undo.
                if (paid && !VialPaid()) receipt.RestoreExcept(new HashSet<Entity> { vial });
                else receipt.Restore();
            });
            paid = receipt.Apply(() => pack.TryConsumeOne(vial));
            if(!paid||!receipt.ClaimChanges(transaction,actor,GrimoireChargePart.ReinkCommand)
                ||!InkActionRules.CurrentActor(actor,zone,at)||actor.GetPart<InventoryPart>()!=pack
                ||PreviewGain(actor,charge)!=gain||charge.Charges!=before||charge.MaxCharges!=maximum||charge.ChargesPerVial!=perVial)
                return Reject(actor,book,"state-changed","The book or ink is no longer available.");
            transaction.Do(()=>charge.Charges=before+gain,()=>charge.Charges=before);
            transaction.BeforeCommit(() => InkActionRules.CurrentActor(actor, zone, at) && actor.GetPart<InventoryPart>() == pack
                && InkActionRules.Carried(actor, pack, book) && book.GetPart<GrimoireChargePart>() == charge
                && book.Parts.Count(part => part is GrimoireChargePart) == 1
                && charge.Charges == before + gain && charge.MaxCharges == maximum && charge.ChargesPerVial == perVial
                && VialPaid());
            transaction.AfterCommit(()=>
            {
                MessageLog.Add("You re-ink "+book.GetDisplayName()+". (+"+gain+" charges, "+charge.Charges+"/"+maximum+")");
                Diag.Record("event","GrimoireReinked",actor,book,new{vialId=vial.ID,amount=gain,charges=charge.Charges,maximum});
            });
            return true;
        }
        static bool Reject(Entity actor,Entity book,string reason,string message)
        {MessageLog.Add(message);Diag.Record("event","GrimoireReinkRejected",actor,book,new{reason});return false;}
    }

    // Local physical-input rules shared by the two connected ink actions, not a recipe engine.
    internal static class InkActionRules
    {
        internal static bool Carried(Entity actor,InventoryPart pack,Entity item)
        {
            var physics=item?.GetPart<PhysicsPart>();var stack=item?.GetPart<StackerPart>();
            return actor!=null&&pack?.ParentEntity==actor&&actor.GetPart<InventoryPart>()==pack&&item!=null
                &&!string.IsNullOrEmpty(item.ID)&&item.HasTag("Item")&&!item.HasTag("Creature")&&!item.HasTag("Terrain")
                &&item.SpatialZone==null&&physics?.ParentEntity==item&&physics.Takeable&&!physics.Solid
                &&physics.InInventory==actor&&physics.Equipped==null&&pack.FindEquippedBodyPart(item)==null
                &&!pack.EquippedItems.ContainsValue(item)&&pack.Objects.Count(e=>e==item||e?.ID==item.ID)==1
                &&pack.Objects.Contains(item)&&(stack==null||stack.ParentEntity==item&&stack.StackCount>0&&stack.StackCount<=stack.MaxStack);
        }
        internal static bool CurrentActor(Entity actor,Zone zone,Cell anchor)
        {
            if(actor==null||zone==null||anchor==null||!actor.HasTag("Player")||actor.SpatialZone!=zone
                ||zone.GetEntityCell(actor)!=anchor||!anchor.Objects.Contains(actor)||actor.GetStatValue("Hitpoints",0)<=0
                ||CombatSystem.IsDeathHandled(actor)||actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()==true)return false;
            var manager=WorldLocationContext.For(zone);
            return manager==null||manager.CachedZones.TryGetValue(zone.ZoneID,out var cached)&&ReferenceEquals(cached,zone);
        }
    }
}
