using System;

namespace CavesOfOoo.Core
{
    public sealed partial class SoddenCompositionPlan
    {
        public const string ReedFormKey="Sodden.ReedForm";

        // Fixed appearance of a clump, independent of fog, liquid level
        // and other owners. Untagged plants keep their original artwork.
        internal int ReedForm(int x,int y)
        {
            // Offset the edges of neighboring patches. A whole rectangular
            // stand in flower reads as planted rows from the opposite bank.
            int eddy=Roll(x,y,179);
            int group=Hash(worldX*20+(x+eddy%3)/4,worldY*9+(y+eddy%2)/3,181)%3;
            if (eddy<24) return 0;
            if (eddy<44) return 2;
            return group;
        }

        // Reeds are walkable. Real mire shapes the dry walk and only the
        // woven screens occlude it. There is no trail painted on the grass.
        private void ComposeReedMaze()
        {
            bool diagonal=Math.Abs(WestY-EastY)>=6;
            int sign=WestY>=12 ? 1 : -1;
            int west=13+Hash(worldX,worldY,151)%5, east=63+Hash(worldX,worldY,157)%5;
            int innerWest=28+Hash(worldX,worldY,163)%5, innerEast=48+Hash(worldX,worldY,167)%5;
            int Line(int x) => WestY+(int)Math.Round((EastY-WestY)*x/79.0);
            int left=12+sign*4, right=12-sign*4;
            if (diagonal)
            {
                // The valley floor is open from one gate to the other. The
                // side exits cross the ribbons of water at different depths.
                Route(0,WestY,79,EastY);
                Route(40,12,40,Line(40));
                int n=Math.Clamp(NorthX+sign*5,13,66), s=Math.Clamp(SouthX-sign*5,13,66);
                Route(NorthX,0,n,Line(n));
                Route(SouthX,24,s,Line(s));
            }
            else
            {
                // Four alternating fingers. Pass around each rounded end.
                Route(0,WestY,west,left);
                Route(west,left,innerWest,right);
                Route(innerWest,right,40,12);
                Route(40,12,innerEast,left);
                Route(innerEast,left,east,right);
                Route(east,right,79,EastY);
                Route(NorthX,0,sign>0 ? innerWest : innerEast,8);
                Route(SouthX,24,sign>0 ? innerEast : innerWest,16);
                Rise(innerWest,right,5,3);
                Rise(innerEast,left,5,3);
            }
            Route(40,12,FocalX,FocalY);
            Rise(40,12,6,3);

            // Remains of a hunter's blind on the bank. Keep the short return
            // on the water side and a dry space to work the timber beside it.
            int bank=diagonal ? (EastY>WestY ? 1 : -1) : sign;
            Blind(-1,bank,diagonal ? 4 : 6);
            if (diagonal) Blind(1,-bank,3);
            void Blind(int dx,int dy,int length)
            {
                for (int inset=3; inset<=14; inset++)
                {
                    int x=40+dx*inset;
                    int y=(diagonal ? Line(x) : 12)+dy*3;
                    int tip=x+dx*(length-1);
                    bool clear=true;
                    for (int i=0; i<=length+1; i++)
                        if (approach[x+dx*i,y] || approach[x+dx*i,y+dy]) clear=false;
                    if (!clear || y+dy<2 || y+dy>22) continue;
                    int apron=y-2*dy;
                    Route(x,apron,40,12);
                    Route(x,apron,tip+dx*2,apron);
                    for (int i=0; i<length; i++) objects[x+dx*i,y]="VineWall";
                    objects[tip,y+dy]="VineWall";
                    objects[tip+dx*2,y]="DeadTree";
                    return;
                }
            }

            double level=Condition=="high water" ? .45 : Condition=="receding water" ? -.3 : 0;
            // A band of grass between parallel channels, or broad vertical
            // inlets with unequal reaches. Stems grow together at their lips.
            if (diagonal)
            {
                for (int side=-1; side<=1; side+=2)
                for (int x=4; x<=75; x++)
                {
                    double t=(x-40-side*5)/31.0;
                    if (Math.Abs(t)>=1) continue;
                    double mid=WestY+(EastY-WestY)*x/79.0+side*(5.8+1.6*Math.Sin(x*.19+phase+side));
                    double size=(2.15+level+.7*Math.Cos(x*.23+phase))*Math.Sqrt(1-t*t*t*t);
                    for (int y=2; y<=22; y++)
                        Margin(x,y,Math.Abs(y-mid)-size,2.35+1.3*Math.Sin(x*.35+side));
                }
            }
            else
            {
                Inlet(west,-sign,14);
                Inlet(innerWest,sign,11);
                Inlet(innerEast,-sign,12);
                Inlet(east,sign,15);
            }

            void Inlet(int anchor,int side,int depth)
            {
                for (int k=0; k<depth; k++)
                {
                    int y=12+side*(10-k);
                    double t=k/(double)depth;
                    double mid=anchor+3.8*Math.Sin(t*4+phase+anchor*.7)+.8*Math.Cos(k*.7);
                    double size=(5.1+level+1.1*Math.Sin(y*.72+phase+anchor))*Math.Sqrt(1-t*t*t)*Math.Min(1,(k+2)*.33);
                    for (int x=anchor-14; x<=anchor+14; x++)
                        Margin(x,y,Math.Abs(x-mid)-size,3.9+1.5*Math.Cos(t*8+anchor));
                }
            }

            void Margin(int x,int y,double distance,double fringe)
            {
                if (x<2 || x>77 || approach[x,y] || objects[x,y] is "VineWall" or "DeadTree") return;
                if (distance<=0) wet[x,y]=true;
                else if (distance<fringe) objects[x,y]="Reeds";
            }

            // Keep water in two-cell-wide groups. In a narrow pinch the
            // rushes take over instead of leaving an isolated hazardous tile.
            for (int y=2; y<=22; y++)
            for (int x=2; x<=77; x++)
            {
                if (!wet[x,y]) continue;
                objects[x,y]="Reeds";
                if (wet[x-1,y] && wet[x,y-1] && wet[x-1,y-1])
                    objects[x,y]=objects[x-1,y]=objects[x,y-1]=objects[x-1,y-1]="MirePool";
            }
            for (int y=2; y<=22; y++)
            for (int x=2; x<=77; x++)
                wet[x,y]=objects[x,y]=="MirePool";

            RepairOpenPockets();
            for (int y=2; y<=22; y++)
            for (int x=2; x<=77; x++)
            {
                if (objects[x,y]=="Reeds" && objects[x-1,y]!="Reeds" && objects[x+1,y]!="Reeds"
                    && objects[x,y-1]!="Reeds" && objects[x,y+1]!="Reeds") objects[x,y]=null;
            }
        }
    }
}
