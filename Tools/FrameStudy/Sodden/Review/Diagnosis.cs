// Controlled reproductions inside a disposable gameplay recorder. No game patch.
using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed partial class GroveDepthFilm
{
    Entity north;
    ZoneRenderer board;
    EnvironmentSpriteRenderer surface;
    AsciiFxRenderer fx;
    int lastShown;

    void PrepareReview(Zone z,BeatingRun.Take t)
    {
        board=FindFirstObjectByType<ZoneRenderer>();
        surface=Field<EnvironmentSpriteRenderer>(board,"_envSpriteRenderer");
        fx=Field<AsciiFxRenderer>(board,"_asciiFxRenderer");
        lastShown=-1;
        if (t.Name is "brined" or "rising")
        {
            var c=z.GetCell(t.X,t.Y);
            if (!c.Objects.Any(o=>o.BlueprintName=="BrinePool"))
            {
                if(c.Objects.Count!=1 || c.Objects[0].BlueprintName!="Grass")
                    throw new InvalidOperationException("The test brine needs one empty grass cell");
                var basin=input.EntityFactory.CreateEntity("BrinePool");
                if(!z.AddEntity(basin,c.X,c.Y))throw new InvalidOperationException("Missing brine");
                basin.GetPart<TileStateSourcePart>().Seed(z,c.X,c.Y);
            }
        }
    }

    bool ReviewCommand(BeatingRun.Take t,char key)
    {
        var z=input.CurrentZone;
        var actor=input.PlayerEntity;
        var c=z.GetEntityCell(actor);
        switch(key)
        {
            case 'n':
                if(t.Name!="north" || c.Level!=WalkLevel.Upper || c.X!=56 || c.Y!=9)
                    throw new InvalidOperationException("Traveler off the span");
                north=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Bandfrog");
                var start=z.GetEntityCell(north);
                z.RemoveEntity(north);
                if(!z.AddEntity(north,c.X,c.Y-1,WalkLevel.Upper))throw new InvalidOperationException("Missing opponent");
                ZoneRenderHooks.MarkCellDirty(start,"Fixture departure");
                ZoneRenderHooks.MarkCellDirty(z.GetEntityCell(north),"Fixture arrival");
                Debug.Log($"[Opponent] {start.X},{start.Y} to {c.X},{c.Y-1} on deck");
                return true;
            case 'a':
                if(z.GetEntityCell(north)!=z.GetCell(c.X,c.Y-1,WalkLevel.Upper))
                    throw new InvalidOperationException("Opponent left");
                CombatSystem.PerformMeleeAttack(north,actor,z,new System.Random(17));
                return true;
            case 'b':
                var plank=z.GetCell(47,14).Objects.Single(e=>e.BlueprintName=="Duckboard");
                if(t.Name!="ties" || c.X!=47 || c.Y!=13 ||
                    DestructionSystem.Damage(plank,1,actor,z)!=DestroyVerdict.Damaged)
                    throw new InvalidOperationException("Wrong working end");
                return true;
            case 'f':
                ZoneRenderHooks.MarkFullDirty("Reference repaint");
                return true;
            default: return false;
        }
    }

    static T Field<T>(object owner,string name) =>
        (T)owner.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(owner);

    void ReviewFrame(BeatingRun.Take t,Zone z,Cell c,int i,char key,bool due)
    {
        int shown=fx!=null ? fx.ActiveNumberCount : -1;
        if (!due && lastShown==shown && i%12!=0) return;
        lastShown=shown;
        Vector3Int At(int x,int y)=>new Vector3Int(x,Zone.Height-y-1,0);
        Color32 Bank(int x,int y)=>Field<Color32[]>(Field<object>(surface,"shores"),"cells")[(Zone.Height-y-1)*Zone.Width+x];
        string state="";
        if (t.Name=="ties")
        {
            var plank=z.GetCell(47,14).Objects.Single(e=>e.BlueprintName=="Duckboard");
            var tile=Field<Tilemap>(surface,"_overlayTilemap").GetTile(At(47,14));
            state=$"hp={plank.GetPart<DestructiblePart>().HP} tile={tile?.name}";
        }
        if (t.Name is "brined" or "rising" or "plain")
        {
            var layer=Field<Tilemap>(surface,"masonry");
            var pos=At(59,8);
            if(!layer.HasTile(pos)) throw new InvalidOperationException("Unbuilt span");
            state=$"liquid={Bank(t.X,t.Y).r} light={PeatWorksRelief.LightStep(WorldClock.CurrentTick)} deck={layer.GetColor(pos)}";
        }
        if(t.Name=="rush")
            state=$"shade={Bank(24,14).g} covered={surface.CoveredReed(z,(Zone.Height-15)*Zone.Width+24)!=null} water={Bank(24,15).r}";
        Debug.Log($"[Review] {t.Name} {i} {key} {WorldClock.CurrentTick} {c.X},{c.Y},{c.Level} health={input.PlayerEntity.GetStatValue("Hitpoints")} numbers={shown} {state}");
    }
}
