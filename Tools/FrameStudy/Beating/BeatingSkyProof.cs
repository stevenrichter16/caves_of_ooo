using System;
using System.IO;
using UnityEngine;

// Opt-in GPU fixture outside of timing runs and photographs. Feed the real
// RegionalSky pass a small, point-filtered map with one known light. Subtract
// a second exposure of the identical map with that emitter turned off.
public sealed partial class GroveDepthFilm
{
    void CheckRadiance()
    {
        const int cols=5, rows=5, width=16*cols, height=24*rows;
        var map=new Texture2D(cols,rows,TextureFormat.RGBA32,false,true)
            { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
        var screen=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
        var mat=new Material(Resources.Load<Shader>("RegionalSky"));
        mat.SetVector("_Air",new Vector4(6,1,0,199));
        mat.SetVector("_Wind",new Vector4(1,0,0,0));
        mat.SetVector("_DesertSun",new Vector4(.8f,.5f,0,63));
        mat.SetVector("_GroveLight",new Vector4(1,0,1,0));
        var write=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        var previous=RenderTexture.active;
        using var report=new StreamWriter(FileAt("radiance.tsv")) { AutoFlush=true };
        report.WriteLine("condition\tpixels\tcenter\twest\teast\tsouth\tsoutheast\tleaks");
        var cells=new Color32[rows*cols];
        int Address(int x,int y)=>(rows-y-1)*cols+x;
        Color32[] Read(byte energy)
        {
            cells[Address(2,2)].b=energy;
            map.SetPixels32(cells);
            map.Apply(false,false);
            RenderTexture.active=write;
            GL.Clear(false,true,Color.black);
            Graphics.Blit(map,write,mat);
            RenderTexture.active=write;
            screen.ReadPixels(new Rect(0,0,width,height),0,0);
            return screen.GetPixels32();
        }

        try
        {
            foreach(var state in new[]{"air","hidden lamp","east hidden","wall","blocked corner","water","solid deck","restore"})
            {
                Array.Fill(cells,new Color32(0,0,0,255));
                if(state=="hidden lamp") cells[Address(2,2)].a=0;
                if(state=="east hidden") cells[Address(3,2)].a=0;
                if(state=="wall") cells[Address(3,2)].g=4;
                if(state=="blocked corner") cells[Address(2,3)].g=7;
                if(state=="water") cells[Address(3,2)].r=255;
                if(state=="solid deck") cells[Address(3,2)]=new Color32(160,8,0,255);
                var cold=Read(0);
                var hot=Read(255);
                int Difference(int x,int y)
                {
                    int i=(height-1-y)*width+x;
                    return hot[i].r-cold[i].r;
                }
                int count=0,leaks=0;
                bool noLight=state=="hidden lamp";
                bool cutEast=state is "east hidden" or "wall" or "water" or "solid deck";
                bool cutSouth=state=="blocked corner";
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                {
                    if(Difference(x,y)==0) continue;
                    ++count;
                    float dx=x+.5f-40, dy=y+.5f-64;
                    if(noLight || cutEast && x>=48 || cutSouth && y>=72 || dx*dx+dy*dy>=225) ++leaks;
                }
                int c=Difference(40,64), w=Difference(31,64), e=Difference(48,64);
                int s=Difference(40,72), se=Difference(48,72);
                report.WriteLine($"{state}\t{count}\t{c}\t{w}\t{e}\t{s}\t{se}\t{leaks}");
                if(leaks!=0 || !noLight && (c<=w || w<=0 || (e>0)==cutEast ||
                   (s>0)==cutSouth || (se>0)==(cutEast || cutSouth)))
                    throw new InvalidDataException("Unexpected light in mask test "+state);
            }
            // A long north-south return is one caster. A missing member
            // must not leave the join, even if its previous art is cached.
            using var casts=new StreamWriter(FileAt("wall-casts.tsv")) { AutoFlush=true };
            casts.WriteLine("side\tstate\tcoveredRows\tlastFourRows\twrongSide");
            foreach(int side in new[]{-1,1})
            foreach(string state in new[]{"course","removed","hidden wall","hidden receiver","restored"})
            {
                // Suppress the airborne veil. Its lee is wind-driven and
                // correctly changes on the side opposite the sun, too.
                mat.SetVector("_DesertSun",new Vector4(1,side,1,63));
                Array.Fill(cells,new Color32(0,0,0,255));
                if(state=="hidden wall")cells[Address(2,2)].a=0;
                if(state=="hidden receiver")cells[Address(2+side,2)].a=0;
                var empty=Read(0);
                for(int y=1;y<=3;y++)
                    if(y!=2 || state!="removed")cells[Address(2,y)].g=4;
                var built=Read(0);
                bool Differs(int s,int y)
                {
                    int i=(height-1-y)*width+(s>0?52:27);
                    return !built[i].Equals(empty[i]);
                }
                int rowsHit=0,gap=0,other=0;
                for(int y=48;y<72;y++)
                {
                    if(Differs(-side,y))other++;
                    if(!Differs(side,y))continue;
                    rowsHit++;
                    if(y>=68)gap++;
                }
                casts.WriteLine($"{side}\t{state}\t{rowsHit}\t{gap}\t{other}");
                bool intact=state is "course" or "restored";
                if(other!=0 || (intact ? rowsHit!=24 : gap!=0) ||
                    state=="hidden receiver" && rowsHit!=0)
                    throw new InvalidDataException("Unexpected wall shadow in "+state);
            }
        }
        finally
        {
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(write);
            Destroy(mat);
            Destroy(map);
            Destroy(screen);
        }
    }
}
