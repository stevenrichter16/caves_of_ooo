using System;
using CavesOfOoo.Core;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal enum TownStyle : byte { None, Tally, Quillhold, Marrowstye, Posy, Cinderhold, Tine, Sill, Gantry, Sumphold, DrownedLedger, Slip }

    internal sealed partial class PeatWorksPalette
    {
        // A town owns one small working sheet. Adding buildings in other
        // districts must not increase the size of the shared forest atlas,
        // its dusk blend or the number of sprites kept between visits.
        internal sealed partial class TownPage : IDisposable
        {
            const int StandardPage = 512;
            readonly Sprite[] frames;
            readonly Tile[] tiles;
            readonly Texture2D art;
            internal readonly Texture2D HeightMap;
            internal readonly TownStyle Style;
            NativeArray<Color32> source;
            int light = -1;

            internal TownPage(TownStyle style)
            {
                Style=style;
                // Only the occupied slices of the garden and the two
                // possible surfaces of the exchange extend their pages.
                int size=style switch
                {
                    TownStyle.Posy=>PInlay+(PosyBedLayout.PageHeight/H)*Columns,
                    TownStyle.Tally=>XTallySize,
                    TownStyle.Sumphold=>Shipyard.Size,
                    TownStyle.DrownedLedger=>Archive.Size,
                    TownStyle.Slip=>EastRoad.Size,
                    _=>StandardPage
                };
                int high=size/Columns*H;
                frames=new Sprite[size];
                tiles=new Tile[size];
                art=Sheet(high);
                art.name="Town · "+style;
                HeightMap=new Texture2D(Width,high,TextureFormat.R8,false,true)
                {
                    name="Town grass tips", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
                var pixels=new Color32[Width*high*2];
                var tags=HeightMap.GetPixelData<byte>(0);
                try
                {
                    new Painter(pixels,false,tags,size).DrawTown(style);
                    new Painter(pixels,true,default,size).DrawTown(style);
                    HeightMap.Apply(false,true);
                    source=new NativeArray<Color32>(pixels,Allocator.Persistent);
                }
                catch { Dispose(); throw; }
            }

            internal void SetLight(int step)
            {
                if(step==light) return;
                var target=art.GetPixelData<Color32>(0);
                if(step==0 || step==PeatWorksRelief.DuskSteps)
                    NativeArray<Color32>.Copy(source,step==0?0:target.Length,target,0,target.Length);
                else
                    new FoldLight { Source=source, Target=target, Step=step }.Schedule(target.Length,4096).Complete();
                art.Apply(false,false);
                light=step;
            }

            Sprite Icon(int frame)
            {
                if(frames[frame]) return frames[frame];
                var rect=new Rect(frame%Columns*W,frame/Columns*H,W,H);
                var sprite=Sprite.Create(art,rect,new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
                sprite.name=art.name+" "+frame;
                sprite.hideFlags=HideFlags.HideAndDontSave;
                return frames[frame]=sprite;
            }

            internal Tile Get(int frame)
            {
                if(tiles[frame]) return tiles[frame];
                Tile tile;
                int count=TownMotion(Style,frame,out float rate);
                if(count>1)
                {
                    var loop=ScriptableObject.CreateInstance<SeasonalStandTile>();
                    loop.speed=rate;
                    loop.townLoop=true;
                    loop.breeze=new Sprite[count];
                    for(int k=0;k<count;k++)loop.breeze[k]=Icon(frame+k);
                    tile=loop;
                }
                else tile=ScriptableObject.CreateInstance<Tile>();
                tile.sprite=Icon(frame);
                tile.name=tile.sprite.name;
                tile.flags=TileFlags.None;
                tile.colliderType=Tile.ColliderType.None;
                tile.hideFlags=HideFlags.HideAndDontSave;
                tiles[frame]=tile;
                return tile;
            }

            internal Color32 Remember(int frame,int x,int y)
                => source[(frame/Columns*H+y)*Width+frame%Columns*W+x];

            public void Dispose()
            {
                foreach(var tile in tiles) if(tile) Release(tile);
                foreach(var sprite in frames) if(sprite) Release(sprite);
                if(source.IsCreated) source.Dispose();
                Release(HeightMap);
                Release(art);
            }
        }

        private sealed partial class Painter
        {
            internal void DrawTown(TownStyle style)
            {
                if(style==TownStyle.Slip)
                {
                    DrawTownGoods(style);
                    DrawSlip();
                    return;
                }
                if(style==TownStyle.DrownedLedger)
                {
                    DrawTownGoods(style);
                    DrawArchive();
                    return;
                }
                if(style==TownStyle.Sumphold)
                {
                    DrawTownGoods(style);
                    DrawShipyard();
                    return;
                }
                if(style==TownStyle.Tine)
                {
                    DrawTownGoods(style);
                    DrawTine();
                    return;
                }
                if(style==TownStyle.Cinderhold)
                {
                    DrawTownGoods(style);
                    DrawShift();
                    return;
                }
                if(style==TownStyle.Posy)
                {
                    DrawTownGoods(style);
                    DrawPosy();
                    return;
                }
                if(style==TownStyle.Marrowstye)
                {
                    DrawTownGoods(style);
                    DrawMarrowstye();
                    return;
                }
                if(style==TownStyle.Quillhold)
                {
                    DrawTownGoods(style);
                    DrawQuillhold();
                    return;
                }
                if(style==TownStyle.Tally)
                {
                    DrawTownGoods(style);
                    DrawTally();
                    return;
                }
                DrawTownGround(style);
                DrawTownWalls(style);
                DrawTownGoods(style);
                if(style==TownStyle.Sill)
                {
                    DrawSill();
                    CurrentLight();
                    SillBoughs();
                }
                else if(style==TownStyle.Gantry) DrawGantry();
            }
        }
    }
}
