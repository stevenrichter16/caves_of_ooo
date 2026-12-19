using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksFigures
    {
        // One row on the existing traveler sheet. The climbing pack hangs
        // below the scarf. On descent, the leading heel reaches down first.
        internal const int StairRow=ResidentCount+1;
        static readonly string[] Back =
        {
            "......####......",
            "....##gffyg#....",
            "...#gyyygyyg#...",
            "..#gyygggyyge#..",
            "..#gygggeggge#..",
            "..#gegggegege#..",
            "..#geeeggegee#..",
            "...#beeegeeb#...",
            "...#rbbeebbrr#..",
            "..#groorrrrog#..",
            "..#ge#bbbb#eg#..",
            ".#geb#eeee#beg#.",
            ".#ye#esgges#ey#.",
            ".#ge#bbbbbb#eg#.",
            ".#eb#eeffee#be#.",
            ".#fb#beeeeb#bf#.",
            "..#eg######ge#..",
        };
        static readonly string[] Front =
        {
            "......####......",
            "....##gyffg#....",
            "...#gyyyyyyg#...",
            "..#gyggggyyyg#..",
            "..#ge######gg#..",
            "..#g#kkkkkk#g#..",
            "..#e#kfkkfk#e#..",
            "..#e#kfkkfk#e#..",
            "..#be#kkkk#eb#..",
            "...#goofforg#...",
            "..#brroooorrb#..",
            "..#gegrrrgegge#.",
            ".#yg#yygegy#gy#.",
            ".#ge#yggeyy#eg#.",
            ".#ee#eeggeeg#e#.",
            ".#bf#bbffbb#fb#.",
            "..##gyygegyg##..",
        };
        static readonly string[] Planted =
        {
            "..#geyggggygge#.",
            "..#eegeegeege#..",
            "..###bb##bb###..",
            "....#kb##bk#....",
            "...#beb##beb#...",
            "...##########...",
            "................"
        };
        static readonly string[] Climb =
        {
            "..#ggygeegygee#.",
            "..##bbb#geege#..",
            "...#keb##bb##...",
            "...#####.bk#....",
            "........#be#....",
            "........####....",
            "................"
        };
        static readonly string[] Descend =
        {
            "..#eyggggygege#.",
            "...#ggee#bb###..",
            "...##bb##be#....",
            "....#ek#####....",
            "...#bgeb#.......",
            "...######.......",
            "................"
        };

        internal Sprite StairPose(bool up,bool stride) => poses[StairRow*PoseCount+(up ? 2 : 0)+(stride ? 1 : 0)];

        static void DrawStairs(Color32[] pixels,int width)
        {
            for(int i=0;i<4;i++)
            {
                bool up=i>=2, stride=(i&1)!=0;
                var coat=up ? Back : Front;
                var boots=!stride ? Planted : up ? Climb : Descend;
                for(int y=0;y<24;y++)
                {
                    var row=y<coat.Length ? coat[y] : boots[y-coat.Length];
                    for(int x=0;x<16;x++)
                        if(row[x]!='.') pixels[(StairRow*24+23-y)*width+i*16+x]=Ink(row[x]);
                }
            }
        }

        void BuildStairs()
        {
            for(int i=0;i<4;i++)
            {
                var pose=Sprite.Create(sheet,new Rect(16*i,24*StairRow,16,24),new Vector2(.5f,0),
                    16,0,SpriteMeshType.FullRect);
                pose.name=(i>=2 ? "Ascent " : "Descent ")+(i%2==0 ? "planted" : "stride");
                pose.hideFlags=HideFlags.HideAndDontSave;
                poses[StairRow*PoseCount+i]=pose;
            }
        }
    }
}
