using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // Two high, out-of-frame shapes. Both are properties of the wood
        // overhead. Neither casts from a possibly hidden thing on the ground.
        // The underside of a shelf makes a curved, interrupted comb. The
        // awns of a seed head release one at a time along an old field edge.
        void PleatedRoof(GrovelandsCompositionPlan p)
        {
            bool broken=Clearing.w==1;
            int side=p.Facing;
            int cx=(int)Clearing.x+side*(broken ? 193 : 59);
            int cy=(int)Clearing.y;
            int count=broken ? 12 : 21;
            var foot=new Vector2(cx+side*39,cy-302);
            for(int i=0;i<count;i++)
            {
                float t=(i+.38f+N(28)*.01f)/count, s=(t-.46f)*2;
                float y=cy-56-s*s*129+s*28+N(17);
                var start=foot+new Vector2(side*74*s,0);
                var end=new Vector2(cx+side*(s*315+13),y);
                // Fan outward. Thin channels of sun survive between the
                // dark ribs, widening where one has broken away.
                Vector2 bow=new(-side*31*s,7+s*17);
                float w=broken ? 10 : 15;
                if (i==3 || i==count-5 || N(10)==0)
                {
                    end=Vector2.Lerp(start,end,.41f+N(35)*.01f);
                    w*=.55f;
                }
                Blade(start,end,bow,8,w,2+N(7),(byte)(176+N(72)));
                if (broken || i==0 || i==count-1 || N(4)==0) continue;
                var off=new Vector2(side*13,0);
                Blade(Vector2.Lerp(start,end,.45f)+bow+off*.55f,end+off+Vector2.down*N(19),
                    new Vector2(2,-3),1,3.5f,.4f,(byte)(56+N(66)));
            }
            if (!broken)
            {
                // A second rim enters low, with one arm left open for play.
                var root=new Vector2(cx-side*348,cy+265);
                for(int i=0;i<8;++i)
                {
                    var end=new Vector2(cx-side*(357-28*i),cy+88+4*i*i+N(18));
                    Blade(root+new Vector2(side*14*i,0),end,new Vector2(side*11,0),11,18,3,(byte)(182+N(60)));
                }
            }
        }

        void Windrows(GrovelandsCompositionPlan p)
        {
            bool straight=Clearing.w==1;
            int side=p.GetBed(0).X<p.FocalX ? 1 : -1;
            int count=straight ? 4 : 7;
            int x=(int)Clearing.x, y=(int)Clearing.y;
            var root=new Vector2(x+side*(straight ? 322 : 240),y+236);
            for(int i=0;i<count;i++)
            {
                var start=root+new Vector2(side*i*16,N(21));
                var end=new Vector2(x+side*((straight ? 81 : 15)+i*52+N(27)),
                    y-(straight ? 30 : 115)-N(110));
                SeedHead(start,end,-side*(19+N(25)),(byte)(191+N(59)));
            }
            if (!straight) return;
            // One much more distant head high on the far side. The lane
            // has room to breathe all the way into the second clearing.
            var a=new Vector2(x-side*400,y+23);
            SeedHead(a,new Vector2(x-side*190,y-204),side*22,174);
        }

        void SeedHead(Vector2 start, Vector2 end, int arc, byte inkValue)
        {
            var bend=new Vector2(arc,0);
            Vector2 At(float t) => Vector2.LerpUnclamped(start,end,t)+bend*(4*t*(1-t));
            Blade(start,end,bend,3,2,1,inkValue);
            int pairs=4+N(4);
            for (int i=0;i<pairs;i++)
            for (int sign=-1;sign<=1;sign+=2)
            {
                if (i>1 && N(6)==0) continue;
                float t=.66f+.29f*(i+(sign<0 ? .38f : 0))/pairs;
                var seat=At(t);
                var direction=(At(t+.04f)-seat).normalized;
                var normal=new Vector2(-direction.y,direction.x)*sign;
                var grain=seat+normal*(9+N(8))+direction*(13+N(15));
                var barb=grain+direction*(16+N(27))+normal*(4+N(9));
                Blade(seat,grain,normal*2,1,4+N(3),1,inkValue);
                Blade(grain,barb,normal,1.4f,.8f,.1f,(byte)(inkValue-21));
            }
        }
    }
}
