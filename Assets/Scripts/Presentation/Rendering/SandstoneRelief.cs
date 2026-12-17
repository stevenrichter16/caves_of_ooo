using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // The wetland's shallow sandstone and deeper limestone share the same
    // wall masks, damage stages, footing and traveler. Each receives its catalog's
    // existing selection, with a separate, deliberately flat remembered view.
    internal sealed partial class SandstoneRelief : IDisposable
    {
        const int Columns=16, W=16, H=24, Width=Columns*W;
        const int Masks=16, Faces=2, Stages=6, WallFrames=Masks*Faces*Stages;
        const int Floor=0, Beds=144, Mason=Beds+WallFrames, Piles=Mason+WallFrames,
            Needle=Piles+8, Up=Needle+3, Down=Up+1, Quartz=Down+1, Traveler=Quartz+2,
            Shadow=Traveler+1, MemoryRock=Shadow+Masks, MemoryFloor=MemoryRock+1,
            Box=MemoryFloor+1, Cache=Box+1, BasinStart=Cache+1, Count=BasinStart+BasinCount;
        const int West=1,East=2,North=4,South=8;
        readonly Texture2D atlas;
        readonly Tile[] frames;
        readonly Texture2D source;
        readonly bool limestone;

        internal SandstoneRelief(bool limestone=false)
        {
            this.limestone=limestone;
            source=Resources.Load<Texture2D>(limestone ? FlatPixelLimestoneCavesCatalog.ResourcePath
                : FlatPixelBeatingMaterialsCatalog.ResourcePath);
            // Allocate only the common frames when the shelf has no liquid set.
            frames=new Tile[limestone ? BasinStart : Count];
            int height=H*((frames.Length+Columns-1)/Columns);
            var ink=new Color32[Width*height];
            new Painter(ink).Draw(limestone);
            atlas=new Texture2D(Width,height,TextureFormat.RGBA32,false)
            {
                name=limestone ? "Limestone under the marsh" : "Sandstone under the marsh", hideFlags=HideFlags.HideAndDontSave,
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
            t.name=t.sprite.name=(limestone ? "Limestone shelf " : index>=BasinStart ? "Underbank pool " : "Underbank ")+index;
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

        // Use only neighbors the player can see, even along an uncapped edge.
        // A covered or hidden wall casts no shadow and cannot extend a course.
        bool Edge(Zone zone,int x,int y,string match)
        {
            var cell=zone.GetCell(x,y);
            if(cell==null || !cell.IsVisible || !cell.Explored) return false;
            var owner=cell.GetTopVisibleObject();
            if(owner==null || (match!=null && owner.BlueprintName!=match)
                || owner.BlueprintName is not ("Wall" or "SandstoneWall" or "LimestoneWall")
                || owner!=PeatWorksRelief.VisibleSource(zone,x,y)) return false;
            if (limestone) return FlatPixelLimestoneCavesCatalog.DisclosedRock(owner);
            return FlatPixelShallowCavesCatalog.Masonry(owner) || FlatPixelShallowCavesCatalog.DisclosedRock(owner);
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
                }
            }
            if(!limestone && FlatPixelShallowCavesCatalog.Quartz(owner)) return Frame(Quartz+n%2);
            bool built=!limestone && FlatPixelShallowCavesCatalog.Masonry(owner);
            if(!built && (!flat.NativeForeground || !(limestone ? FlatPixelLimestoneCavesCatalog.DisclosedRock(owner)
                : FlatPixelShallowCavesCatalog.DisclosedRock(owner)))) return null;
            var stone=owner.GetPart<DestructiblePart>();
            int damage=DamageStage(stone);
            int mask=Mask(zone,x,y,owner.BlueprintName);
            // On the limestone layer the unused masonry slots hold a second
            // pair of natural profiles. A hit never swaps the rock's outline.
            bool secondBank=built || limestone && (n&2)!=0;
            return Frame((secondBank?Mason:Beds)+mask+Masks*(Faces*damage+n%Faces));
        }

        // Read the live fraction without rounding half-hit-points up. The first
        // strike always shows, even if it skips several stages in one blow.
        static int DamageStage(DestructiblePart wall)
        {
            long hp=wall.HP, max=wall.MaxHP;
            if(hp==max) return 0;
            if(hp*10<=max) return 5;
            if(hp*4<=max) return 4;
            if(hp*2<=max) return 3;
            return hp*4<=max*3 ? 2 : 1;
        }

        internal void Paint(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Color tint,ref Tile front,ref Tile detail)
        {
            if(flat.Remembered)
            {
                if(limestone) return;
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
            if(Body(zone,x,y,flat) is Tile body) front=body;
        }
    }
}
