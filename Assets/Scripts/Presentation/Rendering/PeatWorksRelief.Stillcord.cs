using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;
using Scene = CavesOfOoo.Core.MorrowfastSceneRuntime;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // Contact shade follows submitted wall and canopy slices. Never
        // infer an unseen owner from a floor plan. Coordinates are map order.
        internal bool[] CourtShade { get; private set; }

        internal static bool IsStillcord(Zone zone)
        {
            if (zone?.ZoneID!=Scene.ZoneID || !FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return false;
            var map=WorldLocationContext.For(zone).WorldMap;
            var poi=map.GetPOI(Scene.WorldX,Scene.WorldY);
            return map.GetBiome(Scene.WorldX,Scene.WorldY)==BiomeType.Grovelands
                && poi.Faction=="Stillcord" && poi.Profile=="Morrowfast";
        }

        // Indices only. Never retain an owner or a visibility result between
        // paints. A moved or cleared object must release its whole footprint.
        private sealed class MarketPiece
        {
            internal readonly string Id;
            internal readonly int X,Y,Offset,Left,Top,Width;
            internal readonly List<int> Keys=new List<int>();
            internal MarketPiece(string id,int offset,int x,int y,int left,int top,int width)
            {
                Id=id; Offset=offset; X=x; Y=y; Left=left; Top=top; Width=width;
            }

            internal int Slice(int x,int y) => Offset+(y-Top)*Width+x-Left;
        }

        private static class Market
        {
            internal static readonly MarketPiece[] At=new MarketPiece[Zone.Width*Zone.Height];

            static Market()
            {
                Add("north-oath-arch",Art.CourtGate,38,1,5,2);
                Add("central-cistern",Art.CourtPool,39,10,4,5);
                Add("provisioners-stall",Art.CourtShop,45,10,4,5);
                Add("southern-food-stall",Art.CourtKitchen,44,17,4,5);
                Add("southwest-handcart",Art.CourtCart,35,16,2,4);
                Add("north-flower-planter",Art.CourtFlowers,43,3,3,2);
                Add("western-shop-planter",Art.CourtHerbs,29,13,2,2);
                Add("southwest-worktable",Art.CourtWork,33,20,2,2);
                Add("southern-bread-oven",Art.CourtBake,34,22,2,3);
                Add("inn-northern-barrel",Art.CourtVat,49,16,1,2);
                Add("inn-outdoor-stove",Art.CourtRange,49,21,2,1);
                Add("western-shop-crate",Art.CourtCrate,33,13,2,1);
            }

            private static void Add(string id,int offset,int left,int top,int width,int height)
            {
                var spec=MorrowfastSceneDefinition.Load()?.FindOwner(id);
                if(spec?.footprint==null) return;
                var piece=new MarketPiece(id,offset,spec.anchorX,spec.anchorY,left,top,width);
                void Register(int x,int y)
                {
                    if((uint)(x-left)>=width || (uint)(y-top)>=height) return;
                    int key=y*Zone.Width+x;
                    if(At[key]!=null)return;
                    At[key]=piece;
                    piece.Keys.Add(key);
                }
                Register(piece.X,piece.Y);
                foreach(var point in spec.footprint) Register(point.x,point.y);
                // The beam spans an open lane. The three middle cells have
                // no posts, collision or new action target.
                if(id=="north-oath-arch")for(int x=39;x<=41;x++) Register(x,1);
            }
        }

        internal static void MarketDependents(int key,HashSet<int> dirty)
        {
            if (Market.At[key] is { } p && key==p.Y*Zone.Width+p.X)
                foreach(int k in p.Keys) dirty.Add(k);
        }

        private static bool Installed(Zone zone, Entity owner, string id)
            => owner?.BlueprintName=="MorrowfastSceneProp" && PlainForm(owner,"*")
               && owner.GetPart<RenderPart>() is { ColorString:"&y", RenderLayer:3 } render
               && string.IsNullOrEmpty(render.BackgroundColor) && !owner.HasTag("Creature")
               && owner.GetPart<PhysicsPart>() is { InInventory:null, Equipped:null, Takeable:false } physics
               && physics.ParentEntity==owner && owner.GetPart<MorrowfastPropPart>()?.ParentEntity==owner
               && owner.GetPart<MorrowfastPropPart>().ComponentId==id
               && Scene.FindOwner(zone,id)==owner;

        private static int? Footprint(Zone zone,int x,int y,Entity owner)
        {
            if(x==22 && y==13 && owner?.BlueprintName=="TepuiStone"
                && FlatPixelSettlementGroundCatalog.MorrowfastRole(owner)!=Scene.WallName
                && zone.GetCell(22,14) is { IsVisible:true, Explored:true } bank)
            {
                var top=bank.GetTopVisibleObject();
                foreach(var post in bank.Occupants)
                    if(post.ID==WestBankProduceOrderPart.PostID &&
                        (top==post || top?.BlueprintName=="Player" || top?.HasTag("Creature")==true) &&
                        FlatPixelFallbackCatalog.CurrentOwner(zone,bank,post,out var render) &&
                        render.RenderLayer==7 && MarketSubject(zone,post,22,14)==Art.CourtPost)
                        return Art.CourtCrest;
            }
            var piece=Market.At[y*Zone.Width+x];
            if(piece==null) return null;
            // Check the real, visible structure even when a passerby stands
            // in the opening. Only that cell should give way to the actor.
            var cell=zone.GetCell(piece.X,piece.Y);
            if(cell is not { IsVisible:true, Explored:true }) return null;
            var anchor=Scene.FindOwner(zone,piece.Id);
            if(!FlatPixelFallbackCatalog.CurrentOwner(zone,cell,anchor,out _)
                || !Installed(zone,anchor,piece.Id)) return null;
            if(x==piece.X && y==piece.Y)
            {
                if(owner!=anchor) return null;
            }
            else
            {
                if(owner?.BlueprintName!="TepuiStone")return null;
                if(piece.Offset!=Art.CourtGate || x==38 || x==42)
                    if(Scene.BlockingOwner(zone.GetCell(x,y))!=anchor)return null;
            }
            if(piece.Offset==Art.CourtPool && y==12 && x is 40 or 41)
                return Art.CourtWake+4*(x-40);
            return piece.Slice(x,y);
        }

        private static int? MarketSubject(Zone zone,Entity owner,int x,int y)
        {
            if(owner==null || owner.BlueprintName=="TepuiStone")return null;
            if(owner.GetPart<PhysicsPart>() is not { InInventory:null, Equipped:null, Takeable:false } body
                || body.ParentEntity!=owner)return null;
            if(owner.BlueprintName=="Player" && PlainForm(owner,"@"))return Art.Traveler;
            if(owner.BlueprintName=="Signpost" && !body.Solid && PlainForm(owner,"I"))
            {
                if((x,y)==(22,14) && owner.ID==WestBankProduceOrderPart.PostID
                    && owner.GetPart<WestBankProduceOrderPart>()?.ParentEntity==owner) return Art.CourtPost;
                if((x,y)==(26,15) && owner.ID=="morrowfast-west-bridge-loading-point"
                    && owner.GetPart<MerchantPickupHandoffPart>()?.ParentEntity==owner) return Art.CourtPost+1;
            }
            int face=PeatWorksFigures.LocalBody(zone,owner);
            if(face!=0)return Art.Residents+face-PeatWorksFigures.Watch;
            if(owner.HasTag("Creature") && owner.HasPart<BrainPart>() && PlainForm(owner,"@"))
            {
                if(owner.BlueprintName=="GleanersPorter" && owner.ID==WestBankProduceCourierPart.CourierId
                    && owner.GetPart<WestBankProduceCourierPart>()?.ParentEntity==owner) return Art.CourtCourier;
            }
            if(owner.BlueprintName!="MorrowfastSceneProp" || owner.GetPart<MorrowfastPropPart>() is not { } prop
                || prop.ParentEntity!=owner || string.IsNullOrEmpty(prop.ComponentId))return null;
            var id=prop.ComponentId;
            var spec=MorrowfastSceneDefinition.Load().FindOwner(id);
            if(spec==null || x!=spec.anchorX || y!=spec.anchorY)return null;
            if(spec.kind=="door" && owner.GetPart<MorrowfastDoorPart>() is { } door
                && door.ParentEntity==owner && door.ComponentId==id && Scene.FindOwner(zone,id)==owner
                && Scene.IsDoorOpen(zone,id)==door.IsOpen && PlainForm(owner,door.IsOpen?"/":"+"))
                return Art.CourtShutter+(door.IsOpen?1:0);
            if(!Installed(zone,owner,id))return null;
            if(spec.kind=="roof")return Art.CourtMat+(Scene.IsRoofLifted(zone,id)?1:0);
            if(spec.kind=="building-shell")return Art.CourtMat;
            switch(spec.kind)
            {
                case "bed": return Art.CourtBed;
                case "stool": return Art.CourtSeat;
                case "table": return id=="guest-supper-table" || id=="kitchen-prep-table"
                    ? Art.CourtTable : Art.CourtDesk;
                case "bench": return Art.CourtRest;
                case "hearth": return Art.CourtHeater;
                case "workbench": return Art.CourtWinder;
                case "rope": case "salvage": return Art.CourtSkein;
                case "bookshelf": return Art.CourtBook;
            }
            if(spec.kind=="container" && owner.HasPart<ContainerPart>())
            {
                if(id.EndsWith("-bucket",System.StringComparison.Ordinal)) return Art.CourtPail;
                if(id=="inn-sideways-cask" || id=="southwest-sideways-barrel")return Art.CourtCask;
                if(id=="keeper-supply-chest")return Art.CourtChest;
                if(id.EndsWith("-barrel",System.StringComparison.Ordinal)) return Art.Tun;
                if(id.EndsWith("-crate",System.StringComparison.Ordinal)) return Art.PackingCase;
            }
            return null;
        }

        private void PaintStillcord(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var owner=flat.Owner;
            var terrain=SeenTerrain.Unknown;
            if(flat.NativeForeground && owner?.BlueprintName=="TepuiStone" &&
                FlatPixelSettlementGroundCatalog.MorrowfastRole(owner)==Scene.WallName && Frame(front,rooms,out int brick) && brick==8)
            {
                terrain=SeenTerrain.StoneWall;
                CourtShade[y*Zone.Width+x]=true;
                front=At(Art.MarketMasonry(x,y,Walls(zone,x,y)));
                // Some stock is mounted on the inn wall. Preserve the brick
                // behind it, including after that stock has been removed.
                if(Footprint(zone,x,y,owner) is int mounted)
                {
                    ground=front;
                    front=At(mounted);
                }
            }
            else if(flat.LocalGround)
            {
                bool turf=Frame(ground,groveGrass,out _);
                if(turf)
                {
                    ground=At(Art.CourtGrass(x,y));
                    terrain=SeenTerrain.Grass;
                }
                else if(Frame(ground,rooms,out int slab) && slab>=4 && slab<8)
                {
                    ground=At(Art.MarketFloor(x,y));
                    terrain=SeenTerrain.StoneFloor;
                }
                else if(Frame(ground,marketWater,out _))
                {
                    terrain=SeenTerrain.Canal;
                    // The existing river catalog has already checked the
                    // current support, exposed banks and competing hazards.
                    if(Frame(detail,travel,out int mask) && mask<16)
                    {
                        detail=At(Art.MarketBoard(x,y,mask));
                        terrain=SeenTerrain.Duckboard;
                        if(owner?.GetPart<MorrowfastPropPart>()?.ComponentId=="western-footbridge"
                            && Installed(zone,owner,"western-footbridge")) front=null;
                    }
                }
                int? figure=terrain is SeenTerrain.Grass or SeenTerrain.StoneFloor ? Footprint(zone,x,y,owner) : null;
                if(figure==null && front)figure=MarketSubject(zone,owner,x,y);
                if(figure.HasValue)
                {
                    front=At(figure.Value);
                    int id=figure.Value;
                    if(id>=Art.CourtPool && id<Art.CourtCrate || id>=Art.CourtBake && id<Art.CourtVat
                        || id>=Art.CourtWake && id<Art.CourtFlowers || id==Art.CourtShutter)
                        CourtShade[y*Zone.Width+x]=true;
                }
            }
            else if(front && owner?.BlueprintName=="MorrowfastSceneProp")
            {
                // A barrel or crate can cover the wall itself. Here the
                // original presenter supplies no separate floor under it.
                var figure=Footprint(zone,x,y,owner) ?? MarketSubject(zone,owner,x,y);
                if(figure.HasValue)
                {
                    foreach(var item in zone.GetCell(x,y).Occupants)
                    {
                        if(FlatPixelSettlementGroundCatalog.MorrowfastRole(item)!=Scene.WallName)continue;
                        CourtShade[y*Zone.Width+x]=true;
                        ground=At(Art.MarketMasonry(x,y,Walls(zone,x,y)));
                        front=At(figure.Value);
                        break;
                    }
                }
            }
            Fog?.Observe(x,y,terrain);
        }

        private readonly Texture2D marketWater=Resources.Load<Texture2D>(FlatPixelMorrowfastRiverCatalog.ResourcePath);
    }
}
