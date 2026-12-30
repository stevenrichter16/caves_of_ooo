using System;
using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    // Only an accepted foreground crest can read the upper pigment band.
    // The fog, ordinary ground, changed walls and optional preview cannot.
    internal sealed class DuneFaceTile : Tile
    {
        internal const byte Interior=28, Lip=29;
        internal bool HasLip;
    }

    internal sealed partial class BeatingImprint
    {
        // Seven is outside the dry floor families. Work only from immutable
        // world coordinates. A changed live edge still uses its own four
        // neighbours and never acquires or loses a solid by reading this.
        const int Fold=7;
        const int TW=Zone.Width, TH=Zone.Height;
        readonly byte[] cluster=new byte[TW*TH];
        readonly int[] queue=new int[TW*TH];
        readonly bool[] separate=new bool[TW*TH];
        readonly int[] north=new int[TW], south=new int[TW];

        void RidgeTops(BeatingCompositionPlan plan,uint key)
        {
            for(int y=0;y<TH;y++)
            for(int x=0;x<TW;x++)
                cluster[y*TW+x]=plan.ObjectAt(x,y)=="DuneCrest" ? (byte)1 : (byte)0;
            DivideShoulders();
            for(int root=0;root<cluster.Length;root++)
            {
                if(cluster[root]!=1)continue;
                Array.Fill(north,H);
                Array.Clear(south,0,TW);
                int left=TW,right=0,count=1;
                queue[0]=root;
                cluster[root]=2;
                for(int j=0;j<count;j++)
                {
                    int cell=queue[j],x=cell%TW,y=cell/TW;
                    left=Min(left,x);right=Max(right,x);
                    north[x]=Min(north[x],24*y);
                    south[x]=Max(south[x],24*y+23);
                    if(x>0) Next(cell-1,ref count);
                    if(x<TW-1) Next(cell+1,ref count);
                    if(y>0 && !separate[cell]) Next(cell-TW,ref count);
                    if(y<TH-1 && !separate[cell+TW]) Next(cell+TW,ref count);
                }
                int family=(int)((key+root*211U)%3);
                int x0=left*16,x1=right*16+15;
                for(int u=x0;u<=x1;u++)
                {
                    int x=u/16;
                    // A smooth kernel with zero slope at both ends. Anchor
                    // the height to the whole shoulder, never a single step.
                    double hi=0,lo=0,total=0;
                    for(int i=Max(left,x-5);i<=Min(right,x+5);i++)
                    {
                        double r=(u+.5-i*16-8)/86d;
                        double mass=Max(0,1-r*r);
                        mass=mass*mass*mass*mass;
                        hi+=north[i]*mass;
                        lo+=(south[i]-5)*mass;
                        total+=mass;
                    }
                    var fold=new BeatingForms.SandFold(u,x0,x1,hi/total,lo/total,family,wind);
                    float sub=(u%16+.5f)/16;
                    float a=.5f*(1-sub)*(1-sub),b=.5f*sub*sub;
                    float Span(int row)
                    {
                        if((uint)row>=TH)return 0;
                        int index=row*TW+x;
                        bool west=x>0 && cluster[index-1]==2;
                        bool east=x<TW-1 && cluster[index+1]==2;
                        bool here=cluster[index]==2;
                        if(here && !west && !east) return .5f+1.91f*sub*(1-sub);
                        return (west ? a : 0)+(here ? 1-a-b : 0)+(east ? b : 0);
                    }

                    for(int y=north[x]/24;y<=south[x]/24;y++)
                    {
                        if(cluster[y*TW+x]!=2)continue;
                        float far=Span(y-1),mid=Span(y),near=Span(y+1);
                        for(int j=0;j<24;j++)
                        {
                            int v=y*24+j;
                            float r=(j+.5f)/24;
                            float slope=(far-mid)*(1-r);
                            float pressure=mid+.5f*((near-mid)*r*r+slope*(1-r));
                            // Preserve the body of a one-cell spur. A wide filter
                            // across two open sides left barely a trace at 1×.
                            if(near==0 && far==0)pressure=mid*(.5f+1.91f*r*(1-r));
                            float lee=Max(0,(mid-near)*r+slope);
                            float edge=Clamp((pressure-.421f)*3.12f,0,1);
                            float shade=Min(1,lee+.23f);
                            int pigment=fold.InkAt(v,out int inkStrength);
                            float slopeWeight=fold.Slope(v);
                            int under=BeatingForms.SandFold.Blend(0xea9e69,0x983c45,(int)(shade*(1-edge)*31));
                            int intensity=(int)(inkStrength*Clamp((pressure-.51f)*3.8f,0,1));
                            int color=BeatingForms.SandFold.Blend(under,pigment,intensity);
                            float contact=.51f+.49f*Min(1,slopeWeight*1.55f+edge*.27f);
                            // Keep a warmer body through the centre of each
                            // solid. Broken clay must not read through its foot.
                            float mantle=Clamp(slopeWeight+.37f+edge*.17f,0,1);
                            color=BeatingForms.SandFold.Blend(0xd47e59,color,(int)(32*mantle));
                            if(count<=10)
                            {
                                // A continuous wedge from the slanted tip to
                                // the sheltered foot. A separate round cast
                                // suggested a pickup floating over a shadow.
                                float across=wind>0 ? sub : 1-sub;
                                float wedge=Clamp((v-north[x]+across*5-6)/(south[x]-north[x]+1),0,1);
                                int mix=(int)(wedge*Min(1,(1-slopeWeight)*1.8f+.27f)*24);
                                color=BeatingForms.SandFold.Blend(color,0xa54c45,mix);
                                contact=Max(contact,.94f);
                            }
                            int coverage=1+(int)(30*edge*edge*(3-2*edge)*contact);
                            Dot(u,v,color,coverage,Fold);
                        }
                    }
                }
                for(int j=0;j<count;j++)cluster[queue[j]]=0;
            }
        }

        // Two wind rows can brush at their ends. Projecting one enormous
        // cross section through both would pitch the fold into open ground
        // before it reappeared on the other bank. Split a shallow contact
        // between substantial rows, never a lone point or chipped corner.
        void DivideShoulders()
        {
            Array.Clear(separate,0,separate.Length);
            int Run(int k)
            {
                int end=k/TW*TW+TW;
                int start=k/TW*TW;
                int i=k,j=k;
                while(i>start && cluster[i-1]!=0)i--;
                while(j+1<end && cluster[j+1]!=0)j++;
                return j-i+1;
            }
            for(int y=1;y<TH;y++)
            for(int k=y*TW;k<(y+1)*TW;)
            {
                if(cluster[k]==0 || cluster[k-TW]==0) { k++;continue; }
                int start=k;
                while(k<(y+1)*TW && cluster[k]!=0 && cluster[k-TW]!=0)k++;
                int shared=k-start;
                int above=Run(start-TW),below=Run(start),small=Min(above,below);
                int centre=start+shared/2;
                // When two broad lobes meet at a waist, the entire narrow
                // span may be shared. Test the widths on both sides of it.
                bool broadTop=y>1 && cluster[centre-2*TW]!=0 && Run(centre-2*TW)*2>shared*3;
                bool broadBase=y+1<TH && cluster[centre+TW]!=0 && Run(centre+TW)*2>shared*3;
                bool waist=above>=3 && below>above && broadTop &&
                    (below*3>above*5 || shared*4<=3*above && broadBase);
                if(waist || small>=5 && shared*2<small) Array.Fill(separate,true,start,shared);
            }
        }

        void Next(int k,ref int count)
        {
            if(cluster[k]!=1)return;
            queue[count++]=k;
            cluster[k]=2;
        }
    }
}
