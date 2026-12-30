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
            // A rough triangular stack. A narrow strip of faded madder is
            // pinned under the cap, folded across one stone by the wind.
            int side=v==1?1:0;
            FloatStone(0,17,15,false);
            FloatStone(3-side,13,11+side,true);
            FloatStone(2-side,9,13-side,false);
            Row(2-side,11,5,0xcd885f);
            Row(4-side,12,4,0xa16152);
            P(2-side,12,Basalt);

            const int cloth=0xc44a44, edge=0xfe8c59, fold=0x862c45;
            int tip=v==2 ? 13 : v==3 ? 11 : 14;
            Plane(Prune,6,9,11,8,tip,10,tip+1,15,13,14,12,16,10,12,6,10);
            Plane(fold,7,10,11,8,tip-1,11,tip,13,12,14,10,11);
            Line(7,9,11,9,cloth);
            Line(11,9,tip-1,12,cloth);
            Line(10,9,tip-2,12,edge);
            P(tip,13,edge);
            if (v==2) P(13,15,cloth);
            if (v==3) Row(12,15,3,Rust);
            int x=5-side;
            FloatStone(x,5,11+side,true);
            P(x,8,0);
            P(4,17,Basalt);
            Row(5,15,5,0xc08266);
            P(4,16,0xb4755a);
            Line(3,19,6,18,0xaa6959);
            Row(11,20,2,0x64374b);
            P(x+1,6,Basalt);
            P(x+2,5,0xffdc8e);
            Row(2,20,3,0x60384a);
            Row(1+side,21,3,Basalt);
            P(9,20,Basalt);P(14,20,Iron);
        }
    }
}
