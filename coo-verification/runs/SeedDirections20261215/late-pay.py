from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Farming/SeedPart.cs')
s=p.read_text()
def rep(x,y):
 global s
 assert s.count(x)==1,x
 s=s.replace(x,y)
rep('bool Current()\n            {','bool Current(Entity plantedCrop = null)\n            {')
rep('|| !SiteCurrent()', '|| !SiteCurrent(plantedCrop)')
rep('                var receipt = InventoryTransferSnapshot.Capture(carrierInv);\n','')
rep('                    receipt.Restore();\n','')
i=s.index('                if (!receipt.Apply')
j=s.index('                ZoneRenderHooks.MarkCellDirty(pos.x, pos.y, "CropPlanted");',i)
s=s[:i]+'''                // An observer may change the bed or spend a different unit
                // from this stack. Leave its changes intact on refusal by
                // collecting only after the original seed and site still match.
                transaction.BeforeCommit(() => Current(crop) && crop.SpatialZone == zone
                    && zone.GetEntityCell(crop) == cell && cell.Objects.Contains(crop)
                    && crop.GetPart<CropPart>() == planted && planted.ParentEntity == crop);
                InventoryTransferSnapshot payment = null;
                transaction.ApplyAtCommit(() =>
                {
                    if (!Current(crop)) throw new InvalidOperationException("The seed or planting place changed.");
                    payment = InventoryTransferSnapshot.Capture(carrierInv);
                    if (!payment.Apply(() => carrierInv.TryStageConsumeOne(seed, transaction)))
                        throw new InvalidOperationException("The seed is no longer available to plant.");
                }, () => payment?.Restore());
''' +s[j:]
p.write_text(s)
