using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // The wetland's sandstone, limestone and shale share the same
    // wall masks, damage stages, footing and traveler. Each receives its catalog's
    // existing selection, with a separate, deliberately flat remembered view.
    internal sealed partial class SandstoneRelief : IDisposable
    {
        const int Columns=16, W=16, H=24, Width=Columns*W;
        const int Masks=16, Faces=2, Stages=6, WallFrames=Masks*Faces*Stages;
        const int Floor=0, Beds=144, Mason=Beds+WallFrames, Piles=Mason+WallFrames,
            Needle=Piles+8, Up=Needle+3, Down=Up+1, Quartz=Down+1, Traveler=Quartz+2,
            Shadow=Traveler+1, MemoryRock=Shadow+Masks, MemoryFloor=MemoryRock+1,
            Box=MemoryFloor+1, Cache=Box+1, Vent=Cache+1, Stalker=Vent+2,
            Backing=Stalker+1, ExtraFaces=Backing+4;
        const int West=1,East=2,North=4,South=8;
        readonly Texture2D atlas;
        readonly Tile[] frames;
        readonly Texture2D source;
        internal enum Sheet { None, Sandstone, Limestone, Shale, Pools }
        readonly Sheet sheet;

        internal static Sheet BedFor(Zone zone)
            => FlatPixelShallowCavesCatalog.UnderSodden(zone) ? Sheet.Sandstone
                : FlatPixelLimestoneCavesCatalog.UnderSodden(zone) ? Sheet.Limestone
                : FlatPixelShaleCavesCatalog.UnderSodden(zone) ? Sheet.Shale : Sheet.None;

        internal SandstoneRelief(Sheet sheet)
        {
            this.sheet=sheet;
            source=sheet switch
            {
                Sheet.Limestone => Resources.Load<Texture2D>(FlatPixelLimestoneCavesCatalog.ResourcePath),
                Sheet.Shale => Resources.Load<Texture2D>(FlatPixelShaleCavesCatalog.ResourcePath),
                Sheet.Sandstone => Resources.Load<Texture2D>(FlatPixelBeatingMaterialsCatalog.ResourcePath),
                _ => null
            };
            // Liquid frames are shared by every depth and built only on first use.
            frames=new Tile[sheet==Sheet.Pools ? BasinCount : sheet==Sheet.Limestone ? ExtraFaces+WallFrames : ExtraFaces];
            int height=H*((frames.Length+Columns-1)/Columns);
            var ink=new Color32[Width*height];
            new Painter(ink).Draw(sheet);
            atlas=new Texture2D(Width,height,TextureFormat.RGBA32,false)
            {
                name=sheet+" under the marsh", hideFlags=HideFlags.HideAndDontSave,
                filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            atlas.SetPixels32(ink);
            atlas.Apply(false,true);
        }

        Tile Frame(int index)
        {
            if(frames[index]!=null) return frames[index];
            var t=ScriptableObject.CreateInstance<Tile>();
            t.sprite=Sprite.Create(atlas,new Rect(index%Columns*W,index/Columns*H,W,H),
                new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            t.name=t.sprite.name=(sheet switch
            {
                Sheet.Limestone => "Limestone shelf ",
                Sheet.Shale => "Shale shelf ",
                Sheet.Pools => "Underbank pool ",
                _ => "Underbank "
            })+index;
            t.hideFlags=t.sprite.hideFlags=HideFlags.HideAndDontSave;
            t.colliderType=Tile.ColliderType.None;
            t.flags=TileFlags.None;
            return frames[index]=t;
        }

        public void Dispose()
        {
            foreach(var t in frames) if(t!=null) { Release(t.sprite);Release(t); }
            Release(atlas);
        }

        static void Release(Object obj)
        {
            if(Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        static int Salt(int x,int y)
        {
            unchecked
            {
                uint k=(uint)(x*73856093 ^ y*19349663);
                k=(k^(k>>16))*0x45d9f3b;
                return (int)((k^(k>>16)) & 0x7fffffff);
            }
        }

        bool Natural(Entity owner) => sheet switch
        {
            Sheet.Limestone => FlatPixelLimestoneCavesCatalog.DisclosedRock(owner),
            Sheet.Shale => FlatPixelShaleCavesCatalog.DisclosedRock(owner),
            _ => FlatPixelShallowCavesCatalog.DisclosedRock(owner)
        };

        // Use only neighbors the player can see, even along an uncapped edge.
        // A covered or hidden wall casts no shadow and cannot extend a course.
        bool Edge(Zone zone,int x,int y,string match)
        {
            var cell=zone.GetCell(x,y);
            if(cell==null || !cell.IsVisible || !cell.Explored) return false;
            var owner=cell.GetTopVisibleObject();
            if(owner==null || (match!=null && owner.BlueprintName!=match)
                || owner.BlueprintName is not ("Wall" or "SandstoneWall" or "LimestoneWall" or "ShaleWall")
                || owner!=PeatWorksRelief.VisibleSource(zone,x,y)) return false;
            return FlatPixelShallowCavesCatalog.Masonry(owner) || Natural(owner);
        }

        int Mask(Zone zone,int x,int y,string match)
            => (Edge(zone,x-1,y,match)?West:0) | (Edge(zone,x+1,y,match)?East:0)
                | (Edge(zone,x,y-1,match)?North:0) | (Edge(zone,x,y+1,match)?South:0);

        internal Tile Body(Zone zone,int x,int y,in FlatPixelGreyboxCell flat)
        {
            var owner=flat.Owner;
            if(flat.Remembered || !flat.ForegroundTile || owner==null) return null;
            int n=Salt(x,y);
            if(flat.NativeForeground)
            {
                switch(owner.BlueprintName)
                {
                    case "Player" when owner.HasTag("Player") && FlatPixelActorMotionCatalog.IsPortableActor(owner):
                        return Frame(Traveler);
                    case "Rubble": return Frame(Piles+n%8);
                    case "Stalagmite": return Frame(Needle+n%3);
                    case "StairsUp": return Frame(Up);
                    case "StairsDown": return Frame(Down);
                    case "Chest": case "LockedChest": case "BaseChest": case "MimicChest": return Frame(Box);
                    case "OreCache": return Frame(Cache);
                    case "PaleStalker": case "PaleMatriarch": return Frame(Stalker);
                }
            }
            if(owner.BlueprintName=="FrostVent" && TryVent(zone,x,y,owner,out var vent)) return vent;
            if(sheet==Sheet.Sandstone && FlatPixelShallowCavesCatalog.Quartz(owner)) return Frame(Quartz+n%2);
            bool built=FlatPixelShallowCavesCatalog.Masonry(owner);
            if(!built && (!flat.NativeForeground || !Natural(owner))) return null;
            var stone=owner.GetPart<DestructiblePart>();
            int damage=WallArt.DamageStage(stone);
            int mask=Mask(zone,x,y,owner.BlueprintName);
            // Keep the same profile through each strike. Limestone has four.
            int start=built ? Mason : sheet==Sheet.Limestone && (n&2)!=0 ? ExtraFaces : Beds;
            return Frame(start+mask+Masks*(Faces*damage+n%Faces));
        }

        // A short-lived splash over ordinary rock still has a visible
        // substrate. Preserve the independent surface mark and keep the
        // live-ground and memory catalogs out of this final paint decision.
        bool SplashOnRock(Zone zone, int x, int y)
        {
            var state = zone.TileState.Get(x, y);
            if (state == null || state.Coatings.Count != 1 || state.Heat != 0 || state.Cold != 0
                || state.Charge != 0 || state.Residues.Count != 0 || !string.IsNullOrEmpty(state.Cloud)) return false;
            var liquid = state.Coatings[0];
            if (liquid.Id != "water" || liquid.Turns <= 0 || liquid.Turns == ZoneTileState.Permanent
                || !string.IsNullOrEmpty(liquid.ProjectionOwnerId)) return false;
            string expected = sheet == Sheet.Limestone ? "LimestoneFloor"
                : sheet == Sheet.Shale ? "ShaleFloor" : "SandstoneFloor";
            var cell = zone.GetCell(x, y);
            if (!cell.IsVisible || !cell.Explored) return false;
            bool found = false;
            foreach (var item in cell.Occupants)
            {
                if (!FlatPixelFallbackCatalog.CurrentOwner(zone, cell, item, out _)) continue;
                if (item.BlueprintName == expected)
                {
                    if (found || !OrdinaryFloor(item)) return false;
                    found = true;
                }
                else if (!Above(item) || item.HasPart<LiquidPoolPart>() || item.HasPart<TileStateSourcePart>()) return false;
            }
            return found;
        }

        internal void Paint(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Color tint,ref Tile front,ref Tile detail,bool bare)
        {
            if(flat.Remembered)
            {
                if(sheet!=Sheet.Sandstone) return;
                // The fallback has already limited memory to known terrain.
                // No condition, neighbors, light, minerals or contents.
                switch(flat.Owner?.BlueprintName)
                {
                    // Explored gaps have no static owner. Give them the same
                    // muted canvas without inspecting any unseen occupants.
                    case null:
                        if(front) return;
                        ground=Frame(MemoryFloor);break;
                    case "SandstoneWall": case "Wall":
                        ground=Frame(MemoryRock);break;
                    case "SandstoneFloor": case "Rubble":
                        ground=Frame(MemoryFloor);break;
                    default: return;
                }
                tint=Color.white;
                front=null;
                return;
            }
            bool actual=flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.StoneFloor
                && ground && ground.sprite && ground.sprite.texture==source;
            // A vent can open straight out of the rock without a separate floor.
            // Draw the very same opening below a passing actor, never over it.
            bool bareVent=flat.Owner?.BlueprintName=="FrostVent";
            if((bareVent || flat.Owner!=null && Above(flat.Owner) && zone.GetCell(x,y).Occupants.Count>1)
                && TryVent(zone,x,y,flat.Owner,out var vent))
            {
                if(bareVent) front=vent; else detail=vent;
                actual=true;
            }
            else if(!actual && bare && SplashOnRock(zone, x, y))
            {
                actual = true;
                if (flat.Owner != null && OrdinaryFloor(flat.Owner)) front = null;
            }
            else if(!actual && zone.TileState.Cold(x,y)>0
                && FlatPixelFrostVentCatalog.HasFloor(zone,x,y,allowCaveCold:true))
            {
                // Radiated cold can spread beyond the opening. Keep its
                // real floor under the cold mark and any moving occupant.
                actual=true;
                if(flat.Owner!=null && OrdinaryFloor(flat.Owner)) front=null;
            }
            if(actual || flat.AmbientBackdrop)
            {
                ground=Frame(Floor+x%12+(y%12)*12);
                tint=Color.white;
                if(!detail && flat.Owner?.HasTag("Wall")!=true)
                {
                    int shade=Mask(zone,x,y,null);
                    if(shade!=0) detail=Frame(Shadow+shade);
                }
            }
            else if(bare)
            {
                // No floor was selected, for example under an electrical
                // charge. Keep the mark and give it a quieter backing without
                // the veins, cast shadows or memory of a real floor.
                ground=Frame(Backing+(Salt(x,y)&3));
                tint=Color.white;
            }
            if(!bareVent && Body(zone,x,y,flat) is Tile body) front=body;
        }
    }
}
