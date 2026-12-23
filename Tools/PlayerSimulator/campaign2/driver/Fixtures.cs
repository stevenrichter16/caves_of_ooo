// Investigator-only setup operations on fresh disposable worlds. No external path,
// arbitrary command, credential, test response or player strategy is accepted.
public sealed partial class SimulatorDriver
{
    static readonly string[] Crops = { "CandyCarrot", "CandyCarrot", "Emberwheat", "Emberwheat",
        "Marlroot", "Marlroot", "Pitchpod", "Pitchpod", "Knotflax", "Seamleaf" };
    static readonly int[] Ages = { 0, 1, 0, 1, 1, 2, 1, 2, 0, 1 };
    static readonly int[] Dx = { 1, 2,-1, 2,-2, 1, 0,-1,-2, 0, 1,-1, 2,-2 };
    static readonly int[] Dy = { 0, 1, 1,-1, 0, 1,-1,-2, 1, 1,-1, 0, 0,-1 };
    Entity planted;
    Entity seedOwner;
    int specimen;
    int px, py;

    void PrepareFixture(Setup setup)
    {
        preparedCode = setup.kind;
        var zone = input.CurrentZone;
        var actor = input.PlayerEntity;
        var (x,y) = zone.GetEntityPosition(actor);
        var factory = input.EntityFactory;
        var bag = actor.GetPart<InventoryPart>();
        privateNotes = Array.Empty<string>();
        switch (setup.kind)
        {
            case "well":
            {
                var keeper = zone.GetAllEntities().Where(e => e.BlueprintName == "WellKeeper")
                    .OrderBy(e => e.ID,StringComparer.Ordinal).FirstOrDefault();
                bool available = keeper != null && zone.InBounds(x-1,y-1)
                    && (zone.GetEntityPosition(keeper) == (x-1,y-1)
                    || (zone.CanPlaceFootprint(keeper,x-1,y-1) && zone.MoveEntity(keeper,x-1,y-1)));
                var vessel = factory.CreateEntity("LiquidFlask");
                var flask = vessel?.GetPart<LiquidVesselPart>();
                if (flask != null) { flask.Volume = Math.Min(flask.Capacity,4); flask.LiquidId="water"; }
                privateNotes = new [] { "keeper|" + available + "|" + EntityName(keeper),
                    "flask|" + (flask != null && bag.AddObject(vessel)) };
                break;
            }
            case "move":
            {
                var keeper = zone.GetAllEntities().FirstOrDefault(e => e.BlueprintName=="WellKeeper"
                    && zone.GetEntityPosition(e)==(x-1,y-1));
                bool moved = false;
                if (keeper != null) foreach (var point in new [] {(x-2,y-1), (x-1,y-2), (x,y-1), (x-1,y)})
                {
                    if (!zone.InBounds(point.Item1,point.Item2) ||
                        !zone.CanPlaceFootprint(keeper,point.Item1,point.Item2)) continue;
                    if (zone.MoveEntity(keeper,point.Item1,point.Item2)) { moved=true; break; }
                }
                privateNotes = new [] { "moved|" + moved + "|" + EntityName(keeper) };
                break;
            }
            case "pile":
                privateNotes = new [] {"DriedMeat","HealingTonic","SilverSand","CandyCarrot","LiquidFlask"}
                    .Select(name => { var e=factory.CreateEntity(name);
                        return name+"|"+(e != null && zone.AddEntity(e,x,y)); }).ToArray();
                break;
            case "field":
                if (setup.argument < 1 || setup.argument > Crops.Length) throw new Exception("Unassigned plant");
                specimen = setup.argument-1;
                planted = Plot(zone,x,y,specimen,out px,out py);
                // Vary the neighbors without identifying any crop to the actor.
                for (int offset=1;offset<=1+specimen%3;offset++)
                    Plot(zone,x,y,(specimen+offset*3)%Crops.Length,out _,out _);
                privateNotes = new [] {"specimen|"+specimen+"|"+EntityName(planted),
                    "layout|"+(24122026 + specimen * 131)};
                break;
            case "seed":
            {
                if (setup.argument != 1 && setup.argument != 3 && setup.argument != 5 && setup.argument != 7)
                    throw new Exception("Unexpected seed");
                specimen=setup.argument-1;
                var cell=zone.GetCell(x,y);
                var ground=cell.Objects.FirstOrDefault(e => e.HasTag("Terrain") && !e.HasTag("Solid"));
                if (ground!=null)
                {
                    ground.SetTag("Plantable");
                    if (!ground.HasPart<CultivatedSoilPart>()) ground.AddPart(new CultivatedSoilPart());
                }
                string name=Crops[specimen]+"Seed";
                var seed=factory.CreateEntity(name);
                bool added=seed!=null && bag.AddObject(seed);
                seedOwner=bag.Objects.FirstOrDefault(e => e.BlueprintName==name);
                privateNotes=new [] {"add|"+added+"|"+EntityName(seedOwner),"bed|"+CultivatedSoilPart.IsCultivated(zone,cell)};
                break;
            }
            case "plant":
            {
                bool success=seedOwner!=null && InventoryOperation(seedOwner,"PlantSeed");
                planted=zone.GetCell(x,y).Objects.FirstOrDefault(e => e.BlueprintName==Crops[specimen]+"Crop");
                px=x; py=y;
                privateNotes=new [] {"planted|"+success+"|"+EntityName(planted)};
                break;
            }
            case "grow":
            {
                var part=planted?.GetPart<CropPart>();
                if (part==null || planted.SpatialZone!=zone) { privateNotes=new [] {"no crop"}; break; }
                int wet=part.TicksPerStage;
                // Direct fixture units exercise the production growth transition.
                // They are recorded separately from elapsed world ticks.
                part.Water(wet);
                CropSystem.AdvanceWetUnits(zone,planted,part,wet);
                privateNotes=new [] {"wet units|"+wet+"|"+part.GrowthStage+"|"+part.YieldBlueprint};
                break;
            }
            case "harvest":
            {
                var part=planted?.GetPart<CropPart>();
                bool standing=part!=null && planted.SpatialZone==zone && part.HarvestAtMaturity;
                bool gathered=standing && InventoryOperation(planted,"HarvestCultivatedCrop");
                privateNotes=new [] {"standing|"+standing+"|harvest|"+gathered,
                    "on ground|"+string.Join(";",zone.GetCell(x,y).Objects.Select(EntityName))};
                break;
            }
            default: throw new Exception("Unknown fixture");
        }
        input.ZoneRenderer.RenderZone();
    }

