using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatPixelSharedCampPropsCatalog
    {
        static bool IsFire(string name) => name is "FieldCampfire" or "CampHearth" or "SpreadCookingCoals";
        FireArt[] fires;

        bool TryFire(Entity owner,out Tile tile)
        {
            tile=null;
            if (owner.SpatialZone is not { } zone || zone.GetEntityCell(owner) is not { } at || !at.Objects.Contains(owner)
                || owner.HasTag("Creature") || owner.HasTag("Player") || !SingleCell(owner)
                || Owned<RenderPart>(owner) is not { Visible:true, RenderString:"*" } r
                || !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant)
                || !string.IsNullOrEmpty(r.BackgroundColor) || !string.IsNullOrEmpty(r.GlyphVariants)
                || Owned<PhysicsPart>(owner) is not { Takeable:false, InInventory:null, Equipped:null }
                || Owned<CampfirePart>(owner) is not { FiniteCooking:true }
                || Owned<ThermalPart>(owner)==null || Owned<FuelPart>(owner) is not { } fuel)return false;
            int kind=owner.BlueprintName switch { "CampHearth"=>1, "SpreadCookingCoals"=>2, _=>0 };
            fires ??= new FireArt[3];
            var art=fires[kind] ??= new FireArt(kind);
            tile=CookingService.HasCookingHeat(owner) ? art.Lit : fuel.FuelMass>0 ? art.Fed : art.Empty;
            return true;
        }

        void DisposeFires()
        {
            if(fires==null)return;
            foreach(var art in fires)art?.Release();
            fires=null;
        }

        // A ring of split stones, an iron brazier and a low bed of coals.
        // Only a usable fire moves. Cache each body once for the whole map.
        sealed class FireArt
        {
            const int W=16,H=24,Count=8;
            readonly Texture2D sheet;
            readonly Sprite[] frames=new Sprite[Count];
            internal readonly Tile Empty, Fed, Lit;

            internal FireArt(int kind)
            {
                var pixels=new Color32[W*H*Count];
                for(int i=0;i<Count;i++)Draw(pixels,kind,i);
                sheet=new Texture2D(W*Count,H,TextureFormat.RGBA32,false)
                {
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    name="Cooking fires "+kind,hideFlags=HideFlags.HideAndDontSave
                };
                sheet.SetPixels32(pixels);
                sheet.Apply(false,true);
                for(int i=0;i<Count;i++)
                {
                    var s=Sprite.Create(sheet,new Rect(W*i,0,W,H),new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
                    s.hideFlags=HideFlags.HideAndDontSave;
                    s.name=sheet.name+" pose "+i;
                    frames[i]=s;
                }
                Tile Make(int i)
                {
                    Tile tile;
                    if(i==2)
                    {
                        var flame=ScriptableObject.CreateInstance<SeasonalStandTile>();
                        flame.breeze=new[]{frames[2],frames[3],frames[4],frames[5],frames[6],frames[7]};
                        flame.speed=7f;
                        tile=flame;
                    }
                    else tile=ScriptableObject.CreateInstance<Tile>();
                    tile.sprite=frames[i];tile.flags=TileFlags.None;tile.colliderType=Tile.ColliderType.None;
                    tile.hideFlags=HideFlags.HideAndDontSave;tile.name=tile.sprite.name;
                    return tile;
                }
                Empty=Make(0);Fed=Make(1);Lit=Make(2);
            }

            internal void Release()
            {
                DestroyOwned(Empty);DestroyOwned(Fed);DestroyOwned(Lit);
                foreach(var sprite in frames)DestroyOwned(sprite);
                DestroyOwned(sheet);
            }

            static void Draw(Color32[] pixels,int kind,int frame)
            {
                const int ink=0x181623,ash=0x494048,coal=0x2e2532,stone=0x7b7470,glint=0xbbb299,
                    bark=0x70382f,split=0xbe6940,cut=0xf6ab59,red=0xc4381a,orange=0xff6b16,
                    gold=0xffba26,lemon=0xffec60,hot=0xfff9cb;
                bool lit=frame>=2;
                void P(int x,int y,int color,byte alpha=255)
                    => pixels[frame*W+x+(H-1-y)*W*Count]=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,alpha);
                void Row(int x,int y,int n,int c)
                {for(int i=0;i<n;i++)P(x+i,y,c);}
                void Rock(int x,int y)
                {
                    Row(x,y,3,ink);Row(x,y+1,4,ink);Row(x,y+2,4,ink);Row(x+1,y+3,2,ink);
                    Row(x+1,y+1,2,stone);P(x+1,y+1,lit?cut:glint);
                    P(x+1,y+2,ash);P(x+2,y+2,coal);
                }
                for(int x=1;x<15;x++)P(x,21,ink,110);
                Row(3,20,10,ink);Row(2,19,12,ink);
                for(int y=14;y<=18;y++)Row(1,y,14,ink);
                Row(3,13,10,ink);Row(4,12,8,ink);
                if(kind==0)
                {
                    Rock(2,12);Rock(6,11);Rock(10,12);Rock(0,15);Rock(12,15);
                }
                if(kind==1)
                {
                    Row(2,12,12,ink);Row(3,13,10,stone);Row(3,19,10,ash);
                    Row(3,20,2,coal);Row(11,20,2,coal);P(4,20,stone);P(12,20,ash);
                }
                Row(4,16,8,coal);Row(5,17,5,ash);P(5,15,stone);P(10,16,ash);P(6,16,stone);
                if(frame>0)
                {
                    for(int x=3;x<=12;x++)
                    {
                        int y=14+(x-3)/2;
                        P(x,y+1,ink);P(x,y,bark);P(x,y-1,split);
                    }
                    for(int x=3;x<=12;x++)
                    {
                        int y=18-(x-3)/2;
                        P(x,y+1,ink);P(x,y,bark);P(x,y-1,lit?red:split);
                    }
                    P(3,17,cut);P(4,17,split);P(11,17,cut);P(12,18,split);P(5,16,cut);
                }
                if(kind==0){Rock(2,18);Rock(6,19);Rock(10,18);}
                if(kind==1)
                {
                    Row(1,16,14,ink);Row(2,17,12,lit?split:stone);Row(3,18,10,coal);
                    P(4,17,lit?gold:glint);P(6,18,ash);P(10,18,ash);P(12,17,lit?gold:glint);
                }
                if(kind==2)
                {
                    Row(2,18,12,coal);Row(4,19,8,ash);P(3,18,stone);P(10,18,ink);
                    P(12,18,ash);P(7,19,ink);P(6,19,stone);
                }
                if(!lit)return;
                int i=frame-2;
                int lean=i switch {0 or 1=>-1,3 or 4=>1,_=>0};
                int rise=i switch {1 or 5=>1,3=>-1,_=>0};
                for(int x=3;x<13;x++)P(x,16,(x+i)%4==0?gold:red);
                if(kind==2)
                {
                    for(int x=4;x<12;x++)
                    {
                        P(x,17,(x+i)%3==0?lemon:orange);
                        P(x,15-(x%2),(x+i)%3==0?orange:red);
                    }
                    P(6+lean,13,gold);P(10,14,orange);
                }
                else
                {
                    // A broad curling tongue flanked by two shorter tongues.
                    for(int y=0;y<10+rise;y++)
                    {
                        int center=7+(y>=5?lean:0)+(y>=8?lean:y>=3?1:0);
                        int w=y<2?3:y<5?2:y<7?1:0;
                        Row(center-w,15-y,2*w+1,y>6?orange:red);
                        if(w>0)Row(center-w+1,15-y,2*w-1,y>4?gold:orange);
                    }
                    for(int j=0;j<4-rise;j++)P(11+(j>1?1:0),14-j,orange);
                    for(int j=0;j<4+rise;j++)P(4-(j>1?1:0),14-j,j>2?red:orange);
                    Row(5,15,6,gold);Row(6,14,5,lemon);Row(6,13,4,gold);
                    Row(7,12,2,lemon);P(8+lean,11,gold);P(7,14,hot);P(8,15,hot);
                }
                if(i!=5)P(11+lean,9-i-(kind==2?0:3),i==4?red:gold);
                if(i>=2)P(5+lean,12-i,i==5?red:orange);
            }
        }
    }
}
