using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // Sparse over the existing sand. Keep only currently visible positions
        // between paint passes. No second walk over the terrain, no fog memory.
        readonly byte[] tracks=new byte[Zone.Width*Zone.Height];
        readonly int[] trackedCells=new int[SandPrintPart.Limit];
        int trackCount;
        Texture2D traceSheet;
        Sprite[] traceFrames;
        SeasonalStandTile[] traceTiles;

        void ReadTracks(Zone zone)
        {
            while(trackCount>0)tracks[trackedCells[--trackCount]]=0;
            if(!BeatingCompositionPlan.IsWildernessZone(zone.ZoneID))return;
            var patches=zone.GetReadOnlyEntitiesWithPart<SandPrintPart>();
            for(int i=0;i<patches.Count && trackCount<trackedCells.Length;i++)
            {
                var patch=patches[i];
                var cell=zone.GetEntityCell(patch);
                if(cell is not {Explored:true,IsVisible:true})continue;
                var sign=patch.GetPart<SandPrintPart>();
                var depth=sign.At(zone,WorldClock.CurrentTick);
                if(depth==SandPrintPart.Depth.None)continue;
                int index=cell.Y*Zone.Width+cell.X;
                int dir=(sign.DY+1)*3+sign.DX+1;
                if(dir>4)dir--;
                tracks[index]=(byte)(1+dir+(depth==SandPrintPart.Depth.Faint?8:0));
                trackedCells[trackCount++]=index;
            }
        }

        Tile TrackTile(int index)
        {
            if(!traceSheet)DrawTracks();
            return traceTiles[index];
        }

        void ReleaseTracks()
        {
            if(traceTiles!=null)foreach(var tile in traceTiles)Release(tile);
            if(traceFrames!=null)foreach(var frame in traceFrames)Release(frame);
            Release(traceSheet);
        }

        // Rows 0..7 are crisp, 8..15 are worn. Loose grains spill
        // into a fresh mark. The animal has its own shared actor sheet.
        void DrawTracks()
        {
            const int rows=16, count=5, width=W*count;
            const int umber=0x71342c, amber=0xf69e3e, edge=0xffde86;
            var pixels=new Color32[width*H*rows];
            for(int row=0;row<rows;row++)
            for(int f=0;f<(row>=8?1:count);f++)
            {
                void P(int x,int y,int c,int a=255)
                {
                    if((uint)x>=W || (uint)y>=H)return;
                    pixels[(row*H+H-y-1)*width+W*f+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)a);
                }
                int d=row%8;
                if(d>=4)d++;
                int vx=d%3-1,vy=d/3-1;
                bool worn=row>=8;
                // Staggered pairs on either side of the drag. A dark
                // scoop under a sunlit lip reads even at a distant zoom.
                for(int i=0;i<3;i++)
                {
                    int along=i*4-4;
                    for(int side=-1;side<=1;side+=2)
                    {
                        if(worn && i==0 && side<0)continue;
                        int t=along+(side>0?1:0);
                        int spread=i==1?3:2;
                        int x=7+vx*t-vy*side*spread, y=12+vy*t+vx*side*spread;
                        // A hooked pair of pits at the toe, with displaced
                        // sand on the outer edge. Leave air between strides.
                        P(x,y+1,0xffd998,worn?138:241);
                        P(x,y,0x522632,worn?155:255);
                        if(worn)continue;
                        P(x+vy*side,y-vx*side,0x793a2a);
                        P(x+vx,y+vy,0x59252a);
                        P(x-vy*side,y+vx*side,edge,183);
                    }
                }
                if(!worn)
                {
                    for(int i=-5;i<=-2;i++)P(7+vx*i,12+vy*i,umber,115);
                    if(f>0)P(2+2*f,10+f,0xffe4a3,215);
                    if(f>1)P(f*2,16-f,amber,187);
                }
            }
            traceSheet=new Texture2D(width,H*rows,TextureFormat.RGBA32,false)
            {
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                name="Stillness in the sand",hideFlags=HideFlags.HideAndDontSave
            };
            traceSheet.SetPixels32(pixels);
            traceSheet.Apply(false,true);
            traceTiles=new SeasonalStandTile[rows];
            traceFrames=new Sprite[rows*count];
            for(int row=0;row<rows;row++)
            {
                int start=row*count;
                bool still=row>=8;
                var tile=traceTiles[row]=ScriptableObject.CreateInstance<SeasonalStandTile>();
                tile.hideFlags=HideFlags.HideAndDontSave;
                tile.flags=TileFlags.None;tile.colliderType=Tile.ColliderType.None;
                tile.name=(still?"Worn tracks ":"Fresh tracks ")+(row%8);
                for(int f=0;f<(still?1:count);f++)
                {
                    var sprite=Sprite.Create(traceSheet,new Rect(f*W,row*H,W,H),new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
                    sprite.name=tile.name+" "+f;sprite.hideFlags=HideFlags.HideAndDontSave;
                    traceFrames[start+f]=sprite;
                }
                tile.sprite=traceFrames[start];
                if(still)continue;
                tile.speed=7f;
                tile.breeze=System.Array.ConvertAll(new[]{0,0,0,1,2,3,4,0,0,0,0,0,0},i=>traceFrames[start+i]);
            }
        }
    }
}
