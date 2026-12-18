using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Crown = CavesOfOoo.Core.FruitingBoughPart.Crown;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatPixelGrovelandsMaterialsCatalog
    {
        SeasonalStandTile[] crowns, drops;
        Texture2D orchardSheet, fruitSheet;
        Tile restingFruit, freshFruit;
        System.WeakReference<Entity> falling;
        double expires;
        int sourceX, sourceY;

        static bool IsWildApple(Entity owner, Zone zone) =>
            owner.BlueprintName == "Starapple" && WorldResourceActions.Ground(owner, zone)
            && Owned<PhysicsPart>(owner) is { Takeable:true, Solid:false }
            && Owned<RenderPart>(owner) is { Visible:true, RenderString:"%" } art
            && string.IsNullOrEmpty(art.VisualID) && string.IsNullOrEmpty(art.VisualVariant)
            && Owned<FoodPart>(owner) != null;

        Tile CrownTile(Entity owner, Zone zone)
        {
            var part = owner.GetPart<FruitingBoughPart>();
            if (part == null) return null;
            var phase = part.Stage(zone, out _);
            if (phase == Crown.None) return null;
            if (crowns == null) PaintOrchard();
            return crowns[(int)phase - 1];
        }

        // The foreground selector still decides which object is drawn. No independent
        // overlay can outlive pickup, obscure a traveler or disclose unseen ground.
        void FruitFell(Entity apple, Cell from, Cell to)
        {
            if (!from.IsVisible || !to.IsVisible) return;
            falling = new System.WeakReference<Entity>(apple);
            sourceX = from.X;
            sourceY = from.Y;
            expires = Time.realtimeSinceStartupAsDouble + .45;
        }

        Tile AppleTile(Entity apple, Cell to)
        {
            if (restingFruit == null) PaintApple();
            var juice=apple.GetPart<WindfallJuicePart>();
            if (juice==null) return restingFruit;
            if (juice.Sipped && juice.OnGround(to.ParentZone))
                return Visiting(apple,false) ? wingTiles[Dust] : dustyFruit;
            if (!juice.Fresh(to.ParentZone)) return restingFruit;
            if (falling == null || Time.realtimeSinceStartupAsDouble > expires ||
                !falling.TryGetTarget(out var target) || target != apple ||
                to.ParentZone.GetCell(sourceX,sourceY)?.IsVisible != true) return freshFruit;
            int x = sourceX - to.X, y = to.Y - sourceY;
            if (Mathf.Abs(x) > 1 || Mathf.Abs(y) > 1) return freshFruit;
            int index = (y+1)*3+x+1;
            if (drops[index] != null) return drops[index];

            // Move the pivot over one transparent margin. All directions and
            // all twelve poses reuse one tiny texture. End on the resting pose.
            var frames = new Sprite[12];
            for (int i=0;i<frames.Length;i++)
            {
                float t = Mathf.Min(1, i/8f);
                float dx = Mathf.Round((16*x+4)*(1-t));
                float dy = Mathf.Round((24*y+3)*(1-t) + 32*t*(1-t)) + (i==9 ? 2 : i==10 ? 1 : 0);
                frames[i] = Frame(fruitSheet, new Rect(0,i<8?0:88,48,88), new Vector2(.5f-dx/48,.5f-dy/88));
            }
            return drops[index] = Animated(frames, 19, true);
        }

        static SeasonalStandTile Animated(Sprite[] poses, float rate, bool once)
        {
            var tile = ScriptableObject.CreateInstance<SeasonalStandTile>();
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            tile.breeze = poses;
            tile.sprite = poses[poses.Length-1];
            tile.speed = rate;
            tile.once = once;
            return tile;
        }

        static Sprite Frame(Texture2D sheet, Rect rect, Vector2 pivot)
        {
            var sprite = Sprite.Create(sheet,rect,pivot,16,0,SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static Texture2D OrchardTexture(string name, int w, int h, Color32[] ink)
        {
            var sheet = new Texture2D(w,h,TextureFormat.RGBA32,false) {
                filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                name=name, hideFlags=HideFlags.HideAndDontSave };
            sheet.SetPixels32(ink);
            sheet.Apply(false,true);
            return sheet;
        }

        static Color32 Rgb(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

        void PaintApple()
        {
            var ink = new Color32[48*88];
            // A short contact shadow, green leaf and the split yellow star.
            string[] rows = {"    dkgg ","   dlddd ","  drdrrod"," drwyoord"," doyyorrd"," droyrbrd","  drbbdd ","   dddds ","  ssssss "};
            for (int y=0;y<rows.Length;y++)
                for (int x=0;x<rows[y].Length;x++)
                {
                    char v=rows[y][x];
                    if (v==' ') continue;
                    ink[(46-y)*48+19+x] = v=='s' ? new Color32(21,23,30,103) : Rgb(v switch {
                        'g'=>0xbbe54a,'k'=>0x429b40,'l'=>0xe29b42,'r'=>0xe62f31,'o'=>0xff6732,
                        'b'=>0x8e1735,'y'=>0xffb934,'w'=>0xfff8af,_=>0x241724});
                }
            PaintDust(ink);
            // Two rows in one sheet keep a fresh bead through the end of a fall.
            var sheet=new Color32[48*176];
            ink.CopyTo(sheet,0);ink.CopyTo(sheet,48*88);
            sheet[(88+43)*48+28]=Rgb(0xffdf62);
            sheet[(88+42)*48+28]=Rgb(0xffffff);
            sheet[(88+42)*48+29]=Rgb(0xfeba3f);
            sheet[(88+41)*48+28]=Rgb(0xdd7807);
            fruitSheet = OrchardTexture("Starapple",48,176,sheet);
            freshFruit=ScriptableObject.CreateInstance<Tile>();
            freshFruit.hideFlags=HideFlags.HideAndDontSave;
            freshFruit.sprite=Frame(fruitSheet,new Rect(16,120,16,24),Vector2.one*.5f);
            freshFruit.colliderType=Tile.ColliderType.None;
            freshFruit.flags=TileFlags.None;
            restingFruit = ScriptableObject.CreateInstance<Tile>();
            restingFruit.hideFlags = HideFlags.HideAndDontSave;
            restingFruit.sprite = Frame(fruitSheet,new Rect(16,32,16,24),Vector2.one*.5f);
            restingFruit.colliderType = Tile.ColliderType.None;
            restingFruit.flags = TileFlags.None;
            drops = new SeasonalStandTile[9];
        }

        // One forked trunk stays recognizable after the leaves have dropped.
        // Grow the foliage in overlapping tufts. Move the thin tips, never the roots.
        void PaintOrchard()
        {
            const int w=48,h=24*(int)Crown.EmptyCup, dark=0x231d26,bark=0x78412d,honey=0xcb7440;
            var ink = new Color32[w*h];
            int origin=0;
            void Dot(int x,int y,int c)
            {
                if ((uint)x<16 && (uint)y<24) ink[origin+(23-y)*w+x]=Rgb(c);
            }
            void Bar(int x,int y,int n,int c)
            {
                for (int i=0;i<n;i++) Dot(x+i,y,c);
            }
            for (int i=0;i<(int)Crown.EmptyCup;i++)
            for (int j=0;j<3;j++)
            {
                var stage=(Crown)(i+1);
                bool warm=stage==Crown.Ripe || stage==Crown.Picked;
                int edge=warm ? 0x322326 : 0x102627, deep=warm ? 0x713323 : 0x104533;
                int mid=warm ? 0xb35923 : 0x23703a, light=warm ? 0xe49928 : 0x6aa73c;
                int sun=warm ? 0xffd156 : 0xc5d94c, sway=j==1?1:0;
                origin=i*24*w+j*16;
                Bar(2,22,11,dark);Bar(5,21,6,bark);Bar(3,21,3,honey);
                for(int y=21;y>=6;y--)
                {
                    int x=y>17?6:y>13?7:6;
                    int n=y>17?4:y>11?3:2;
                    Bar(x-1,y,n+2,dark);Bar(x,y,n,bark);Dot(x,y,honey);
                }
                Bar(9,21,3,dark);Dot(10,20,dark);Dot(6,20,honey);
                for(int k=0;k<5;k++)
                {
                    Bar(7-k,16-k,3,dark);Dot(7-k,16-k,k%2==0?honey:bark);
                    Bar(9+k,15-k,3,dark);Dot(10+k,15-k,bark);
                }
                Bar(1,10,2,dark);Bar(2,11,3,bark);Dot(3,9,dark);Dot(4,10,dark);
                Dot(12,10,dark);Dot(13,9,honey);Dot(15,10,dark);
                Bar(4,5,4,dark);Bar(7,4,3,dark);Dot(9,3,dark);Dot(10,2,honey);
                Dot(4,4,bark);Dot(4,3,dark);Dot(3,2,honey);
                void Tuft(int x,int y)
                {
                    Bar(x-2,y,5,edge);Bar(x-3,y+1,7,edge);Bar(x-4,y+2,9,edge);
                    Bar(x-4,y+3,9,edge);Bar(x-3,y+4,7,edge);Bar(x-2,y+5,4,edge);
                    Bar(x-3,y+2,7,mid);Bar(x-3,y+3,6,deep);Bar(x-1,y+4,4,deep);
                    Bar(x-2,y+1,5,light);Bar(x-2,y,2,sun);
                    Dot(x-3,y+1,light);Dot(x+1,y+2,light);Dot(x+3,y+3,mid);
                    Dot(x-1,y+3,mid);Dot(x-3,y+4,mid);Dot(x+1,y,sun);
                    Dot(x+2,y+5,deep);
                }
                if(stage is Crown.Bare or Crown.LooseCord or Crown.EmptyCup)
                {
                    Dot(1+sway,9,0xd38e33);Dot(2,9,bark);Dot(14,9,0xc36524);
                    Dot(9,2,0xde9d52);Dot(4,2,0xce7040);Bar(11,21,2,0xdf9339);
                    if(stage==Crown.Bare) continue;

                    // An open cup lodged in the fork. The loose end alone blows
                    // in the wind. Taking it leaves the weave and rim behind.
                    Bar(4,7,7,dark);Bar(3,8,9,dark);Bar(2,9,11,dark);
                    Bar(3,10,9,dark);Bar(4,11,7,dark);Bar(5,12,5,dark);
                    Bar(5,7,5,0xd98a3d);Dot(4,8,0xffcc6b);Dot(10,8,honey);
                    Bar(3,9,9,0xb26a32);Bar(4,9,4,0xffd070);Dot(9,9,0xf9af44);
                    Bar(4,10,7,bark);Bar(6,10,3,0xe5923a);Dot(10,10,honey);
                    Bar(5,11,5,0xb45e26);Dot(6,11,0x713020);Dot(2,8,0xd17936);
                    if(stage==Crown.LooseCord)
                    {
                        const int flax=0xfff7cc, twist=0xecbb6d;
                        Bar(10,8,3,dark);Bar(10,9,4,dark);Bar(10,10,4,dark);
                        Bar(11,9,2,flax);Dot(11,10,twist);Dot(12,10,flax);
                        for(int k=0;k<6;k++)
                        {
                            int x=12+(k>0 ? 1 : 0)+(k>2 ? sway : 0)-(k>3 && j==2?1:0);
                            Bar(x-1,11+k,3,dark);Dot(x,11+k,k%3==0 ? twist : flax);
                        }
                        int end=13+sway-(j==2?1:0);
                        Bar(end-1,16,3,flax);Dot(end-1,17,twist);Dot(end+1,17,twist);
                    }
                    continue;
                }
                Tuft(8,5);Tuft(4,7);Tuft(11,5);Tuft(4+sway,3);Tuft(8+sway,1);Tuft(11,4);
                if(stage==Crown.Flowers)
                {
                    void Bloom(int x,int y)
                    {
                        Bar(x-1,y,3,0xfff2d7);Dot(x,y-1,0xfffdeb);Dot(x,y+1,0xfb86a3);
                        Dot(x,y,0xffbd38);Dot(x+1,y+1,0xdb507e);
                    }
                    Bloom(3,9);Bloom(7+sway,4);Bloom(12,7);Dot(2,6,0xffbbb1);Dot(9,8,0xffeeee);
                }
                if(stage==Crown.Green || stage==Crown.Ripe)
                {
                    int x=11+(j==2?1:0);
                    Dot(x,8,dark);Bar(x+1,8,2,0xb5db3f);
                    if(stage==Crown.Green)
                    {
                        Bar(x-1,9,3,edge);Bar(x-1,10,3,edge);Dot(x,11,deep);
                        Dot(x-1,9,0xebfb85);Dot(x,9,0xb9d530);Dot(x,10,0x8fbd22);
                    }
                    else
                    {
                        Bar(x-2,9,5,dark);Bar(x-3,10,7,dark);Bar(x-3,11,7,dark);
                        Bar(x-2,12,5,dark);Bar(x-1,13,3,dark);
                        Bar(x-2,10,5,0xf9372d);Bar(x-2,11,5,0xcc1335);Bar(x-1,12,3,0x941236);
                        Dot(x-1,9,0xff6936);Dot(x+1,9,0xff6936);Dot(x-1,10,0xfff9be);
                        Dot(x,11,0xffb033);
                    }
                }
                if(stage==Crown.Picked) { Dot(12,21,sun);Dot(3,20,mid);Dot(11,9,bark); }
            }
            orchardSheet=OrchardTexture("Starapple year",w,h,ink);
            crowns=new SeasonalStandTile[(int)Crown.EmptyCup];
            for(int i=0;i<crowns.Length;i++)
            {
                var poses=new Sprite[3];
                for(int j=0;j<3;j++) poses[j]=Frame(orchardSheet,new Rect(j*16,i*24,16,24),Vector2.one*.5f);
                crowns[i]=Animated(poses,2.6f,false);
            }
            FruitingBoughPart.Fallen += FruitFell;
        }

        void DisposeWindfall()
        {
            FruitingBoughPart.Fallen -= FruitFell;
            void Clear(SeasonalStandTile[] tiles)
            {
                if (tiles==null) return;
                foreach (var tile in tiles)
                {
                    if (tile==null) continue;
                    foreach (var sprite in tile.breeze) DestroyOwned(sprite);
                    DestroyOwned(tile);
                }
            }
            WindfallJuicePart.Fed -= Feeding;
            Clear(wingTiles);DestroyOwned(dustyFruit);DestroyOwned(wingSheet);DestroyOwned(dustSheet);
            Clear(crowns);Clear(drops);
            if (freshFruit!=null) DestroyOwned(freshFruit.sprite);
            DestroyOwned(freshFruit);
            if (restingFruit!=null) DestroyOwned(restingFruit.sprite);
            DestroyOwned(restingFruit); DestroyOwned(orchardSheet); DestroyOwned(fruitSheet);
        }
    }
}
