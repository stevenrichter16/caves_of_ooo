using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // The same full-body construction is used in the blocking studies
        // and in the combat strip. Feet stay planted around the tile's pivot.
        void BoneJoint(int x1,int y1,int x2,int y2,int lit)
        {
            Line(x1-1,y1,x2-1,y2,Hollow);
            Line(x1+1,y1,x2+1,y2,Hollow);
            Line(x1,y1-1,x2,y2-1,Hollow);
            Line(x1,y1+1,x2,y2+1,Hollow);
            Line(x1,y1,x2,y2,lit);
            P(x1,y1,OldBone);
        }

        void ReadyBones(int x,int y,int lean,int squat,int spread,int elbowX,int elbowY,int handX,int handY,
            int tipX,int tipY,bool helm,bool above=false)
        {
            int pelvis=x+6+lean/2,knee=y+17+squat/2;
            int rib=x+4+lean, chest=y+10+squat;
            int back=x+3-spread, foot=x+10+spread;
            BoneJoint(pelvis,y+15+squat/2,back+1,knee,OldBone);
            BoneJoint(back+1,knee,back,y+20,DryBone);
            Relic(back-2,y+20,".#do#","#bddb#",".####.");
            BoneJoint(pelvis+1,y+15+squat/2,foot,knee,DryBone);
            BoneJoint(foot,knee,foot,y+21,OldBone);
            Relic(foot-1,y+20,"#do#..","#bdwb#","#####.");
            BoneJoint(rib+1,chest,pelvis,y+16,DryBone);
            BoneJoint(rib+1,chest+1,rib-3,chest+2,OldBone);
            BoneJoint(rib-3,chest+2,x+1,chest+5,DryBone);
            Relic(x-1,chest+4,".###.","#ddb#",".obo.");
            Relic(pelvis-3,y+14+squat/2,".#####.","#bwdwd#",".#o#o#.");
            Relic(rib-2,chest,".######.","#dwddwd#","#bo#o#b#",".#dwwb#.","..#ob#..","..#db#..");
            void Forearm()
            {
                BoneJoint(rib+4,chest+1,x+elbowX,y+elbowY,DryBone);
                BoneJoint(x+elbowX,y+elbowY,x+handX,y+handY,Fang);
                EdgeOfBone(x+handX,y+handY,x+tipX,y+tipY);
            }
            if(above) Forearm();
            IronBrow(x+lean,y+squat,helm);
            if(!above) Forearm();
        }

        internal void CutAt(int dx,int dy,int pose,bool helm,bool through=true)
        {
            Clear();
            int x=(width-16)/2,y=(height-24)/2;
            bool side=dx!=0;
            bool reach=pose==1, high=pose==2;
            if(pose==0)
                ReadyBones(x,y,0,2,0,7,15,10,16,15,21,helm);
            else if(!through && (reach || high))
            {
                // A checked swing glances across the gap. Keep the point
                // clear of the receiving body, even along a diagonal.
                if(dy>0)
                    ReadyBones(x,y,1,high?1:2,0,9,15,12,17,high?15:13,high?22:24,helm);
                else if(dy<0)
                    ReadyBones(x,y,0,0,0,11,11,12,8,high?9:14,high?-1:0,helm,true);
                else
                    ReadyBones(x,y,1,high?0:1,0,10,14,12,high?10:13,high?14:17,high?2:8,helm);
            }
            else if(reach || high)
            {
                int targetX=side ? (dy==0?22:19) : 9;
                int targetY=dy<0 ? -6:dy>0 ? 29:12;
                int handX=side?13:12;
                int handY=dy<0 ? 4 : dy>0?19:14;
                int low=dy<0?0:2;
                if(high)
                {
                    if(dy>0) {targetX+=side?1:3;targetY-=2;}
                    else if(dy<0) {targetX-=side?1:3;targetY+=1;}
                    else {targetY-=5;targetX--;}
                    handY-=dy==0?2:1;
                    if(dy==0)low--;
                }
                int elbow=dy==0?15:dy<0?9:16;
                ReadyBones(x,y,side?2:1,low,0,side?11:10,elbow,handX,handY,
                    targetX,targetY,helm,dy<0);
            }
            else if(pose==3 && dy>0)
                ReadyBones(x,y,1,2,0,10,15,13,15,18,21,helm);
            else if(pose==3)
                ReadyBones(x,y,1,0,0,11,12,13,9,16,1,helm);
            else GateKeeper(x,y,helm);
            if(dx<0) for(int v=0;v<height;v++)Array.Reverse(Pixels,v*width,width);
        }

        void EdgeOfBone(int x,int y,int tx,int ty)
        {
            int dx=tx-x,dy=ty-y;
            int l=Math.Max(1,Math.Max(Math.Abs(dx),Math.Abs(dy)));
            int u=dy==0 ? 0 : dy>0 ? 1:-1;
            int v=dx==0 ? 0 : dx>0 ? -1:1;
            if(Math.Abs(dx)*2<Math.Abs(dy))v=0;
            if(Math.Abs(dy)*2<Math.Abs(dx))u=0;
            if(v>0 || v==0 && u>0) {u=-u;v=-v;}
            int m=x+dx*2/3, n=y+dy*2/3;
            Plane(Hollow,x-u,y-v, m-2*u,n-2*v,tx,ty, m+u,n+v,x+2*u,y+2*v);
            Line(x-u,y-v,m-u,n-v,OldBone);
            Line(x,y,m,n,DryBone);
            Line(x+u,y+v,m,n,Fang);
            Line(m,n,tx-dx/l,ty-dy/l,Fang);
            // Keep the fist below a dark wrapped grip. The blade needs an
            // unbroken pale edge beyond the hand, including in profile.
            int cutX=x+(int)Math.Round(3.0*dx/l), cutY=y+(int)Math.Round(3.0*dy/l);
            Line(cutX,cutY,m,n,Fang);
            Line(cutX-u,cutY-v,m-u,n-v,DryBone);
            Line(cutX-2*u,cutY-2*v,cutX+2*u,cutY+2*v,Hollow);
            P(cutX,cutY,Oxide);
            P(cutX+u,cutY+v,Nail);
            Relic(x-2,y-1,".###.","#dwd#","#bdo#",".###.");
        }
    }
}
