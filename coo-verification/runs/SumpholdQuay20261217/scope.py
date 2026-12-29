from pathlib import Path
from uuid import uuid4
r=Path('Assets/Scripts/Presentation/Rendering')
for name in ['PeatWorksRelief.Quay.cs','PeatWorksPalette.Quay.cs']:
 f=r/(name+'.meta')
 if not f.exists():f.write_text('fileFormatVersion: 2\nguid: '+uuid4().hex+'\n')
def rewrite(file,replacements):
 f=r/file
 v=f.read_text()
 for a,b in replacements:
  assert a in v, (file,a)
  v=v.replace(a,b)
 f.write_text(v)
rewrite('EnvironmentSpriteRenderer.cs',[
('!SoddenDistrictPlan.IsSupportedZone(zone?.ZoneID)\n                || !FlatPixelSoddenTravelCatalog.IsSupportedZone(zone)','!PeatWorksRelief.Supports(zone)'),
('SoddenDistrictPlan.IsSupportedZone(zone?.ZoneID)\n                && FlatPixelFallbackCatalog.IsCurrentGraph(zone) && FlatPixelSoddenTravelCatalog.IsSupportedZone(zone)','PeatWorksRelief.Supports(zone)'),
('SoddenDistrictPlan.IsSupportedZone(zone?.ZoneID)','PeatWorksRelief.Supports(zone)')])
rewrite('AnimatedEntityRenderer.FlatPixel.cs',[
('SoddenDistrictPlan.IsSupportedZone(_zone?.ZoneID)\n                    && FlatPixelSoddenTravelCatalog.IsSupportedZone(_zone)','PeatWorksRelief.Supports(_zone)'),
('body!=0 && FlatPixelSoddenTravelCatalog.IsSupportedZone(_zone)','body!=0 && PeatWorksRelief.Supports(_zone)')])
rewrite('PeatWorksRelief.cs',[
('sealed class PeatWorksRelief','sealed partial class PeatWorksRelief'),
('if (zone.ZoneID == SoddenDistrictPlan.WorksZoneID) wornLanes = null;', '''if (zone.ZoneID == SumpholdCompositionPlan.ZoneID)
            {
                wornLanes = null;
                var seed = WorldLocationContext.For(zone).WorldSeed;
                if (boatyard == null || seed != yardSeed)
                    boatyard = SumpholdCompositionPlan.Create(zone.ZoneID, yardSeed = seed);
            }
            else if (zone.ZoneID == SoddenDistrictPlan.WorksZoneID) wornLanes = null;'''),
('            detailColor = Color.white;\n            var variant', '''            if (zone.ZoneID == SumpholdCompositionPlan.ZoneID)
            {
                PaintQuay(zone,x,y,flat,ref ground,ref front,ref detail,out detailColor);
                return;
            }
            detailColor = Color.white;
            var variant'''),
('if (owner.BlueprintName == "StoneWall" && Native(zone,x,y,owner))','''if (zone.ZoneID==SumpholdCompositionPlan.ZoneID && owner.BlueprintName=="SandstoneWall"
                    && PlainForm(owner, "#") && FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(owner,x,y)>=0)
                    return entry = (Source.Wall, 1f);
                if (owner.BlueprintName == "StoneWall" && Native(zone,x,y,owner))'''),
('''            var body=PeatWorksFigures.LocalBody(zone,owner);
            if (body==0 || !FlatPixelFallbackCatalog.IsCurrentGraph(zone)
                || !FlatPixelSoddenTravelCatalog.IsSupportedZone(zone)
                || !ReferenceEquals(VisibleSource(zone,x,y),owner)) return null;
            return At(PeatWorksPalette.Residents+body-PeatWorksFigures.Watch).sprite;''','''            if (!Supports(zone) || owner==null || !ReferenceEquals(VisibleSource(zone,x,y),owner)) return null;
            var body=PeatWorksFigures.LocalBody(zone,owner);
            if (body!=0) return At(PeatWorksPalette.Residents+body-PeatWorksFigures.Watch).sprite;
            if (zone.ZoneID==SumpholdCompositionPlan.ZoneID && QuayProp(owner) is int fixture)
                return At(fixture).sprite;
            return null;''')])
rewrite('FlatPixelSoddenTravelCatalog.cs',[
('''            foreach (var owner in cell.Occupants)
            {
                // Hidden owners cannot reveal themselves by removing a disclosed board.''','''            return IsDisclosedBoard(zone,cell,selected.Owner,out board);
        }

        // A settlement can use the exact same test below its own visible
        // occupant without loading a second travel catalog or guessing by name.
        internal static bool IsDisclosedBoard(Zone zone, Cell cell, Entity selectedOwner, out Entity board)
        {
            board = null;
            if (cell==null || !cell.Explored || !cell.IsVisible || cell.ParentZone!=zone) return false;
            int x=cell.X, y=cell.Y;
            foreach (var owner in cell.Occupants)
            {
                // Hidden owners cannot reveal themselves by removing a disclosed board.'''),
('ReferenceEquals(selected.Owner, board)\n                || BoardCover(selected.Owner) && Placed(zone, cell, selected.Owner) && VisiblePhysicalOwner(selected.Owner)','ReferenceEquals(selectedOwner, board)\n                || BoardCover(selectedOwner) && Placed(zone, cell, selectedOwner) && VisiblePhysicalOwner(selectedOwner)')])
rewrite('../../Gameplay/World/Map/SeenTerrain.cs',[
('Mire = 6, Track = 7','Mire = 6, Track = 7,\n        Yard = 8, QuayRoad = 9, Canal = 10, Sandstone = 11'),
('(SoddenDistrictPlan.StopZoneID, "DressingShelter.SeenTerrain.v1")','(SoddenDistrictPlan.StopZoneID, "DressingShelter.SeenTerrain.v1"),\n            (SumpholdCompositionPlan.ZoneID, "Sumphold.SeenTerrain.v1")'),
('if (b > (byte)SeenTerrain.Track ||','''if (zone.ZoneID == SumpholdCompositionPlan.ZoneID)
                {
                    if (b > (byte)SeenTerrain.Sandstone || b is (byte)SeenTerrain.Mire or (byte)SeenTerrain.Grass
                        or (byte)SeenTerrain.Track or (byte)SeenTerrain.StoneWall) continue;
                }
                else if (b > (byte)SeenTerrain.Track ||''')])
rewrite('PeatWorksFog.cs',[
('if (flat.NativeForeground && flat.Kind == FlatPixelGreyboxKind.Wall','''if (district == SumpholdCompositionPlan.ZoneID)
            {
                if (flat.NativeForeground && flat.Owner?.BlueprintName=="SandstoneWall")
                    Observe(x,y,SeenTerrain.Sandstone);
                else if (flat.LocalGround && flat.Owner?.BlueprintName=="Floor") Observe(x,y,SeenTerrain.Yard);
            }
            if (flat.NativeForeground && flat.Kind == FlatPixelGreyboxKind.Wall'''),
('case SeenTerrain.Duckboard: return', '''case SeenTerrain.Yard: return PeatWorksPalette.YardFrame(x,y);
                case SeenTerrain.QuayRoad: return PeatWorksPalette.RoadFrame(x,y,Connections(x,y,surface));
                case SeenTerrain.Sandstone: return PeatWorksPalette.SandFrame(x,y,Connections(x,y,surface));
                case SeenTerrain.Canal: return PeatWorksPalette.CanalFrame(x,y,15^Connections(x,y,surface));
                case SeenTerrain.Duckboard: return''')])
