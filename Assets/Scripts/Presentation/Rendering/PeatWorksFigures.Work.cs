using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksFigures
    {
        // The same body renderer owns the hood, coat and both sleeves. Only
        // the fingers pass in front of a held object. A little room past the
        // 16x24 cell lets a raised elbow clear the hood without clipping.
        internal sealed class WorkBody : IDisposable
        {
            const int Size = 32;
            readonly Color32[] pixels = new Color32[Size*Size];
            readonly Texture2D texture;
            internal readonly Sprite Frame;
            bool peat;

            internal WorkBody()
            {
                texture = new Texture2D(Size,Size,TextureFormat.RGBA32,false) {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave, name = "Traveler at work"
                };
                Frame = Sprite.Create(texture,new Rect(0,0,Size,Size),new Vector2(.5f,2f/Size),
                    16,0,SpriteMeshType.FullRect);
                Frame.name = texture.name;
                Frame.hideFlags = HideFlags.HideAndDontSave;
            }

            internal readonly struct Arm
            {
                internal readonly Vector2 Shoulder, Elbow, Hand;
                internal Arm(Vector2 shoulder, Vector2 elbow, Vector2 hand)
                {
                    Shoulder = shoulder;
                    Elbow = elbow;
                    Hand = hand;
                }
            }

            internal static Color32 TravelerColor(bool detailed, char symbol)
                => detailed ? Ink(symbol) : HatchetBodies.OpeningInk(symbol);

            void Dot(int x, int y, char c)
            {
                x += Size/2;
                y += 2;
                if (c != '.' && (uint)x < Size && (uint)y < Size)
                    pixels[x+y*Size] = TravelerColor(peat,c);
            }

            void Row(int x, int y, string row)
            {
                for (int i=0; i<row.Length; i++) Dot(x+i,y,row[i]);
            }

            // The feet stay down. Fold the knee and shorten the coat at the
            // belt, then turn the upper chest under the scarf. Keep every
            // original face pixel at its native scale, even in a deep crouch.
            void Coat(int chest, int drop, int step, bool braced)
            {
                int hip = chest/2;
                int head = chest + (drop == 2 ? 1 : 0);
                int neck = 12-drop;
                int belt = 8-drop;
                if (peat)
                {
                    for (int i=17; i<23; i++)
                    {
                        var line = step == 1 ? Stride[i-17] : step == 2 ? Step[i-17] : Hood[i];
                        Row(-8,23-i,line);
                    }
                    if (drop > 0 && step == 0)
                    {
                        Row(-5,4,"#bbb#");
                        Row(1,4,"#beb##");
                        if (drop == 2) Row(2,3,"#ebb#");
                    }
                    Row(hip-7,belt-3,"#eeg#ggbeeg#");
                    Row(hip-6,belt-2,"#ege#yygge##");
                    Row(hip-6,belt-1,"#egg#fg#g#e#");
                    Row(hip-6,belt,"##ege#bbbfb#");
                    for (int y=belt+1; y<=neck; y++)
                    {
                        int mid = hip + (chest-hip)*(y-belt)/4;
                        Row(mid-5,y,"#ege#fyyg#");
                    }
                    // Pack stays behind the rotating shoulder.
                    Row(hip-7,neck-3,"#bb#");
                    Row(hip-7,neck-2,"#bb#");
                    Row(hip-7,neck-1,"#fb#");
                    Row(hip-7,neck,"#bb#");
                    if (!braced)
                    {
                        Row(chest+2,neck-2,"#g#");
                        Row(chest+2,neck-3,"#b#");
                    }
                    Row(chest-3,neck,"grrregg#");
                    for (int i=0; i<11; i++) Row(head-8,23-i-drop,Hood[i]);
                }
                else
                {
                    int front = step == 1 ? 1 : step == 2 ? -1 : 0;
                    Row(-4,1,"bbb");
                    Row(2+front,1,"bbb");
                    for (int y=2; y<=4; y++)
                    {
                        Row(-3,y,"bb");
                        Row(2+front,y,"bb");
                    }
                    Row(hip-4,belt-4,"gggfffgg");
                    for (int y=belt-3; y<=neck+1; y++)
                    {
                        int mid = hip + (chest-hip)*Math.Max(0,y-belt)/4;
                        Row(mid-3,y,"ggfffgg");
                        if (!braced && y<=neck)
                        {
                            Row(mid-5,y,y<=belt-2 ? "bb" : "yy");
                            if (y<neck) Dot(mid-3,y,'e');
                        }
                    }
                    for (int i=0; i<Opening.Length; i++) Row(head-4,22-i-drop,Opening[i]);
                }
            }

            // Original opening-base head. This traveler has no outline.
            static readonly string[] Opening = {
                "..gggg..",".eyyyge.",".yyyyyy.","gyyyyyyg","gg####gg",
                "gg#ff#y.","gg#ff#y.","ggeeeee.","..bbbbb."
            };

            // Trace both bones before shading the inside of the bend. On a
            // steep reach the lit edge runs up the outside of the sleeve.
            // On a low reach it moves to the top. Keep the shoulder seam
            // open against the coat rather than enclosing it in a black ring.
            void Sleeve(Arm arm, bool near)
            {
                var root = Vector2Int.RoundToInt(arm.Shoulder);
                var bend = Vector2Int.RoundToInt(arm.Elbow);
                var end = Vector2Int.RoundToInt(arm.Hand);
                void Band(Vector2Int a, Vector2Int b, bool upper, bool outline)
                {
                    int dx=b.x-a.x, dy=b.y-a.y;
                    bool steep = Math.Abs(dy) > Math.Abs(dx);
                    int n = Math.Max(1,Math.Max(Math.Abs(dx),Math.Abs(dy)));
                    for (int i=0; i<=n; i++)
                    {
                        int x=a.x+Mathf.RoundToInt(dx*i/(float)n);
                        int y=a.y+Mathf.RoundToInt(dy*i/(float)n);
                        int u=steep ? -1 : 0, v=steep ? 0 : 1;
                        if (outline)
                        {
                            if (upper && i==0) continue;
                            int r = upper && i<n-1 ? 2 : 1;
                            Row(x-1,y,"###");
                            Dot(x,y-1,'#');
                            Dot(x,y+1,'#');
                            Dot(x-u*r,y-v*r,'#');
                            Dot(x+u*r,y+v*r,'#');
                            continue;
                        }
                        bool cuff = !upper && i == n-2;
                        char shade = near ? 'g' : 'e';
                        char light = near ? 'y' : 'g';
                        if (upper && i<n-1) Dot(x-u,y-v,peat ? 'e' : shade);
                        Dot(x,y,cuff ? 'b' : shade);
                        Dot(x+u,y+v,cuff ? 'e' : i<n-1 ? light : shade);
                    }
                }
                if (peat)
                {
                    Band(root,bend,true,true);
                    Band(bend,end,false,true);
                }
                Band(root,bend,true,false);
                Band(bend,end,false,false);
                Dot(bend.x,bend.y,near ? 'e' : 'b');
                Dot(end.x,end.y,peat ? 'b' : 'f');
            }

            internal Sprite Paint(bool detailed, int chest, int drop, int step, Arm? near, Arm? far)
            {
                peat = detailed;
                Array.Clear(pixels,0,pixels.Length);
                if (far.HasValue) Sleeve(far.Value,false);
                Coat(chest,drop,step,far.HasValue);
                if (near.HasValue) Sleeve(near.Value,true);
                texture.SetPixels32(pixels);
                texture.Apply(false,false);
                return Frame;
            }

            public void Dispose()
            {
                if (Application.isPlaying) { Object.Destroy(Frame); Object.Destroy(texture); }
                else { Object.DestroyImmediate(Frame); Object.DestroyImmediate(texture); }
            }
        }
    }
}
