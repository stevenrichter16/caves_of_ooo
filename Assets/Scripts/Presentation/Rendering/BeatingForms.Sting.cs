using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // From the living scorpion_sand idle. Bend at the pincers and the
        // raised root. Keep the cold colour confined to eyes and barb.
        const int ShellEdge=0x2d1927, RustShell=0xbd5030, LowShell=0x71342c, LitShell=0xf69e3e,
            SunShell=0xffde86, Barb=0xabf3df, BarbShade=0x339a94;

        void Chitin(int x,int y,int xx,int yy,int lit)
        {
            Line(x-1,y,xx-1,yy,ShellEdge); Line(x+1,y,xx+1,yy,ShellEdge);
            Line(x,y-1,xx,yy-1,ShellEdge); Line(x,y+1,xx,yy+1,ShellEdge);
            Line(x,y,xx,yy,lit);
        }

        void Chela(int x,int y,int side)
        {
            Rect(x-2,y,5,3,ShellEdge);
            Row(x-1,y+1,3,LitShell);
            P(x+side,y+1,SunShell);
            P(x,y+1,RustShell);
            Chitin(x+side*2,y+1,x+side,y+3,LitShell);
            Line(x-side*2,y+2,x-side*2,y+4,ShellEdge);
            P(x-side,y+2,LitShell);
            P(x+side,y+3,SunShell);
            P(x,y+2,ShellEdge);P(x+side,y+1,LitShell);
            P(x+side*2,y+1,SunShell);P(x-side*2,y+1,LitShell);
        }

        void SandHunter(int x,int y,int lean,int press,int open,int lift)
        {
            int left=x+4+lean,top=y+7+press;
            for(int s=-1;s<=1;s+=2)
            {
                int foot=x+(s<0?1:14);
                int k=left+(s<0?1:6);
                Chitin(k,top+3,foot+s, y+10,LowShell);
                Chitin(k,top+5,foot+s, y+13,LowShell);
                P(foot,y+10,LitShell); P(foot,y+13,SunShell);
                int palm=foot-s+open*s;
                Chitin(k,top+7,palm,y+17-lift,RustShell);
                Chela(palm,y+17-lift,s);
            }
            Rect(left,top+1,8,8,ShellEdge);
            Row(left+1,top,6,ShellEdge);
            Row(left+1,top+1,6,LowShell);
            for(int i=0;i<3;i++)
            {
                Row(left+1,top+2+i*2,6,RustShell);
                Row(left+2,top+2+i*2,3,LitShell);
                Row(left+1,top+3+i*2,6,LowShell);
            }
            Row(left+1,top+8,6,RustShell);
            P(left+2,top+8,Barb); P(left+5,top+8,Barb);
            Row(left+1,top+9,6,ShellEdge); Row(left+3,top+9,2,LowShell);
            Row(left+2,top+10,4,ShellEdge);
        }

        internal void StingAt(int dx,int dy,int pose,bool through)
        {
            Clear();
            int x=(width-16)/2, y=(height-24)/2;
            bool side=dx!=0,high=pose==2;
            bool lateral=dy==0 && pose is 1 or 2;
            int lean=lateral?0:pose is 1 or 2 ? dx*2 : 0;
            int press=pose==0?1:pose==3?0:lateral?1:dy;
            SandHunter(x,y,lean,press,lateral?-1:0,pose==0?1:pose==3?0:-dy);
            if(pose==0)
                Telson(x+11,y+9,x+18,y-2,x+2,y-3,x+3,y+4);
            else if(pose==3)
                Telson(x+11,y+8,x+16,y,x,y+3,x+5,y+13);
            else if(pose>3)
                Telson(x+11,y+8,x+18,y-1,x+4,y-1,x+6,y+6);
            else
            {
                int root=x+10+lean, baseY=y+8+press;
                int tx=x+(side?8+dx*(through?13:9):high?9:7);
                if(side && !high)tx-=dx;
                if(dy>0)
                {
                    int ty=y+(through?34:24)-(high?0:2);
                    // The barb cuts past one eye and into the actual next cell.
                    int outSign=side?dx:-1;
                    if(side && through)
                    {
                        // Turn outside the number over the receiving body.
                        // Enter its cell below the word, at the crouched hood.
                        int bend=x+(dx<0?2:13);
                        // Land on the shoulder as the hood recoils. The
                        // last joint stays outside the damage number and
                        // the cold barb is already planted on first contact.
                        Telson(root,baseY,bend,y+3,bend+dx,y+26,tx+dx*(high?1:2),ty+1,true);
                    }
                    else Telson(root,baseY,root+outSign*7,y+5,tx+outSign*5,ty-8,tx,ty);
                }
                else if(dy<0)
                {
                    int ty=y-(through?6:1)+(high?0:1);
                    Telson(root,baseY,root+3,y-1,tx+(side?dx*2:-4),ty+1,tx,ty);
                }
                else
                {
                    // Plant the claws. Keep daylight between the arched
                    // hook and the shell even at full extension. A miss
                    // curls inward above the nearer claw.
                    root=x+(dx<0?10:5);
                    int rim=x+(dx<0?0:15);
                    int end=rim+dx*(through?(high?5:4):-3);
                    int endY=y+(through?(high?12:10):(high?8:6));
                    Telson(root,baseY,root-dx*3,y-2,end-dx*(through?4:1),y-2,end,endY,through);
                }
            }
        }

        // The five joints are placed on a bowed centreline. The tip arrives
        // last, in a short run of pale pixels beyond the dark socket.
        void Telson(int x,int y,int a,int b,int c,int d,int tipX,int tipY,bool glint=false)
        {
            int oldX=x,oldY=y;
            for(int i=1;i<=6;i++)
            {
                int t=6-i;
                int px=(x*t*t*t+3*a*t*t*i+3*c*t*i*i+tipX*i*i*i+108)/216;
                int py=(y*t*t*t+3*b*t*t*i+3*d*t*i*i+tipY*i*i*i+108)/216;
                if(i==6)
                {
                    Chitin(oldX,oldY,px,py,BarbShade);
                    P(px,py,Barb);
                    P(px-Math.Sign(px-oldX),py-Math.Sign(py-oldY),Barb);
                    P((oldX+px)/2,(oldY+py)/2,Barb);
                    // The point passes behind the nearer shoulder. Keep
                    // the last facet just above it visible for the hold.
                    P(oldX,oldY,glint?Barb:SunShell);
                }
                else
                {
                    Chitin(oldX,oldY,px,py,RustShell);
                    P(oldX,oldY,LowShell);
                    P((oldX+px)/2,(oldY+py)/2,i>=4?SunShell:LitShell);
                    if(i==5) P(px,py,LitShell);
                    else
                    {
                        int nx=px==oldX?1:0,ny=nx==0?-1:0;
                        P(px+nx+nx,py+ny+ny,ShellEdge);
                        P(px+nx,py+ny,i==2 || i==4?SunShell:RustShell);
                    }
                }
                oldX=px;oldY=py;
            }
        }
    }
}
