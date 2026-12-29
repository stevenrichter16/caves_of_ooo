var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z = input.CurrentZone;
return new {
    tick=input.TurnManager.TickCount, zone=z.ZoneID,
    read=CavesOfOoo.Core.NarrativeStatePart.Current.GetFact(CavesOfOoo.Core.ReadableDocumentPart.ReadFact("gantry-manifest")),
    open=CavesOfOoo.Core.SettlementManager.Current.HasExistingCondition(z.ZoneID,"Gantry.ManifestEntered"),
    signed=CavesOfOoo.Core.SettlementManager.Current.HasExistingCondition(z.ZoneID,"Gantry.ShortCountSigned") };
