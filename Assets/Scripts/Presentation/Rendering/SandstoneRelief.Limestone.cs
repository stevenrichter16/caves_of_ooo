using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class SandstoneRelief
    {
        sealed partial class Painter
        {
            static readonly Color32 Pearl=C(0xf6e6b3), Bone=C(0xc4ba95), ChalkGrey=C(0x8a9084),
                Flint=C(0x606972), PoolGrey=C(0x424856), Slate=C(0x2f303f);

            // Broad water stains follow the bed rather than repeating on each tile.
            void Chalk(int ox,int oy)
            {
                const float turn=2*Mathf.PI;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int i=ox+x, j=oy+y;
                    float u=i*turn/(12*W), v=j*turn/(12*H);
                    float flow=2*v+Mathf.Sin(u*2+v)+.36f*Mathf.Cos(u*5-v*2);
                    float k=Mathf.Sin(flow)+.44f*Mathf.Sin(3*u+v)+.26f*Mathf.Sin(2*flow);
                    int sand=Salt(i/3,j);
                    int d=(int)(k*2.4f)*3+(sand%11==0?3:0);
                    if(k<-.60f && k>-.69f && sand%5!=1) d+=6;
                    if(Salt(i/5,j/2)%48==3 && i%5<2) d+=j%2==0?-10:12;
                    Dot(x,y,new Color32((byte)(63+d),(byte)(74+d),(byte)(80+d/2),255));
                }
            }

            // Lip heights, one row per rock profile.
            static readonly byte[,] Lips =
            {
                {6,6,7,8,9,9,8,8,7,6,6,5,5,5,5,6},
                {6,5,5,5,5,6,6,6,6,7,8,8,8,7,6,6},
                {6,6,6,7,8,8,9,10,10,10,10,9,8,7,6,6},
                {6,7,6,6,5,5,4,4,4,5,5,6,6,7,7,6}
            };

            // Joined ledges have an unbroken cap. A free wall face exposes the
            // scalloped ribs left by drips, with a dark recess under the lip.
            void FlutedFace(int m,int v)
            {
                bool left=(m&West)==0,right=(m&East)==0,top=(m&North)==0,face=(m&South)==0;
                for(int x=0;x<W;x++)
                {
                    // Uneven curtains with a few broken ends. They meet at a
                    // common height at the edges of the cell.
                    int rib=(x+v*3)%(v==1?9:7);
                    int lip=Lips[v,x];
                    int cut=13+Salt(x/3,v)%7;
                    for(int y=0;y<H;y++)
                    {
                        var c=Ink;
                        int f=y-lip;
                        if((x==0 && left) || (x==15 && right) || (y==0 && top)) c=Ink;
                        else if(!face || f<0)
                        {
                            c=Salt(x/4+v,y/4)%5==1 ? C(0x535860) : PoolGrey;
                            if((y+v*5+x/5)%17==3 && x>3 && x<12) c=Flint;
                            if(Salt(x,y+v*7)%39==1) c=ChalkGrey;
                            int scallop=(y+3*v)%8;
                            if(left && x<3) c=x==1?Bone:scallop<3?ChalkGrey:Flint;
                            if(right && x>=12) c=x==12?ChalkGrey:x==13?Flint:Slate;
                            if(top && y==1) c=ChalkGrey;
                            if(top && y==2 && x>3 && x<12) c=Slate;
                        }
                        else if(y>=22) c=Ink;
                        else if(f==0) c=rib<4 && v!=3 ? Pearl : Bone;
                        else if(f==1) c=ChalkGrey;
                        else if(f<=3 && rib>2) c=Slate;
                        else if(y==21 || y>cut && rib>3) c=Slate;
                        else if(y==cut && v!=2) c=Flint;
                        else if(y>cut && v!=2) c=rib==1?Flint:PoolGrey;
                        else if(rib==0) c=PoolGrey;
                        else if(rib<=2) c=f<7?Bone:ChalkGrey;
                        else c=rib<5 ? Flint : PoolGrey;
                        if(face && y==18 && rib<3 && x>0 && x<15) c=Flint;
                        Dot(x,y,c);
                    }
                }
            }

            void Flowstone(int v)
            {
                Foot(7,21,7);
                void Rib(int center,int tip,int length)
                {
                    for(int i=0;i<length;i++)
                    {
                        int y=tip+i, r=1+i*4/length;
                        Run(center-r,y,2*r+1,Ink);
                        Run(center-r+1,y,r,Bone);
                        Run(center+1,y,r-1,Flint);
                        if(i<4 || i%6==2) Dot(center-r+1,y,Pearl);
                        if(r>2) Dot(center,y,ChalkGrey);
                    }
                    Run(center-3,tip+length,7,Ink);
                }
                Rib(11-v,10+v,9-v);
                Rib(6+v,2+v,18-v);
                Run(2,21,12,Slate);
                Run(4,20,4,Flint);
                Dot(10,19,Bone);
            }

            void OrePocket()
            {
                Foot(7,20,7);
                for(int y=8;y<=20;y++)
                {
                    int lip=y<10?4:y<12?2:y>=19?3:1;
                    Run(lip,y,W-2*lip,Ink);
                    if(y!=20) Run(lip+1,y,W-2*lip-2,y<12 ? Flint : Slate);
                }
                Run(4,9,6,ChalkGrey);
                Run(2,12,4,PoolGrey);
                Run(4,13,8,Ink);
                Run(3,15,5,Rust);Run(4,14,3,Sun);Run(5,14,2,EdgeLight);
                Run(8,12,5,Rust);Run(9,11,3,Sun);Dot(10,11,Pearl);
                Run(9,17,3,Sun);Dot(9,16,EdgeLight);
                Run(3,18,3,Flint);Run(5,19,5,PoolGrey);
            }
        }
    }
}
