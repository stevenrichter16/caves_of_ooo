using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;

namespace CavesOfOoo.Rendering
{
    // Only in the recording clone. Restore the normal presentation bindings
    // after forcing all world cells, at exactly the same presentation time.
    public partial class ZoneRenderer
    {
        internal void RefreshForRead()
        {
            double seconds=global::ForestWalk.Seconds(Time.unscaledTimeAsDouble);
            _rain?.Present(CurrentZone,WorldClock.CurrentTick,seconds,true);
            _atmosphere?.Present(CurrentZone,WorldClock.CurrentTick,seconds,true);
            _envSpriteRenderer?.FocusGrove(CurrentZone,PlayerEntity,_entityVisualRenderer);
            UpdateAmbientAnimations(0);
            RefreshWorldAffordance();
            RefreshCombatIntent();
        }
    }
}

internal static partial class ForestWalk
{
    static readonly bool pixels=Environment.GetEnvironmentVariable("COO_PIXELS")=="1";

    // No new Update or input between these three draws. The first pair
    // catches an unstable camera, temporal postprocess or invalid readback.
    // The third draws the same game camera after ComparePaint.RenderZone.
    internal static void Read(InputHandler input, string destination, string name, int frame)
    {
        if (!pixels || !Frame(frame)) return;
        var renderer=UnityEngine.Object.FindFirstObjectByType<ZoneRenderer>();
        var camera=input.CameraFollow.GetComponent<Camera>();
        var request=new RenderPipeline.StandardRequest();
        if(!RenderPipeline.SupportsRenderRequest(camera,request) || !renderer)
            throw new InvalidOperationException("Need the live URP world camera");
        int width=Screen.width,height=Screen.height;
        var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
        request.destination=target;
        var sample=new Texture2D(width,height,TextureFormat.RGBA32,false);
        string path=Path.Combine(destination,name+"-"+frame.ToString("D4"));
        var before=RenderTexture.active;
        Color32[] Draw()
        {
            RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=target;
            sample.ReadPixels(new Rect(0,0,width,height),0,0,false);
            RenderTexture.active=before;
            return sample.GetPixels32();
        }
        void Save(string suffix,Color32[] data)
        {
            sample.SetPixels32(data);
            sample.Apply();
            File.WriteAllBytes(path+"-"+suffix+".png",sample.EncodeToPNG());
        }
        try
        {
            var initial=Draw();
            var again=Draw();
            ComparePaint.Check(renderer,name,frame);
            renderer.RefreshForRead();
            var full=Draw();
            int unstable=0,changed=0,substantial=0,high=0,x0=width,y0=height,x1=-1,y1=-1,range=0;
            for(int k=0;k<initial.Length;k++)
            {
                Color32 a=initial[k],b=again[k],c=full[k];
                if(a.r!=b.r || a.g!=b.g || a.b!=b.b) unstable++;
                if(b.r!=initial[0].r || b.g!=initial[0].g || b.b!=initial[0].b) range++;
                int delta=Math.Max(Math.Abs(b.r-c.r),Math.Max(Math.Abs(b.g-c.g),Math.Abs(b.b-c.b)));
                if(delta==0) continue;
                changed++;
                if(delta>2) substantial++;
                high=Math.Max(delta,high);
                int x=k%width,y=height-1-k/width;
                x0=Math.Min(x0,x); x1=Math.Max(x1,x);
                y0=Math.Min(y0,y); y1=Math.Max(y1,y);
            }
            if(range<width*height/8) throw new InvalidDataException("Blank readback");
            string file=Path.Combine(destination,"pixels.csv");
            if(!File.Exists(file)) File.WriteAllText(file,"api,name,frame,tick,width,height,pairs,unstable,changed,overTwo,peak,x0,y0,x1,y1\n");
            File.AppendAllText(file,$"{SystemInfo.graphicsDeviceType},{name},{frame},{WorldClock.CurrentTick},{width},{height},{initial.Length},{unstable},{changed},{substantial},{high},{x0},{y0},{x1},{y1}\n");
            if(changed!=0 || unstable!=0 || frame==18)
            {
                Save("incremental",again);
                Save("forced",full);
            }
        }
        finally
        {
            RenderTexture.active=before;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(sample);
        }
    }
}
