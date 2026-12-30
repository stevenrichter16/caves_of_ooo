namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Human work has horizontal bedding and rounded fieldstones.
        // No metal handle, upright spout or the turquoise of the jar.
        void FloatStone(int x,int y,int t,bool pale)
        {
            int w=t-x;
            Plane(Basalt,x,y+2,x+2,y,t-1,y,t,y+2,t-1,y+4,x+2,y+4,x,y+3);
            Plane(pale?0xa67964:0x825159,x+1,y+2,x+2,y+1,t-2,y+1,t-1,y+2,t-2,y+3,x+2,y+3);
            Row(x+2,y,w-2,pale?0xf4c47c:0xc9805f);
            Row(x+1,y+1,w-2,pale?0xd39868:0xb26c58);
            Row(x+1,y+2,w/2,pale?0xbf8261:0x9d5851);
            P(x+2,y+1,pale?0xffdd9a:0xdd985c);
            P(t-1,y+2,0x74414c);
        }

        internal void WayCairn(int v)
        {
            Clear();
            // A broad foot, a pair of offset fieldstones and a thin cap.
            // Keep the shadow under the slab, away from the bright edge.
            bool low=v==1;
            int top=low?10:v==2?6:7;
            int left=v==2?3:v==3?5:4;
            int right=v==2?11:13;
            FloatStone(0,17,15,false);
            FloatStone(low?1:3,13,low?13:12,true);
            Row(5,15,5,0xc08266);
            P(4,16,0xb4755a);
            Line(3,19,6,18,0xaa6959);
            Row(11,20,2,0x64374b);
            if(!low)
            {
                int a=v==3?4:2;
                FloatStone(a,9,v==2?13:12,false);
                Row(a+1,11,4,0xd68960);
                Row(a+2,12,3,0xa16152);
            }
            if(v==3)
            {
                Line(6,17,8,21,Basalt);
                Line(5,18,6,19,0xc8835e);
            }

            // A short faded ribbon hangs straight from the joint.
            int tie=v==2 ? 4:10;
            int end=top+7;
            Rect(tie-1,top+2,4,5,Basalt);
            Rect(tie,top+3,2,4,0xb23f40);
            Rect(tie,top+3,1,3,0xeb5841);
            Row(tie,top+3,2,0xff8d5f);
            P(tie,end,0x922f42);
            P(tie+2,end-1,0x922f42);
            P(tie+1,end-1,Basalt);
            Plane(Basalt,left-1,top+2,left+1,top-1,right-2,top-1,right,top+1,right-1,top+2);
            Row(left+1,top-1,right-left-2,0xe9aa72);
            Row(left,top,right-left,0xc8835e);
            Row(left,top+1,right-left,0x9c6051);
            Row(left+1,top-1,3,0xffd58e);
            Row(left,top,3,0xe9aa72);
            if(v==2 || low) Row(left+3,top-2,3,0xe9aa72);
            Row(2,20,3,0x60384a);
            Row(1,21,3,Basalt); P(9,20,Basalt); P(14,20,Iron);
        }
    }
}
