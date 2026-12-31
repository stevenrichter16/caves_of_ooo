// Disposable recorder. A second Render in the same frame must start with
// the same flash counter as the first, then leave the real counter alone.
using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;

internal static class SoddenPaint
{
    internal static readonly bool Full=Environment.GetEnvironmentVariable("COO_FULL")=="1";
    internal static readonly bool Compare=Environment.GetEnvironmentVariable("COO_COMPARE")=="1";
    static int frame=-1;
    static bool replay;
    static readonly Dictionary<DamageFlashPart,(int before,int after)> submitted=new();
    static readonly Dictionary<DamageFlashPart,int> restore=new();

    internal static void Submit(Entity owner,GameEvent e)
    {
        // Portraits and movement may also read or consume the counter in
        // this frame. Compare only the actual world submission, and restore
        // the final live count (including those unrelated reads).
        if (frame!=Time.frameCount)
        {
            frame=Time.frameCount;
            submitted.Clear();
        }
        var part=owner.GetPart<DamageFlashPart>();
        if (part==null) {owner.FireEvent(e);return;}
        int before=part.SoddenCount;
        if (replay && before>0) restore.TryAdd(part,before);
        owner.FireEvent(e);
        if(!replay)
        {
            if (before>0) submitted[part]=(before,part.SoddenCount);
            else submitted.Remove(part);
        }
    }

    internal static void Repaint(ZoneRenderer renderer,string tag)
    {
        var environment=renderer.SoddenEnvironment;
        int seen=0,remembered=0,decks=0,deckCount=0;
        foreach(var c in renderer.CurrentZone.Cells)
            if(c.IsVisible) seen++; else if(c.Explored) remembered++;
        if(renderer.CurrentZone.UpperLayout!=null) foreach(var c in renderer.CurrentZone.UpperCells)
        { deckCount++; if(c.IsVisible)decks++; }
        Debug.Log($"[SightCount] {tag} seen={seen} memory={remembered} upper={decks}/{deckCount}");
        var wind=environment.SoddenPixels(true,false);
        var bank=environment.SoddenPixels(true,true);
        int Count(Color32[] a,Color32[] b)
        {
            if (a==null && b==null) return 0;
            if (a==null || b==null || a.Length!=b.Length) return -1;
            int n=0;
            for(int i=0;i<a.Length;i++) if(!a[i].Equals(b[i])) n++;
            return n;
        }
        int windUpload=Count(wind,environment.SoddenPixels(false,false));
        int bankUpload=Count(bank,environment.SoddenPixels(false,true));
        replay=true;
        restore.Clear();
        try
        {
            if(frame==Time.frameCount) foreach(var p in submitted)
            {
                restore.Add(p.Key,p.Key.SoddenCount);
                p.Key.SoddenCount=p.Value.before;
            }
            renderer.RenderZone();
            int consumed=0;
            foreach(var p in restore)
                if(!submitted.TryGetValue(p.Key,out var value) || p.Key.SoddenCount!=value.after) consumed++;
            Debug.Log($"[SoddenMarks] {tag} flash={restore.Count} excess={consumed} windUpload={windUpload} bankUpload={bankUpload} wind={Count(wind,environment.SoddenPixels(false,false))} bank={Count(bank,environment.SoddenPixels(false,true))}");
        }
        finally
        {
            foreach(var p in restore) p.Key.SoddenCount=p.Value;
            restore.Clear();
            replay=false;
        }
    }
}

namespace CavesOfOoo.Rendering
{
    public partial class ZoneRenderer
    {
        internal EnvironmentSpriteRenderer SoddenEnvironment=>_envSpriteRenderer;
    }
}
