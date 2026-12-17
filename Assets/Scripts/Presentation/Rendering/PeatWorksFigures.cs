using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // These small, hand-authored poses use the same 16 x 24 cell and baseline as
    // the opening actors. The player's hood stays gold at every light level.
    internal sealed class PeatWorksFigures : IDisposable
    {
        private static readonly string[] Hood =
        {
            "......####......",
            ".....#fffg##....",
            "....#fyygyyg#...",
            "...#gyyggfffg#..",
            "...#gyge#####g#.",
            "..#ege##kkkk##..",
            "..#eg#kkkfkfk#..",
            "..#ee#kkkfkfk#..",
            ".#gee##kkkk##...",
            ".#beergffffg#...",
            "..#brroooorr#...",
            ".#bb#grrregg#...",
            ".#fb#gyge#yg#...",
            ".#bb#ege#gyg##..",
            ".#bb#ee#fyyg#b#.",
            "..##ege#bbbfb#..",
            "..#egg#fg#g#e#..",
            "..#ege#yygge##..",
            ".#eeg#ggbeeg#...",
            ".####bbb#bb##...",
            "....#kb#.#bk#...",
            "....#eb#.#be##..",
            "....####.#####..",
            "................"
        };

        // Weight on the near foot, then the far foot. Arm and cape lift together.
        private static readonly string[] Stride =
        {
            "..#eg#gyygeg#...",
            ".#egg#ggbege#...",
            ".#eb#b##bbb##...",
            ".###bk#.##bb#...",
            "...#bb#...#eb##.",
            "..####....#####.",
            "................"
        };
        private static readonly string[] Step =
        {
            "...#ee#yyge##...",
            "..#ee#gggee#....",
            "..###bbb#bb#....",
            ".....#kb#b#.....",
            ".....#bb###.....",
            ".....#####......",
            "................"
        };

        private static readonly string[] Maw =
        {
            "...###....###...",
            "..#oor####roo#..",
            "..#f#fgooogf#f#.",
            ".#rg#grorryg#g#.",
            ".#borrrbbrroob#.",
            ".#rbkkk##kkkbr#.",
            "#oo#fkkffkkf#oo#",
            "#or#kdkddkdk#ro#",
            "#rb#dfddddfd#br#",
            "#bo#rrroorrr#ob#",
            "#orbgffyyffgbrb#",
            ".#r#gggeeegg#r#.",
            ".#b#b######b#b#.",
            "#yrr#......#rry#",
            ".#.#........#.#."
        };

        private static readonly string[] Bands =
        {
            "........####....",
            ".......#ooyr#...",
            "......#rgrfo##..",
            "......#bobkkk#..",
            "......#erfff#rr.",
            "......#gg##...r.",
            ".....#foe#......",
            ".....#ffb#......",
            ".....#ro#.......",
            "..###borb###....",
            ".#ogr#ff#rro##..",
            "#rrfo#brbgfyoo#.",
            "#bgfooorgfrrbo#.",
            ".##berrrbe##eb#.",
            "...######...##.."
        };

        private static Color32 Ink(char symbol)
        {
            int color = symbol switch
            {
                '#' => 0x10111d, 'k' => 0x221829, 'b' => 0x55302a,
                'e' => 0x95522d, 'g' => 0xd78a30, 'y' => 0xffca48,
                'f' => 0xffedac, 'o' => 0xf05d2f, 'r' => 0xb22f2c,
                'd' => 0x702038, _ => 0
            };
            return new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
        }

        internal static void Draw(Color32[] pixels,int width,int slot,int body,int pose)
        {
            int columns=width/16, left=(slot%columns)*16, bottom=slot/columns*24;
            void Dot(int x,int y,char c)
            {
                if ((uint)x<16 && (uint)y<24 && c!='.')
                    pixels[(bottom+23-y)*width+left+x]=Ink(c);
            }
            var rows=body==1 ? Maw : body==2 ? Bands : Hood;
            for(int row=0;row<rows.Length;row++)
            {
                int y=row+(body==0?0:23-rows.Length);
                var line=rows[row];
                int dx=0;
                if(body==0)
                {
                    if(pose==1 && row>=17) line=Stride[row-17];
                    if(pose==2)
                    {
                        if(row>=17) line=Step[row-17];
                        else y++;
                    }
                    if(pose==3) dx=row<12?1:row>=18?-1:0;
                    if(pose==4 && row<15) { dx=-1; y+=2; }
                }
                for(int x=0;x<line.Length;x++) Dot(x+dx,y,line[x]);
            }
            if(body==0 && pose==3)
            {
                for(int x=9;x<=15;x++)
                {
                    Dot(x,11,'#');Dot(x,12,x<12?'g':'b');Dot(x,13,'#');
                }
                Dot(13,11,'y');Dot(14,11,'f');Dot(15,11,'f');
                Dot(1,8,'r');Dot(2,9,'o');Dot(3,9,'o');
            }
            if(body==0 && pose==4)
            {
                Dot(10,3,'o');Dot(12,5,'f');Dot(14,4,'r');
            }
        }

        private readonly Texture2D sheet;
        private readonly Sprite[] poses = new Sprite[5];
        internal EntityVisualAsset Traveler { get; }
        internal PeatWorksFigures()
        {
            var pixels=new Color32[80*24];
            for(int pose=0;pose<poses.Length;pose++) Draw(pixels,80,pose,0,pose);
            sheet=new Texture2D(80,24,TextureFormat.RGBA32,false)
            {
                name="Peat Works traveler", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            for(int i=0;i<poses.Length;i++)
            {
                var sprite=Sprite.Create(sheet,new Rect(16*i,0,16,24),new Vector2(.5f,0),
                    16,0,SpriteMeshType.FullRect);
                sprite.hideFlags=HideFlags.HideAndDontSave;
                sprite.name="Peat Works traveler " + i;
                poses[i]=sprite;
            }
            Traveler=new EntityVisualAsset(new EntityVisualDefinition
            {
                ID="peatworks.motion.Player", Blueprints=new[]{"Player"},
                FrameWidth=16, FrameHeight=24, PixelsPerUnit=16, PivotX=.5f, PivotY=0,
                IdleFrames=1, WalkFrames=2, AttackFrames=2, HurtFrames=2, CastFrames=0,
                MoveDuration=.10f, AttackDuration=.16f, HurtDuration=.14f
            },poses[0],poses[1],poses[2],poses[3],poses[4]);
        }

        public void Dispose()
        {
            foreach(var pose in poses) Release(pose);
            Release(sheet);
        }

        private static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
