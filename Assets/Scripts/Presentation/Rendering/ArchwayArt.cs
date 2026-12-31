using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // One point-sampled sheet for the installed masonry. Each tile region
    // starts at the original cell's foot. Course joints, stairs and the
    // arch opening meet in world pixels, even across a sprite boundary.
    internal sealed partial class ArchwayArt : IDisposable
    {
        internal const int Lift=18;
        // A 24-pixel tile starts at the front edge. Put the soles on the
        // horizontal surface, clear of its rounded lip. Objects and terrain
        // keep their own pivots. This offset never changes a logical cell.
        internal const int FootInset=8;
        // Only a disclosed, solid bank can mask a person on the low side.
        // Spans keep the road cutaway and their independent occupants.
        internal static bool BehindBank(Cell cell)
        {
            var plan=cell?.ParentZone?.UpperLayout;
            return plan!=null && cell.Level==WalkLevel.Ground &&
                !plan.TrySupport(cell.X,cell.Y,out _) && !plan.TryStair(cell.X,cell.Y,out _) &&
                plan.TrySupport(cell.X,cell.Y+1,out var next) && next==UpperSupport.Solid &&
                cell.ParentZone.GetCell(cell.X,cell.Y+1) is { IsVisible:true,Explored:true };
        }

        internal static int FootHeight(Cell cell)
        {
            if(cell==null) return 0;
            if(cell.Level==WalkLevel.Upper) return Lift+FootInset;
            var plan=cell.ParentZone?.UpperLayout;
            if(plan==null || !plan.TryStair(cell.X,cell.Y,out var top)) return 0;
            // Standing still on a stair means weight on a horizontal tread.
            // A side flight has half the rise plus room for the heels.
            if(top.y==cell.Y) return Lift/2+9;
            // The approach ends at the base of the cut, just short of the
            // bank. The lowest step no longer extends over this cell.
            return 20;
        }

        const int W=16,H=48,Columns=16,Stride=W*Columns;
        readonly Texture2D sheet;
        readonly int frameHeight;
        internal int SliceHeight => frameHeight;
        readonly List<Tile> tiles=new();
        internal readonly Dictionary<(int x,int y),Tile> Floor=new();
        // Only solid cells beside a recessed flight have a second face.
        // Keep the plain face for a neighboring staircase still hidden in fog.
        internal readonly Dictionary<(int x,int y),(int stairX,Tile tile)> Cuts=new();
        readonly Tile[] crates=new Tile[4];
        readonly Tile[] stores;
        readonly Tile Parcel;
        readonly Dictionary<Sprite,Tile> icons=new();

        internal ArchwayArt(Zone zone)
        {
            var layout=zone.UpperLayout;
            // Keep each vault anchored to the cell whose visibility owns it.
            // Only Ruin Field needs extra headroom above the regular tile.
            frameHeight=zone.HasPortico ? 76 : H;
            bool farm=zone.HasGrainBank || zone.HasGleanbank, crossing=zone.HasCauseway, peat=zone.HasPeatRim, copse=zone.HasCopseWalk, salt=zone.HasSaltShelf;
            if(zone.HasDunePass || zone.HasWaystation || zone.HasSkycup) LocateAwning(zone);
            bool forest=zone.HasSkycup && FormationSelector.ForStump(StumpBand.Summit,zone.ZoneID)==Formation.RimForest;
            bool buttress=zone.HasHeartwood && FormationSelector.ForStump(StumpBand.Slopes,zone.ZoneID)==Formation.ButtressRidge;
            bool wood=zone.HasHoneyBank || zone.HasKitchenWalk || zone.HasWicketMill || zone.HasGreenfold || farm || crossing || peat || copse || zone.HasMossreach || zone.HasSporewalk || zone.HasSpringwell || zone.HasHeadgate || zone.HasMeadowBank || zone.HasFallowBank || zone.HasRushPier || zone.HasWillowbank || zone.HasLoamyard;
            bool fen=(peat||copse) && Style==PlatformArtMode.Original && PeatWorksRelief.OpenFen(zone);
            var rack=(x:-1,y:-1);
            if(fen && peat)
                foreach(var support in layout.Supports)
                {
                    var pos=support.Key;
                    var grass=zone.GetCell(pos.x,pos.y).Objects;
                    if(grass.Count==0 || grass[0].GetIntProperty(Zone.DryingMat)!=8) continue;
                    rack=pos;
                    break;
                }
            int copseRamp=-1;
            if (fen && copse)
                foreach (var support in layout.Supports)
                {
                    var (cx,cy)=support.Key;
                    if (layout.TryStair(cx,cy,out var bottom) && bottom.y>cy)
                    {
                        copseRamp=cx;
                        break;
                    }
                }
            bool brick=zone.HasPortico || zone.HasWaystation;
            Desert=Style==PlatformArtMode.Original && (zone.HasDunePass || zone.HasFirebreak || salt || brick)
                && FlatPixelBeatingMaterialsCatalog.IsSupportedZone(zone);
            bool pale=salt || !wood && !brick && !zone.HasDunePass && !zone.HasFirebreak;
            Tile threshold=null;
            bool Front(int x,int y)=>layout.TryStair(x,y,out var foot) && foot.y>y;
            bool CanCut(int x,int y)=>layout.TrySupport(x,y,out var support) && support==UpperSupport.Solid &&
                !layout.TryStair(x,y,out _) && !layout.TrySupport(x,y+1,out _) && Front(x-1,y)!=Front(x+1,y);
            int cuts=0;
            foreach(var pair in layout.Supports) if(CanCut(pair.Key.x,pair.Key.y)) cuts++;
            int bridleFrames=zone.HasHoneyBank ? RillFrames : zone.HasKitchenWalk ? 8+FieldFrames : zone.HasStoneYard ? RoomFrames+LarkspurFrames+6 : 0;
            if(zone.HasWheelYard)bridleFrames+=3;
            var bank=FormationBank(zone);
            bool grove=bank!=Bank.None && Style==PlatformArtMode.Original;
            bool lip=Desert && (salt || zone.HasDunePass || zone.HasFirebreak);
            int cutRock=salt ? 1 : zone.HasFirebreak ? 2 : 0;
            int rows=((grove || lip ? 2 : 0)+bridleFrames+(zone.HasRillway ? RillFrames : 0)+(zone.HasLarkspur ? LarkspurFrames+RoomFrames : 0)+(zone.HasThornstep ? 8+(zone.HasFallowBank ? FieldFrames : 0) : 0)+(zone.HasWaypost ? RoomFrames+(zone.HasWicketMill ? 1 : 8) : 0)+(zone.HasFarmstead ? RoomFrames+(zone.HasBakehouse ? 4 : 6) : 0)+cuts+layout.Count+layout.StairCount+crates.Length+1+(zone.HasSupplyYard ? 8 : zone.HasRimBank ? BedFrames : zone.HasWaystation ? StationFrames : zone.HasDunePass || zone.HasFirebreak ? DuneFrames : zone.HasProducePorch ? RoomFrames : zone.HasSkycup ? RoomFrames : zone.HasPortico ? 1 : farm ? FieldFrames+(zone.HasGleanbank ? 4 : 0) : zone.HasWillowbank ? RiverFrames : zone.HasMeadowBank || zone.HasFallowBank ? BellFrames : zone.HasHeadgate ? 4 : zone.HasLoamyard ? LoamFrames+2 : peat || zone.HasSpringwell ? 2 : copse ? 2 : salt ? SaltFrames : 0)+Columns-1)/Columns;
            sheet=new Texture2D(Stride,rows*frameHeight,TextureFormat.RGBA32,false)
            {
                name=zone.HasWheelYard ? "Wheelwright" : zone.HasHoneyBank ? "Honey bank" : zone.HasKitchenWalk ? "Kitchen walk" : zone.HasStoneYard ? "Drovers’ yard" : zone.HasRillway ? (zone.HasRushPier ? "Wickrush pier" : "Hive walk") : zone.HasLarkspur ? (zone.HasLampWalk ? "Lamp walk" : "Herb walk") : zone.HasWaypost ? (zone.HasWicketMill ? "Joinery crossing" : "Old Road aid post") : zone.HasProducePorch ? "West-bank produce porch" : zone.HasSupplyYard ? "Cinderhold supply yard" : zone.HasWayside ? "Pilgrimage Rim" : zone.HasSuncut ? "Dry Rim terrace" : zone.HasGreenfold ? "Green Rim growing bank" : zone.HasSkycup ? "Summit quartzite" : zone.HasHeartwood ? "Stump fossil wood" : zone.HasWillowbank ? "River Meadow banks" : zone.HasFallowBank ? "Fallow banks" : zone.HasMeadowBank ? "Flower Meadow banks" : zone.HasHeadgate ? "Hedgerow packing banks" : zone.HasLoamyard ? "Rot Choir compost beds" : zone.HasSpringwell ? "Spring Grove root bank" : zone.HasSporewalk ? "Fruiting Wall shelf" : zone.HasMossreach ? "Tendril Fen speaking bank" : zone.HasStrandline ? "Brine Lens high water mark" : zone.HasFirebreak ? "Wind Barrens ironstone" : zone.HasWaystation ? "Caravan Road courts" : zone.HasDunePass ? "Windward dune" : zone.HasPortico ? "Ruin Field sandstone" : salt ? "Pale salt outcrops" : copse ? "Drowned copse" : peat ? "Sodden peat rim" : farm ? "Spread grain bank" : crossing ? "Sodden trestles" : "Old Road limestone", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            var pixels=new Color32[Stride*rows*frameHeight];
            var materials=grove ? LoadTilesetPixels("living-banks") : null;
            var surfaces=materials!=null ? GroveSurface.Map(zone,bank) : null;
            bool planted=zone.HasHoneyBank && TryHoneyBank(layout);
            int first=Zone.Width;
            if(farm) foreach(var pair in layout.Supports) first=Math.Min(first,pair.Key.x);
            foreach (var entry in layout.Supports)
            {
                var (x,y)=entry.Key;
                if (planted)
                {
                    if (layout.TryStair(x,y,out var landing) && landing.y>y)
                    {
                        new Painter(pixels,tiles.Count,frameHeight).Threshold();
                        Floor.Add(landing,Frame());
                    }
                    continue;
                }
                var surface=new Painter(pixels,tiles.Count,frameHeight);
                int style=entry.Value==UpperSupport.Span && (zone.HasHeadgate || zone.HasFarmstead || zone.HasThornstep || zone.HasLarkspur) ? 3
                    : zone.HasFarmstead ? zone.FarmsteadKind : zone.HasGleanbank ? 4 : 0;
                var atlas=zone.HasBridleway || zone.HasRillway || zone.HasLarkspur || zone.HasThornstep || zone.HasWaypost || style!=0 || zone.HasProducePorch || zone.HasSupplyYard ? null : LoadTilesetPixels(TilesetKey(zone,x,y,entry.Value));
                bool fromTileset=atlas!=null && surface.TryPaintSupportFromTileset(atlas,layout,x,y);
                if((zone.HasRillway || zone.HasHoneyBank || zone.HasKitchenWalk) && entry.Value==UpperSupport.Span)surface.RillBoards(layout,x,y);
                else if(zone.HasRushPier)surface.DrawWillowBank(layout,x,y);
                else if(zone.HasWicketMill)
                {
                    if(entry.Value==UpperSupport.Span) surface.DrawHolloway(layout,x,y,3);
                    else surface.DrawHeadgate(layout,x,y,true);
                }
                else if(zone.HasKitchenWalk || zone.HasHoneyBank)surface.DrawHeadgate(layout,x,y,false,zone.HasHoneyBank);
                else if(zone.HasWaypost || zone.HasStoneYard)surface.WaypostPaving(layout,x,y,entry.Value==UpperSupport.Span);
                else if(style!=0) surface.DrawHolloway(layout,x,y,style);
                else if (fromTileset)
                {
                    if (fen && entry.Value==UpperSupport.Solid)
                        surface.MossShelf(layout,x,y,copse,rack);
                    if (materials!=null && entry.Value==UpperSupport.Solid)
                        surface.DressBank(materials,bank,surfaces[(x,y)],layout,x,y);
                    if (peat)
                    {
                        var grass=zone.GetCell(x,y).Objects;
                        int mat=grass.Count>0 ? grass[0].GetIntProperty(Zone.DryingMat) : 0;
                        if (mat>0)
                        {
                            if (fen) surface.DryingPlace(mat);
                            else surface.DryingReeds(mat);
                        }
                    }
                }
                else if(zone.HasMossreach && entry.Value==UpperSupport.Span) surface.CopseBoards(layout,x,y);
                else if(zone.HasMossreach) surface.DrawMossreach(layout,x,y);
                else if(zone.HasSporewalk) surface.DrawSporewalk(layout,x,y);
                else if(zone.HasProducePorch) surface.ProduceCourt(layout,x,y);
                else if(zone.HasSupplyYard) surface.DrawSupplyDeck(layout,x,y);
                else if(zone.HasSpringwell) surface.DrawSpringwell(layout,x,y);
                else if(zone.HasWayside) surface.DrawWayside(layout,x,y);
                else if(zone.HasGreenfold) surface.DrawGreenfold(layout,x,y);
                else if(zone.HasSuncut) surface.DrawSuncut(layout,x,y);
                else if(zone.HasSkycup) surface.DrawSkycup(layout,x,y,forest);
                else if(zone.HasHeartwood) surface.DrawHeartwood(layout,x,y,zone.WasWoodDeposit(x,y),buttress);
                else if(zone.HasSprayfall) surface.DrawGorgeRock(layout,x,y,entry.Value==UpperSupport.Span);
                else if(zone.HasWillowbank) surface.DrawWillowBank(layout,x,y);
                else if(zone.HasLampWalk || zone.HasThornstep && zone.HasFallowBank)
                {
                    bool head=layout.TrySupport(x,y-1,out _);
                    bool tail=layout.TrySupport(x,y+1,out _);
                    surface.DrawStubble(layout,x,y,!head && tail ? 2 : 0);
                }
                else if(zone.HasFallowBank) surface.DrawStubble(layout,x,y,zone.GetCell(x,y).Objects[0].GetIntProperty(SpreadFallowBuilder.SoilKey));
                else if(zone.HasMeadowBank) surface.DrawBellflower(layout,x,y,zone.LilacBank(x,y));
                else if(zone.HasHeadgate) surface.DrawHeadgate(layout,x,y,zone.IsPackingYard(x,y));
                else if(zone.HasLoamyard) surface.DrawLoam(layout,x,y);
                else if(zone.HasFirebreak) surface.DrawIronstone(layout,x,y);
                else if(zone.HasWaystation) surface.DrawWaystation(layout,x,y,zone.IsWaterCourt);
                else if(zone.HasDunePass) surface.DrawDune(layout,x,y);
                else if(zone.HasPortico) surface.DrawPortico(zone,x,y);
                else if(salt) surface.SaltShelf(layout,x,y,zone.WasSaltDeposit(x,y),zone.HasStrandline);
                else if(copse)
                {
                    if(zone.IsCopseKnoll(x,y)) surface.DrawPeatRim(layout,x,y,true);
                    else surface.CopseBoards(layout,x,y,copseRamp);
                }
                else if(peat)
                {
                    surface.DrawPeatRim(layout,x,y);
                    var grass=zone.GetCell(x,y).Objects;
                    int mat=grass.Count>0 ? grass[0].GetIntProperty(Zone.DryingMat) : 0;
                    if (mat>0) surface.DryingReeds(mat);
                }
                else if(farm) surface.DrawBank(layout,x,y,first);
                else if(crossing) surface.DrawTrestle(layout,x,y);
                else surface.Draw(layout,x,y,entry.Value==UpperSupport.Span);
                bool stair=layout.TryStair(x,y,out var foot);
                if(Desert && entry.Value==UpperSupport.Solid)
                    surface.DesertFloor(zone,x,y);
                if((lip || !fromTileset) && stair && foot.y>y)
                    surface.FrontSteps(wood,brick,pale,0,CanCut(x-1,y),CanCut(x+1,y),lip ? cutRock : -1);
                Floor.Add((x,y),Frame());
                if(CanCut(x,y))
                {
                    int side=Front(x-1,y) ? 1 : -1;
                    var cut=new Painter(pixels,tiles.Count,frameHeight);
                    cut.CopyFace(surface);
                    if (lip || !fromTileset || !cut.TryPaintCutCheekFromTileset(atlas,side))
                        cut.FrontSteps(wood,brick,pale,side,true,true,lip ? cutRock : -1);
                    else if (fen) cut.BogCheek(side);
                    Cuts.Add((x,y),(x-side,Frame()));
                }
                if(stair && foot.y>y)
                {
                    if(!threshold)
                    {
                        new Painter(pixels,tiles.Count,frameHeight).Threshold();
                        threshold=Frame();
                    }
                    Floor.Add(foot,threshold);
                }
                else if(stair)
                {
                    var steps=new Painter(pixels,tiles.Count,frameHeight);
                    if(lip && foot.y==y) steps.CutFlight(foot.x<x,false,cutRock);
                    else if(fen && foot.y==y) steps.FenFlight(foot.x<x);
                    else if(fromTileset && foot.y==y && steps.TryPaintSideStairFromTileset(atlas,foot.x<x)) { }
                    else if(zone.HasHoneyBank || zone.HasKitchenWalk || zone.HasWicketMill) steps.TimberFlight(foot.x<x);
                    else if(zone.HasStoneYard || zone.HasWaypost || zone.HasProducePorch || zone.HasWayside) steps.WaysideSteps(foot.x<x);
                    else if(zone.HasDunePass || zone.HasFirebreak) steps.DuneSteps(foot.y==y,foot.x<x);
                    else if(zone.HasPortico || zone.HasWaystation) steps.PorticoSteps(foot.y==y,foot.x<x);
                    else if(salt || zone.HasSuncut || zone.HasSprayfall || zone.HasHeartwood || zone.HasSkycup) steps.SaltSteps(foot.y==y,foot.x<x);
                    else if((zone.HasGreenfold || peat || copse || zone.HasMossreach || zone.HasSporewalk || zone.HasSpringwell || zone.HasHeadgate || zone.HasMeadowBank || zone.HasFallowBank || zone.HasRushPier || zone.HasWillowbank || zone.HasLoamyard) && foot.y==y) steps.TimberFlight(foot.x<x);
                    else if(zone.HasGreenfold || farm || peat || copse || zone.HasMossreach || zone.HasSporewalk || zone.HasSpringwell || zone.HasHeadgate || zone.HasMeadowBank || zone.HasFallowBank || zone.HasRushPier || zone.HasWillowbank || zone.HasLoamyard) steps.FieldSteps(foot.y==y);
                    else if(crossing) steps.FenFlight(foot.x<x);
                    else steps.Steps();
                    Floor.Add(foot,Frame());
                }
            }
            if(lip)
            {
                new Painter(pixels,tiles.Count,frameHeight).CutFlight(true,true,cutRock);
                WestHead=Frame();
                new Painter(pixels,tiles.Count,frameHeight).CutFlight(false,true,cutRock);
                EastHead=Frame();
            }
            else if (grove && LoadTilesetPixels("upper-grovelands-moss") is { } moss)
            {
                new Painter(pixels,tiles.Count,frameHeight).StairHead(moss,true);
                WestHead=Frame();
                new Painter(pixels,tiles.Count,frameHeight).StairHead(moss,false);
                EastHead=Frame();
            }
            for (int damage=0;damage<crates.Length;damage++)
            {
                new Painter(pixels,tiles.Count,frameHeight).Box(damage);
                crates[damage]=Frame();
            }
            new Painter(pixels,tiles.Count,frameHeight).Bundle();
            Parcel=Frame();
            if(zone.HasPortico)
            {
                new Painter(pixels,tiles.Count,frameHeight).TravelRation();
                ration=Frame();
            }
            if(zone.HasRimBank)
            {
                beds=new Tile[BedFrames];
                for(int i=0;i<beds.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).GrowingBed(i);
                    beds[i]=Frame();
                }
            }
            if(farm || zone.HasKitchenWalk || zone.HasThornstep && zone.HasFallowBank)
            {
                crops=new Tile[FieldFrames];
                for(int i=0;i<crops.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).Grain(i);
                    crops[i]=Frame();
                }
            }
            if (zone.HasLoamyard)
            {
                loam=new Tile[LoamFrames];
                for(int i=0;i<loam.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).Compost(i);
                    loam[i]=Frame();
                }
            }
            if(zone.HasMeadowBank || zone.HasFallowBank || zone.HasWillowbank)
            {
                meadowIcons=new Tile[zone.HasWillowbank ? RiverFrames : BellFrames];
                for(int i=0;i<meadowIcons.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).MeadowIcon(i);
                    meadowIcons[i]=Frame();
                }
            }
            if(zone.HasHeadgate || zone.HasGleanbank)
            {
                new Painter(pixels,tiles.Count,frameHeight).Axe();
                workingAxe=Frame();
                new Painter(pixels,tiles.Count,frameHeight).Hessian(true);
                loadedSack=Frame();
                new Painter(pixels,tiles.Count,frameHeight).Hessian(false);
                emptySack=Frame();
                new Painter(pixels,tiles.Count,frameHeight).BerryBriar();
                briar=Frame();
            }
            if(zone.HasRillway || zone.HasHoneyBank)
            {
                rill=new Tile[RillFrames];
                for(int i=0;i<rill.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).RillStock(i);
                    rill[i]=Frame();
                }
            }
            if(zone.HasWheelYard)
            {
                wheelBin=new Tile[3];
                for(int i=0;i<wheelBin.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).WheelBin(i);
                    wheelBin[i]=Frame();
                }
            }
            if(zone.HasLarkspur || zone.HasStoneYard)
            {
                supplies=new Tile[LarkspurFrames];
                for(int i=0;i<supplies.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).LarkspurStock(i);
                    supplies[i]=Frame();
                }
            }
            if(zone.HasSupplyYard)
            {
                stores=new Tile[6];
                for(int i=0;i<stores.Length;i++)
                {
                    new Painter(pixels,tiles.Count,frameHeight).ReceivingStock(i/2,(i&1)!=0);
                    stores[i]=Frame();
                }
                new Painter(pixels,tiles.Count,frameHeight).Hessian(true);
                loadedSack=Frame();
                new Painter(pixels,tiles.Count,frameHeight).Hessian(false);
                emptySack=Frame();
            }
            else if (peat || zone.HasSpringwell || zone.HasLoamyard)
            {
                rushBaskets=new Tile[2];
                for(int i=0;i<2;i++)
                {
                    var carrier=new Painter(pixels,tiles.Count,frameHeight);
                    carrier.RushBasket(i==1);
                    if (fen && peat) carrier.MatBasket(i==1);
                    rushBaskets[i]=Frame();
                }
            }
            if(copse)
            {
                new Painter(pixels,tiles.Count,frameHeight).Salvage();
                splitWood=Frame();
                new Painter(pixels,tiles.Count,frameHeight).Axe();
                workingAxe=Frame();
            }
            if(salt)
            {
                saltWork=new Tile[SaltFrames];
                for(int i=0;i<saltWork.Length;i++)
                {
                    var stock=new Painter(pixels,tiles.Count,frameHeight);
                    if(Desert && i==0) stock.FacetedVein();
                    else stock.SaltGoods(i);
                    saltWork[i]=Frame();
                }
            }
            if(zone.HasWaystation) MakeStationTiles(pixels,zone);
            else if(zone.HasBuildingBlocks) MakeBuildingTiles(pixels);
            if(zone.HasWicketMill)
            {
                new Painter(pixels,tiles.Count,frameHeight).Salvage();
                splitWood=Frame();
            }
            if(zone.HasBridleway && !zone.HasHoneyBank || zone.HasThornstep || zone.HasFarmstead || zone.HasWaypost && !zone.HasWicketMill)
            {
                if(zone.HasBakehouse) kitchen=new FlatPixelEastKitchenCatalog();
                else
                {
                    skins=new Tile[2];
                    loads=new Tile[2];
                    for(int i=0;i<2;i++)
                    {
                        new Painter(pixels,tiles.Count,frameHeight).RoadSkin(i!=0);
                        skins[i]=Frame();
                        new Painter(pixels,tiles.Count,frameHeight).FreightBasket(i!=0);
                        loads[i]=Frame();
                    }
                }
                garden=new Tile[zone.HasKitchenWalk || zone.HasBakehouse || zone.HasWaypost || zone.HasThornstep ? 4 : 2];
                for(int i=0;i<garden.Length;i++)
                {
                    var painter=new Painter(pixels,tiles.Count,frameHeight);
                    if(i<2) painter.YardWell(i==1);
                    else painter.OrchardBush(i==3);
                    garden[i]=Frame();
                }
            }
            if(zone.HasDunePass || zone.HasFirebreak) MakeDuneTiles(pixels,layout);
            if (Style!=PlatformArtMode.Original && !zone.HasHoneyBank) BuildPlatformPreview(zone, pixels);
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
        }

        Tile Frame()
        {
            int i=tiles.Count;
            var sprite=Sprite.Create(sheet,new Rect(i%Columns*W,i/Columns*frameHeight,W,frameHeight),
                new Vector2(.5f,12f/frameHeight),16,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.HideAndDontSave;
            Tile tile=Make(sprite);
            tiles.Add(tile);
            return tile;
        }

        static Tile Make(Sprite sprite)
        {
            var t=ScriptableObject.CreateInstance<Tile>();
            t.sprite=sprite;
            t.flags=TileFlags.None;
            t.hideFlags=HideFlags.HideAndDontSave;
            t.colliderType=Tile.ColliderType.None;
            return t;
        }

        FlatPixelEastKitchenCatalog kitchen;
        Tile[] garden;
        internal Tile Item(Entity e)
        {
            if(wheelBin!=null && e.GetIntProperty(Zone.WheelBin)==1 && e.GetPart<ContainerPart>() is { } bin)
            {
                if(bin.Contents.Count==0)return wheelBin[0];
                foreach(var piece in bin.Contents)if(piece.BlueprintName=="SalvagedTimber")return wheelBin[1];
                return wheelBin[2];
            }
            if(honey?.Resolve(e) is Tile goods)return goods;
            if(rill!=null && RillItem(e) is Tile cargo)return cargo;
            if(supplies!=null && LarkspurItem(e) is Tile supply)return supply;
            if(garden!=null)
            {
                if(e.GetPart<WellPart>() is WellPart well) return garden[well.HasWater ? 0 : 1];
                if(garden.Length==4 && e.BlueprintName=="BerryBush") return garden[e.GetPart<HarvestablePart>()?.Harvested==true ? 3 : 2];
                if(kitchen!=null && kitchen.TryResolve(e,out var tile)) return tile;
            }
            if(beds!=null && (e.BlueprintName=="OverwritGround" || e.HasPart<CropPart>()))return GreenfoldItem(e);
            if(meadowIcons!=null && MeadowItem(e) is Tile meadow) return meadow;
            if(briar && e.BlueprintName=="BerryBush") return briar;
            if(stores!=null && e.GetPart<ContainerPart>() is { } stock)
            {
                int index=e.BlueprintName switch { "WeaponRack"=>0, "WoodenBarrel"=>2, "AlchemyShelf"=>4, _=>-1 };
                if(index>=0) return stores[index+(stock.Contents.Count>0 ? 1 : 0)];
            }
            if(loadedSack && e.BlueprintName=="Sack")
                return e.GetPart<ContainerPart>()?.Contents.Count>0 ? loadedSack : emptySack;
            if(loam!=null && e.BlueprintName is "CompostRow" or "CompostCache")
                return BedTile(e);
            if(saltWork!=null)
            {
                if(e.BlueprintName=="PaleSaltVein") return saltWork[0];
                if(e.BlueprintName=="PaleSalt") return saltWork[1];
                if(e.BlueprintName=="Rubble")
                {
                    var trace=(BeatingTrace)e.GetIntProperty(BeatingPassageBuilder.Trace);
                    if(trace==BeatingTrace.SortingBed) return saltWork[2];
                    if(trace==BeatingTrace.Jar) return saltWork[3];
                }
                if(e.BlueprintName=="SaltCrust") return saltWork[4];
            }
            if(skins!=null && e.BlueprintName=="Waterskin")
                return skins[e.GetPart<WaterskinPart>()?.Charges>0 ? 1 : 0];
            if(loads!=null && e.BlueprintName=="WovenBasket")
                return loads[e.GetPart<ContainerPart>()?.Contents.Count>0 ? 1 : 0];
            if(ribs && e.BlueprintName=="Bones") return ribs;
            if(ration && e.BlueprintName=="DriedMeat") return ration;
            if(workingAxe && e.BlueprintName=="Hatchet") return workingAxe;
            if(splitWood && e.BlueprintName=="SalvagedTimber") return splitWood;
            if(crops!=null && e.BlueprintName is "CropRow" or "RipeCropRow")
            {
                var cell=e.SpatialZone?.GetEntityCell(e);
                int state=e.GetPart<FieldHarvestPart>() is FieldHarvestPart field ? (field.Harvested ? 2 : 1) : 0;
                return crops[state*2+((cell?.X ?? 0)&1)];
            }
            if (rushBaskets!=null && e.BlueprintName=="WovenBasket")
                return rushBaskets[e.GetPart<ContainerPart>()?.Contents.Count>0 ? 1 : 0];
            if (e.BlueprintName=="Crate")
            {
                var wood=e.GetPart<DestructiblePart>();
                return crates[wood==null ? 0 : DestructionSystem.CrateDamage(wood.HP,wood.MaxHP)];
            }
            return Icon(InventoryItemIcons.For(e));
        }

        internal Tile Icon(Sprite icon)
        {
            if (!icon) return Parcel;
            if (!icons.TryGetValue(icon,out var tile)) icons.Add(icon,tile=Make(icon));
            return tile;
        }

        public void Dispose()
        {
            kitchen?.Dispose();
            honey?.Dispose();
            static void Drop(Object o)
            {
                if (!o) return;
                if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
            }
            foreach (var t in tiles) { Drop(t.sprite); Drop(t); }
            foreach (var t in icons.Values) Drop(t);
            Drop(sheet);
            Drop(previewSheet);
        }

        readonly partial struct Painter
        {
            readonly Color32[] pixels;
            readonly int start,height;
            const int Joint=0x54452f, Deep=0x3c3525, Clay=0x976d48, Face=0xb28b5f,
                Buff=0xd3b685, Bone=0xefd399, Gold=0xf8e5af, Moss=0x72723a;
            internal Painter(Color32[] data,int slot,int frameHeight)
            {
                pixels=data;
                height=frameHeight;
                start=(slot/Columns)*height*Stride+slot%Columns*W;
            }

            void Dot(int x,int y,int c,byte alpha=255)
            {
                if ((uint)x>=W || (uint)y>=height) return;
                pixels[start+Stride*y+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,alpha);
            }
            void Fill(int x,int y,int w,int h,int c,byte opacity=255)
            {
                for(int j=0;j<h;j++) for(int i=0;i<w;i++) Dot(x+i,y+j,c,opacity);
            }

            // Offset joints between each pair of courses. Light is high left.
            void Course(int y,int height,int phase,bool cap)
            {
                Fill(0,y,16,height,cap ? Buff : Face);
                Fill(0,y,16,1,cap ? Clay : Joint);
                for(int x=0;x<16;x++)
                {
                    int f=(x+phase)&7;
                    if (f==0) Fill(x,y+1,1,height-1,cap ? Clay : 0x795438);
                    else
                    {
                        if (f==1) Fill(x,y+1,1,height-1,cap ? Bone : Buff);
                        Dot(x,y+height-1,cap ? Gold : Buff);
                        if (f==7 || f==2 && (phase&1)==0) Dot(x,y+1,cap ? Face : Clay);
                    }
                }
            }

            void Arch(int index,int width)
            {
                // The center stones rise above the road and taper back into
                // the two abutments. The shade follows the concave soffit.
                for(int x=0;x<16;x++)
                {
                    int u=index*16+x, d=Math.Min(u,width-1-u);
                    float f=(u+.5f)*2/width-1;
                    int curve=(int)Math.Round(15*Math.Sqrt(Math.Max(0,1-f*f)));
                    Fill(x,0,1,curve,0x1c1721,112);
                    Fill(x,curve,1,Lift-curve,Deep);
                    Fill(x,curve+2,1,Lift-curve,Face);
                    if (d%6==1) Fill(x,curve+2,1,Lift-curve,Joint);
                    else Dot(x,curve+2,Buff);
                    if (Math.Abs(u-width/2)<3)
                    {
                        Fill(x,curve,1,6,Joint);
                        if (Math.Abs(u-width/2)<2) Fill(x,curve+1,1,5,Bone);
                    }
                }
                Course(Lift+1,4,3,true);
            }

            internal void Draw(UpperLevelLayout plan,int x,int y,bool arch)
            {
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool landing=plan.TryStair(x,y,out _);
                int seed=x*61+y*177;
                if (arch) Fill(0,0,16,Lift,0x161829,95);
                if (front && !arch)
                {
                    Fill(0,0,16,2,Deep);
                    Course(1,5,x&1,false);
                    Course(6,5,4+(x&1),false);
                    Course(11,5,x&1,false);
                    Course(16,4,0,true);
                    for(int i=0;i<4;i++) Dot((seed+i*5)&15,1+(i%2),Moss);
                    if (west) Fill(0,0,1,Lift,Joint);
                    if (east) Fill(15,0,1,Lift,Joint);
                }
                // Worn honey limestone. A darker edge and occasional chipped
                // corner distinguish the small paving from the retaining face.
                for(int j=0;j<24;j++) for(int i=0;i<16;i++)
                {
                    int k=seed+i*21+j*31;
                    int u=(i+((j/6)%2)*4)&7,v=j%6;
                    int flag=((seed+i-u+5*(j-v))>>2)%7;
                    int c=flag==2 ? 0xcb9e73 : flag==0 ? 0xb68662 : 0xc5956b;
                    if(v==0 || u==0)c=0x9f7253;
                    else if(v==5 || u==1)c=0xd3aa7f;
                    if (k%61==0 || v==5 && (u==7 || u==1)) c=0xb68765;
                    if (k%103==1) c=0xe1bc88;
                    Dot(i,Lift+j,c);
                }
                // The east court has an inset strip of worn turf. The
                // loading court opposite keeps a clear stone work surface.
                if (!arch)
                {
                    int first=x;
                    while(plan.TrySupport(first-1,y,out var kind) && kind==UpperSupport.Solid) first--;
                    bool garden=false;
                    for(int row=y-1;row<=y+1;row++)
                        if(plan.TrySupport(first-1,row,out var join) && join==UpperSupport.Span) garden=true;
                    int section=x-first;
                    if (garden && (back || front && section==0) || !garden && back && section==4)
                    {
                        int startX=section==0 ? 3:0, endX=section==4 ? 13:16;
                        for(int j=front?6:2;j<=(front?23:19);j++)
                        for(int i=startX;i<endX;i++)
                        {
                            int k=i*47+j*53+seed;
                            if ((!front && j<4 || front && j>20) && k%5<2) continue;
                            int col=k%13==0 ? 0x9aaf46 : k%7==0 ? 0x657537 : 0x798c38;
                            if (k%67==0) col=0xe6cc6c;
                            Dot(i,Lift+j,col);
                        }
                    }
                    // A low wooden rail along the planted lip.
                    if (garden && back)
                    {
                        Fill(0,Lift+15,16,3,Joint); Fill(0,Lift+17,16,1,0xc08a4e);
                        Fill(0,Lift+10,16,2,Joint); Fill(0,Lift+11,16,1,0xa86a39);
                        for(int i=4;i<16;i+=8)
                        {
                            Fill(i,Lift+8,4,12,Deep);
                            Fill(i+1,Lift+9,2,10,0xa0693c);
                            Fill(i+1,Lift+18,2,2,0xe4b37a);
                        }
                    }
                }
                if (back)
                {
                    Fill(0,38,16,9,Deep);
                    Course(39,4,4,false);
                    Course(43,4,0,true);
                    Fill(0,37,16,2,0x714328,135);
                }
                if (front && arch)
                {
                    int first=x,last=x;
                    while(plan.TrySupport(first-1,y,out var a) && a==UpperSupport.Span) first--;
                    while(plan.TrySupport(last+1,y,out var b) && b==UpperSupport.Span) last++;
                    Arch(x-first,(last-first+1)*16);
                }
                else if (front && !landing) Course(Lift,5,0,true);
                if(west || east)
                {
                    int edge=west?0:13;
                    Fill(edge,Lift,3,back?29:24,Joint);
                    for(int j=0;j<(back?28:23);j++)
                    {
                        Dot(edge+1,Lift+j,j%7==0 ? Clay : Bone);
                        Dot(edge+2,Lift+j,j%7==0 ? Joint : Buff);
                    }
                    int b=west?3:10;
                    for(int i=0;i<16;i++)
                    {
                        int t=(seed+7*i)%17;
                        Dot(b+i%3,Lift+3+t,Moss);
                        if (i%3==0) Dot(b+i%3,Lift+4+t,0x99a343);
                    }
                }
                if (landing)
                {
                    for (int j=0;j<Lift;j+=6)
                    {
                        Fill(0,j,16,1,Joint); Fill(0,j+1,16,2,Clay);
                        Fill(0,j+3,16,2,Buff); Fill(0,j+5,16,1,Gold);
                    }
                    Fill(0,Lift,16,1,Gold);
                }
                // Set each outer return back by half a block. Keep a continuous
                // pale coping and staggered stone courses along the bevel.
                if (!arch && (west || east) && (front || back))
                for(int i=0;i<8;i++)
                {
                    int col=west?i:15-i, rise=i==0?8:i<2?6:i<4?4:i<6?2:1;
                    if (back)
                    {
                        Fill(col,47-rise,1,rise,0,0);
                        Fill(col,42-rise,1,5,Joint);
                        Fill(col,43-rise,1,3,i%4==0 ? Face:Bone);
                        Dot(col,45-rise,Gold);
                        continue;
                    }
                    Fill(col,0,1,rise,0,0);
                    Fill(col,rise,1,2,Deep);
                    for(int j=2;j<Lift;j++)
                    {
                        int course=j%5;
                        int stone=course==1 || ((i+4*(j/5))&7)==0 ? Joint :
                            course==0 ? Buff : west?Face:Clay;
                        Dot(col,j+rise,stone);
                    }
                    Fill(col,Lift+rise,1,5,Joint);
                    Fill(col,Lift+rise+1,1,3,i%5==0 ? Face:Buff);
                    Dot(col,Lift+rise+4,Gold);
                }
                if (front && !arch && !landing)
                {
                    for (int side=0;side<2;side++)
                    {
                        int n=x+(side==0?-1:1);
                        if (!plan.TryStair(n,y,out _) &&
                            (!plan.TrySupport(n,y,out var support) || support!=UpperSupport.Span)) continue;
                        int corner=side==0 ? 0 : 11;
                        Fill(corner,0,5,Lift+5,Joint);
                        for(int j=1;j<Lift;j+=5)
                        {
                            Fill(corner+1,j,3,4,Buff); Fill(corner+1,j+3,3,1,Bone);
                        }
                        Fill(corner,Lift+2,5,4,Face); Fill(corner,Lift+5,5,2,Gold);
                    }
                }
            }

            internal void Steps()
            {
                Fill(0,0,16,40,Deep);
                for(int i=0;i<6;i++)
                {
                    int j=1+i*6;
                    Fill(1,j,14,2,Clay);
                    Fill(1,j+2,14,3,Buff);
                    Fill(1,j+4,14,1,Bone);
                    Dot(i%2==0 ? 5:11,j+3,Face);
                    for(int side=0;side<2;side++)
                    {
                        int x=side*14;
                        Fill(x,j,2,5,Face);
                        Fill(x,j+3,2,2,Gold);
                    }
                }
                Fill(1,37,14,2,Gold);
            }

            internal void Box(int damage)
            {
                Fill(0,0,16,4,Deep,125);
                Fill(1,2,14,15,0x341e1b);
                Fill(2,3,12,9,0x794126);
                for(int i=0;i<3;i++)
                {
                    Fill(3+4*i,3,2,9,0xa25a31);
                    Fill(2,12+i,12,1,i==2 ? 0xdc954e : 0xb7703b);
                }
                Fill(2,15,12,1,0xe5ad68);
                Fill(2,10,12,2,0xb37540);
                Fill(2,3,12,1,0xb37540);
                for(int i=0;i<8;i++) Fill(3+i,4+i*3/4,2,1,0xe09d56);
                for(int x=2;x<=12;x+=10)
                {
                    Fill(x,3,2,13,Joint);
                    Fill(x,4,1,7,0xc48143);
                    Dot(x,10,Bone);Dot(x,4,Buff);
                }
                if (damage==0) return;
                Fill(6,11,2,6,Deep); Fill(7,8,2,5,0x2f1c17);
                Dot(9,10,Bone); Dot(7,13,Bone); Dot(6,15,0x4a2817);
                if (damage==1) return;
                Fill(5,6,5,4,0x281b19); Fill(9,5,2,3,0x431e16);
                Fill(4,5,3,1,Buff); Dot(5,6,Clay); Dot(10,9,Bone);
                if (damage==2) return;
                Fill(4,8,3,9,0,0); Fill(7,12,2,5,0,0);
                Fill(3,6,2,3,0xd6a369); Fill(5,3,5,2,0x372119);
                Fill(9,9,3,1,0xd29a5c); Fill(10,10,1,4,Bone);
                Fill(11,1,4,2,Joint); Fill(12,2,2,1,Buff);
            }

            internal void Bundle()
            {
                Fill(3,0,10,3,Deep,128);Fill(3,2,10,6,Joint);Fill(5,8,6,2,Joint);
                Fill(4,3,8,4,Clay);Fill(5,6,6,2,Buff);Fill(7,3,2,6,Bone);
            }
        }
    }
}
