from pathlib import Path
repo=Path('/Users/steven/caves-of-ooo')
def change(file, pairs):
    p=repo/file;s=p.read_text()
    for old,new in pairs:
        assert s.count(old)==1, (file, old)
        s=s.replace(old,new)
    p.write_text(s)

order='Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.cs'
change(order,[
('AwaitingPickup, Returning, Delivered, HandedOver, Lost }','AwaitingPickup, Returning, Delivered, HandedOver, Lost, KeptAfterRepair }'),
('&& order.Phase != PeatClayOrderPhase.HandedOver && (item == order.Stock || item == order.Cargo);',
 '&& (order.Phase is PeatClayOrderPhase.Open or PeatClayOrderPhase.AwaitingPickup or PeatClayOrderPhase.Returning or PeatClayOrderPhase.Delivered)\n                && (item == order.Stock || item == order.Cargo);'),
('PeatClayOrderPhase.HandedOver => "The two measures are ready for the traveler to use at the rig.",',
 '''PeatClayOrderPhase.HandedOver => Rig?.GetPart<RepairablePart>()?.Repaired == true
                ? "The rig is repaired." : "Ressa handed you both measures for the rig.",
            PeatClayOrderPhase.KeptAfterRepair => "Ressa kept the clay when the rig stopped needing the order.",'''),
('''                Phase = PeatClayOrderPhase.Delivered;
                if (here.IsVisible) MessageLog.Add("Ressa brings the clay back to the rig.");''',
 '''                Phase = PeatWorksCutterSite.DamagedRig(Rig, zone) ? PeatClayOrderPhase.Delivered : PeatClayOrderPhase.KeptAfterRepair;
                if (here.IsVisible) MessageLog.Add(Phase == PeatClayOrderPhase.Delivered
                    ? "Ressa brings the clay back to the rig." : "Ressa returns and keeps the clay she bought.");'''),
('''            if ((Phase is PeatClayOrderPhase.Returning or PeatClayOrderPhase.Delivered) && !CarryingBoth()) Execute(MarkLost);''',
 '''            if ((Phase is PeatClayOrderPhase.Returning or PeatClayOrderPhase.Delivered) && !CarryingBoth()) Execute(MarkLost);
            else if (Phase == PeatClayOrderPhase.Delivered && !PeatWorksCutterSite.DamagedRig(Rig, zone))
                Phase = PeatClayOrderPhase.KeptAfterRepair;'''),
('&& FitsWhileLoaded() && RouteHome(Buyer, zone) != null);','&& FitsWhileLoaded() && LandingSafe(zone) && LocalPorterPart.CanDoLocalWork(Buyer, zone)\n                && RouteHome(Buyer, zone) != null);')])
trade='Assets/Scripts/Gameplay/Economy/TradeSystem.cs'
change(trade,[('private static bool AllowsTraderItem(Entity trader, Entity item, bool fromTrader)','internal static bool AllowsTraderItem(Entity trader, Entity item, bool fromTrader)')])
ui='Assets/Scripts/Presentation/UI/TradeUI.cs'
change(ui,[('if (item.GetPart<CommercePart>() != null)','if (item.GetPart<CommercePart>() != null && TradeSystem.AllowsTraderItem(_trader, item, fromTrader: false))')])