    bool InventoryOperation(Entity item,string action)
    {
        var command=new CavesOfOoo.Core.Inventory.Commands.PerformInventoryActionCommand(item,action);
        return InventorySystem.ExecuteCommand(command,input.PlayerEntity,input.CurrentZone).Success;
    }

    Entity Plot(Zone zone,int x,int y,int index,out int tx,out int ty)
    {
        tx=ty=-1;
        // A fixture-local shuffle, independent of both game and provider randomness.
        var layout = new System.Random(24122026 + specimen * 131 + index * 17);
        int[] order = Enumerable.Range(0, Dx.Length).ToArray();
        for (int i=order.Length-1;i>0;i--)
        {
            int j=layout.Next(i+1);
            int swap=order[i]; order[i]=order[j]; order[j]=swap;
        }
        foreach (int k in order)
        {
            int cx=x+Dx[k], cy=y+Dy[k];
            if (!zone.InBounds(cx,cy)) continue;
            var cell=zone.GetCell(cx,cy);
            if (!cell.Explored || !cell.IsVisible || cell.Objects.Any(e=>!e.HasTag("Terrain") ||
                e.HasTag("Solid") || e.HasPart<CropPart>() || e.HasPart<LiquidPoolPart>())) continue;
            var crop=input.EntityFactory.CreateEntity(Crops[index]+"Crop");
            var part=crop?.GetPart<CropPart>();
            if (part==null || !zone.AddEntity(crop,cx,cy)) return null;
            tx=cx; ty=cy;
            if (!CropTime.Reconcile(part,zone,WorldClock.CurrentTick)) return null;
            int units=Ages[index]*part.TicksPerStage;
            if (units>0) { part.Water(units); CropSystem.AdvanceWetUnits(zone,crop,part,units); }
            return crop;
        }
        return null;
    }

    void ObserveFixture(Evidence data)
    {
        if (planted == null || planted.SpatialZone != input.CurrentZone || px < 0 || py < 0) return;
        var renderer=input.ZoneRenderer;
        var tilemap=(UnityEngine.Tilemaps.Tilemap)Field(renderer,"_tilemap");
        var at=new Vector3Int(px,Zone.Height-1-py,0);
        var tile=tilemap.GetTile(at);
        var center=Camera.main.WorldToScreenPoint(tilemap.GetCellCenterWorld(at));
        data.screenX=Mathf.RoundToInt(center.x);
        data.screenY=Screen.height-Mathf.RoundToInt(center.y);
        data.gridX=px;data.gridY=py;
        var part=planted.GetPart<CropPart>();
        var env=Field(renderer,"_envSpriteRenderer");
        var receipts=env==null?null:Field(env,"_flatPaintReceipts") as Array;
        var receipt=receipts?.GetValue(py*Zone.Width+px);
        var owner=receipt==null?null:Field(receipt,"Owner") as Entity;
        bool visible=input.CurrentZone.GetCell(px,py).IsVisible;
        var art=(env as EnvironmentSpriteRenderer)?.NearbySprite(input.CurrentZone,input.CurrentZone.GetCell(px,py),planted);
        data.services = new [] {planted.BlueprintName, part.GrowthStage.ToString(),
            "visible|"+visible,"flat|"+renderer.FlatPixelModeActive,"owner|"+(owner==planted),
            "tile|"+(tile!=null)+"|"+(tile==null?"":tile.name),
            "yield|"+part.YieldBlueprint+"|"+part.YieldCount+"|"+part.SeedYieldBlueprint+"|"+part.SeedYieldCount,
            "moisture|"+part.MoistureTicks+"|stageUnits|"+part.TicksPerStage,
            art==null?"no foreground":"foreground|"+art.name+"|"+art.texture.name+"|"+art.rect };
    }
}
