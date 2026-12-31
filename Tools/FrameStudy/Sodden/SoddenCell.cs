// Disposable recorder only. Classify the native visible ground under actors.
using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

internal static class SoddenCell
{
    internal static readonly bool CountDirty=Environment.GetEnvironmentVariable("COO_PROFILE")=="1";
    static readonly Dictionary<string,int> changes=new();
    internal static void Dirty(string source)
    {
        source ??= "-";
        changes.TryGetValue(source,out int count);
        changes[source]=count+1;
    }
    internal static void Report(string phase)
    {
        if (changes.Count!=0) Debug.Log("[Changes] "+phase+" "+string.Join(" ",changes.Select(p=>$"{p.Key}={p.Value}")));
        changes.Clear();
    }
    static readonly Dictionary<int,Tile> colors = new();
    internal static string Traveler(Entity actor)
    {
        var gear=actor.GetPart<Body>().GetEquippedParts(null).Select(p=>p.Equipped.BlueprintName);
        return actor.GetPart<RenderPart>().VisualFacing+"\t"+string.Join("|",gear);
    }

    // Before the first zone change or clock adjustment, catch any
    // stray boot input. Even a paid step before a camera mark changes
    // the starting simulation. Do not reset the facing to conceal it.
    internal static bool VerifyStart(CavesOfOoo.Rendering.InputHandler input,string folder)
    {
        var actor=input.PlayerEntity;
        var zone=input.CurrentZone;
        var c=zone.GetEntityCell(actor);
        string row=FormattableString.Invariant($"{zone.ZoneID}\t{c.X}\t{c.Y}\t{(int)c.Level}\t{WorldClock.CurrentTick}\t{Traveler(actor)}");
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"start.tsv"),
            "zone\tx\ty\tlevel\ttick\tfacing\tequipped\n"+row+"\n");
        if (BeatingRun.Seed!=65 || (c.X==40 && c.Y==12 && c.Level==WalkLevel.Ground &&
            WorldClock.CurrentTick==10 && actor.GetPart<RenderPart>().VisualFacing==EntityVisualFacing.South))
            return true;
        Debug.LogError("Unexpected seed-65 starting turn: "+row);
        Application.Quit(2);
        return false;
    }

    internal static string Coating(Zone zone, Cell c)
    {
        var coatings=c.Level==WalkLevel.Ground?zone.TileState.Get(c.X,c.Y)?.Coatings:null;
        return coatings==null?"":string.Join(",",coatings.Select(q=>q.Id+":"+q.Turns));
    }

    internal static void Block(Zone zone,Cell c,ref Tile tile,ref Tile detail,ref Tile front,ref Color tint)
    {
        if (!tile || !c.IsVisible || !c.Explored || c.IsFoundation || zone.GetCell(c.X,c.Y,WalkLevel.Upper)!=null) return;
        var wet=Coating(zone,c);
        int rgb=wet.StartsWith("water:") ? 0x567f90 : 0x576649;
        foreach (var e in c.Objects)
            rgb = e.BlueprintName switch
            {
                "MirePool" => e.GetPart<LiquidPoolPart>()?.Volume>0?0x2a5356:0x443532,
                "PeatBog" => 0x75503c,
                "Duckboard" => 0xce955d,
                "PeatBank" => 0x945037,
                _ => rgb
            };
        if(!colors.TryGetValue(rgb,out var t))
        {
            var texture=new Texture2D(16,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var pixels=new Color32[384];
            Array.Fill(pixels,new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            texture.SetPixels32(pixels); texture.Apply(false,true);
            t=ScriptableObject.CreateInstance<Tile>();
            t.sprite=Sprite.Create(texture,new Rect(0,0,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            t.flags=TileFlags.None;
            colors.Add(rgb,t);
        }
        tile=t; tint=Color.white; detail=null;
        if(front && c.Objects.All(e=>e.BlueprintName is "Grass" or "MirePool" or "Duckboard")) front=null;
    }
}
