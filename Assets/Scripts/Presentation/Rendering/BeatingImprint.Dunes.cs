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
                    south[x]=Max(south[x],24*y+24-12);
                    if(x>0) Next(cell-1,ref count);
                    if(x<TW-1) Next(cell+1,ref count);
                    if(y>0 && !separate[cell]) Next(cell-TW,ref count);
                    if(y<TH-1 && !separate[cell+TW]) Next(cell+TW,ref count);
                }
                int family=(int)((key+root*211U)%3);
                if(right-left>=3)
                {
                    int x0=left*16,x1=right*16+15;
                    // Fit a smooth spine within this lobe. A cropped end
                    // dies back to the native wall instead of jumping the gap.
                    for(int u=x0;u<=x1;u++)
                    {
                        int x=u/16;
                        int hi=0,lo=0,total=0;
                        for(int i=Max(left,x-3);i<=Min(right,x+3);i++)
                        {
                            int mass=Max(0,52-Abs(u-(i*16+8)));
                            hi+=north[i]*mass;
                            lo+=south[i]*mass;
                            total+=mass;
                        }
                        var fold=new BeatingForms.SandFold(u,x0,x1,hi/(double)total,lo/(double)total,family,wind);
                        for(int v=north[x];v<south[x];v++)
                        {
                            if(cluster[v/24*TW+x]!=2)continue;
                            int pigment=fold.InkAt(v,out int opacity);
                            int band=Min(v-north[x]+1,south[x]-v);
                            // Roll into the native edge as the shoulder narrows.
                            // Only immutable coordinates inform this ramp. A
                            // later edit still clips the field at the live lip.
                            int side=u%16;
                            int k=v/24*TW+x;
                            if(x==0 || cluster[k-1]!=2)band=Min(band,side+1);
                            if(x==TW-1 || cluster[k+1]!=2)band=Min(band,16-side);
                            Dot(u,v,pigment,Min(opacity,band*4),Fold);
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
                int small=Min(Run(start),Run(start-TW));
                if(small>=5 && shared*2<small) Array.Fill(separate,true,start,shared);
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
