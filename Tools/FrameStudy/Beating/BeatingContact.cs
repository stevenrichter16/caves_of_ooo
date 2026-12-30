using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.Tilemaps;

// Diagnostic player only. Observe attacks at the point the world issues
// them, then sample the submitted attacker after the same display frame.
// Never run inside a timing pass.
internal sealed class BeatingContact : IDisposable
{
    readonly StreamWriter log;
    readonly EnvironmentSpriteRenderer paint;
    readonly Tilemap tiles;
    readonly string watch=Environment.GetEnvironmentVariable("COO_WATCH");
    readonly FieldInfo upper=typeof(EnvironmentSpriteRenderer).GetField("upperObjects",
        BindingFlags.Instance|BindingFlags.NonPublic);
    readonly Dictionary<Entity,int> pending=new();
    const int TraceFrames=19;
    public int Frame;

    internal BeatingContact(string file)
    {
        paint=UnityEngine.Object.FindFirstObjectByType<EnvironmentSpriteRenderer>();
        tiles=(Tilemap)typeof(EnvironmentSpriteRenderer).GetField("_overlayTilemap",
            BindingFlags.Instance|BindingFlags.NonPublic).GetValue(paint);
        log=new StreamWriter(file);
        EntityVisualHooks.AttackCallback+=Contact;
        EntityVisualHooks.WeaponHitCallback+=Hit;
        if(!string.IsNullOrEmpty(watch))EntityVisualHooks.MovedCallback+=Moved;
    }
    void Moved(Entity owner,Zone zone,int x,int y,int nx,int ny,bool forced)
    {
        if(owner?.BlueprintName==watch)
            log.WriteLine($"{Frame}\tmove\t{watch}\t{x},{y}\t{nx},{ny}\t{zone.LevelOf(owner)}\t{forced}");
    }
    void Contact(Entity actor,Entity target,Zone zone)
    {
        var a=zone.GetEntityCell(actor); var b=zone.GetEntityCell(target);
        if(a==null || b==null || !a.IsVisible || !b.IsVisible) return;
        pending[actor]=Frame+TraceFrames;
        log.WriteLine($"{Frame}\tstart\t{actor.BlueprintName}\t{a.X},{a.Y}\t{target.BlueprintName}\t{b.X},{b.Y}");
    }
    void Hit(Entity actor,Entity target,Zone zone,Entity weapon,bool critical)
    {
        if(actor!=null && pending.TryGetValue(actor,out var end) && end==Frame+TraceFrames)
            log.WriteLine($"{Frame}\thit\t{actor.BlueprintName}\t{weapon?.BlueprintName}");
    }
    internal void Trace(Zone zone)
    {
        if(!string.IsNullOrEmpty(watch))
        {
            foreach(var e in zone.GetReadOnlyEntities())
            {
                if(e.BlueprintName!=watch || zone.GetEntityCell(e) is not {IsVisible:true,Explored:true} at)continue;
                var layer=at.Level==WalkLevel.Upper ? (Tilemap)upper.GetValue(paint) : tiles;
                if(!layer)continue;
                var xy=new Vector3Int(at.X,Zone.Height-1-at.Y);
                var sprite=layer.GetSprite(xy);
                var foot=layer.GetTransformMatrix(xy);
                var baseOffset=layer.transform.localPosition;
                log.WriteLine($"{Frame}\tfeet\t{watch}\t{at.X},{at.Y},{(int)at.Level}\t{sprite?.name}\t{foot.m03+baseOffset.x:F3}\t{foot.m13+baseOffset.y:F3}\t{ColorUtility.ToHtmlStringRGBA(layer.GetColor(xy))}");
            }
        }
        foreach(var entry in pending)
        {
            if(Frame>entry.Value || zone.GetEntityCell(entry.Key) is not { IsVisible:true, Explored:true } c)continue;
            var pos=new Vector3Int(c.X,Zone.Height-1-c.Y);
            var tile=tiles.GetTile<Tile>(pos);
            var shift=tiles.GetTransformMatrix(pos);
            log.WriteLine($"{Frame}\tpose\t{entry.Key.BlueprintName}\t{c.X},{c.Y}\t{tile?.sprite?.name}\t{shift.m03:F3}\t{shift.m13:F3}");
        }
    }
    public void Dispose()
    {
        EntityVisualHooks.AttackCallback-=Contact;
        EntityVisualHooks.WeaponHitCallback-=Hit;
        if(!string.IsNullOrEmpty(watch))EntityVisualHooks.MovedCallback-=Moved;
        log.Dispose();
    }
}
