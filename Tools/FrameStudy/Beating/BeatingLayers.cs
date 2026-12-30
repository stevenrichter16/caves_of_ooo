using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed partial class GroveDepthFilm
{
    // Isolate an unexpected mark in the final composited camera. Suppress
    // one renderer at a time for one capture. Do not use for a walk or time.
    IEnumerator InspectLayers(string title,string area)
    {
        var rect=area.Split(',').Select(int.Parse).ToArray();
        var zone=input.CurrentZone;
        using var log=new StreamWriter(FileAt(title+"-layers.tsv")){AutoFlush=true};
        var grid=input.ZoneRenderer.GetComponentInParent<Grid>();
        var maps=grid.GetComponentsInChildren<Tilemap>();
        for(int y=rect[1];y<rect[1]+rect[3];y++)
        for(int x=rect[0];x<rect[0]+rect[2];x++)
        {
            var pos=new Vector3Int(x,Zone.Height-1-y,0);
            var c=zone.GetCell(x,y);
            log.WriteLine($"cell\t{x},{y}\tinterior {c.IsInterior} shade {ShadePart.Covers(zone,c)} sight {c.IsVisible} ground {zone.LastSeenTerrain[y*Zone.Width+x]}");
            foreach(var e in c.Objects)
                log.WriteLine($"entity\t{e.BlueprintName}\t{string.Join(",",e.Parts.Select(p=>p.GetType().Name))}");
            foreach(var map in maps)
                if(map.GetTile(pos) is TileBase t)
                {
                    var s=map.GetSprite(pos);
                    log.WriteLine($"tile\t{map.name}\t{t.name}\t{s?.texture?.name} {s?.rect}\t{map.GetColor(pos)}\t{map.GetTransformMatrix(pos).GetColumn(3)}");
                }
        }
        var end=new WaitForEndOfFrame();
        int i=0;
        foreach(var r in grid.GetComponentsInChildren<Renderer>())
        {
            if(!r.enabled || r.forceRenderingOff)continue;
            if(r is TilemapRenderer && r.TryGetComponent(out Tilemap map))
            {
                bool present=false;
                for(int y=rect[1];y<rect[1]+rect[3];y++)
                for(int x=rect[0];x<rect[0]+rect[2];x++)
                    present|=map.HasTile(new Vector3Int(x,Zone.Height-1-y,0));
                if(!present)continue;
            }
            else if(r is not SpriteRenderer sprite || !sprite.sprite || sprite.bounds.size.x<6)continue;
            string id=title+"-without-"+(++i).ToString("D2");
            log.WriteLine($"omit\t{id}\t{r.name}\t{r.sortingOrder}\t{r.sharedMaterial?.name}");
            r.forceRenderingOff=true;
            try
            {
                yield return null;
                yield return end;
                Photograph(id);
            }
            finally { r.forceRenderingOff=false; }
        }
    }
}
