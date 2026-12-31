using System;
using System.IO;
using System.Linq;
using UnityEngine;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;

// Compiled in an isolated player. No production command or preference is added.
internal static partial class ForestWalk
{
    static double origin = -1;
    static readonly string[] marks = (Environment.GetEnvironmentVariable("COO_KEEP") ?? "").Split(',');
    static readonly double offset = double.TryParse(Environment.GetEnvironmentVariable("COO_OFFSET"), out var n) ? n : 8;
    internal static bool Frame(int i) => Array.IndexOf(marks,i.ToString()) >= 0;
    internal static void StartClock() => origin = Time.timeAsDouble;
    internal static double Seconds(double live) => origin < 0 ? live : offset + Time.timeAsDouble - origin;
    internal static float Delta(float live) => origin < 0 || Time.captureDeltaTime <= 0 ? live : Time.captureDeltaTime;
    static readonly string[] focus=(Environment.GetEnvironmentVariable("COO_WATCH")??"").Split(',');
    static readonly bool watch = Environment.GetEnvironmentVariable("COO_OBSERVE") == "1";

    internal static void BringTools(InputHandler input)
    {
        if (Environment.GetEnvironmentVariable("COO_HATCHET") != "1") return;
        var bag = input.PlayerEntity.GetPart<InventoryPart>();
        if (!bag.Objects.Exists(e => e.BlueprintName == "Hatchet") &&
            !bag.AddObject(input.EntityFactory.CreateEntity("Hatchet")))
            throw new InvalidOperationException("Hatchet unavailable");
    }

    static bool imported;
    internal static bool Operate(InputHandler input, char action)
    {
        if (action!=']' || imported) return false;
        string source=Environment.GetEnvironmentVariable("COO_IMPORT");
        if (string.IsNullOrEmpty(source)) return false;
        var root=SaveGameService.SaveRootOverride;
        if (string.IsNullOrEmpty(root) || !Path.GetFileName(root).StartsWith("save-"))
            throw new InvalidOperationException("Import requires a private root");
        string game=Path.GetFileName(source);
        if (!Guid.TryParseExact(game,"N",out _)) throw new InvalidOperationException("Expected a study game ID");
        var copy=Path.Combine(root,game);
        if (Directory.Exists(copy)) throw new IOException("Refusing to replace a save");
        SaveGameService.FlushPendingSaves();
        Directory.CreateDirectory(copy);
        foreach(string file in new[]{"Quick.sav.gz","Quick.json"})
            File.Copy(Path.Combine(source,file),Path.Combine(copy,file));
        SaveGameService.SetActiveGameID(game);
        Debug.Log("[Restore] Copy of "+game+" selected for F6");
        imported=true;
        return false;
    }

    internal static void View(InputHandler input, string name)
    {
        if(!watch) return;
        var zone=input.CurrentZone;
        foreach(var e in zone.GetReadOnlyEntities())
        {
            var motif=GrovelandsLandmarks.Read(e);
            if(motif==GroveLandmark.None) continue;
            var root=zone.GetEntityCell(e);
            int near=0, visible=0;
            foreach(var creature in zone.GetReadOnlyEntitiesWithPart<BrainPart>())
            {
                if(creature.BlueprintName!="Mosshulk" || creature.GetStatValue("Hitpoints")<=0 ||
                    CombatSystem.IsDeathHandled(creature) || !FactionManager.IsHostile(creature,input.PlayerEntity)) continue;
                var at=zone.GetEntityCell(creature);
                if(at==null || root.Level!=at.Level ||
                    Math.Max(Math.Abs(root.X-at.X),Math.Abs(root.Y-at.Y))>10) continue;
                near++;
                if(at.IsVisible) visible++;
            }
            bool alarm=motif==GroveLandmark.Bells && GrovelandsLandmarks.Alarmed(zone,root,input.PlayerEntity);
            Debug.Log($"[Landmark] {name} {motif} at={root.X},{root.Y} seen={root.IsVisible} nearby={near} visible={visible} alarm={alarm}");
        }
    }

    static void Observe(InputHandler input, int frame, char key, Cell c)
    {
        if(focus.Length==2)
        {
            var point=input.CurrentZone.GetCell(int.Parse(focus[0]),int.Parse(focus[1]));
            Debug.Log($"[Sight] {frame} {point.X},{point.Y} {point.IsVisible} {point.Explored}");
        }
        var menu=input.WorldActionMenuUI;
        if (menu != null && menu.IsOpen)
        {
            var rows=(System.Collections.Generic.List<InventoryAction>)menu.GetType()
                .GetField("_actions",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .GetValue(menu);
            Debug.Log($"[Rows] {frame} {key} {menu.SelectedTarget?.BlueprintName} {menu.HighlightedAction?.Command} / " +
                string.Join(" / ",rows.Select(r=>r.Command+":"+r.Display+(r.IsDisabled?"(disabled)":""))));
        }
        var zone = input.CurrentZone;
        foreach (var e in zone.GetReadOnlyEntities())
        {
            if (e.BlueprintName is not ("GroveSeep" or "MycelialColumn" or "FruitingBody"
                or "GroveSign" or "GroveRedGrowth" or "CompostCache" or "Tree" or "CompostRow"
                or "ChoirTendril" or "Shambler" or "Mosshulk")) continue;
            var p=zone.GetEntityCell(e);
            if (p==null || Math.Abs(c.X-p.X)>1 || Math.Abs(c.Y-p.Y)>1) continue;
            string state=e.GetPart<LiquidPoolPart>() is {} pool ? "stock="+pool.Volume :
                e.GetPart<HarvestablePart>() is {} h ? "harvested="+h.Harvested :
                e.GetPart<DestructiblePart>() is {} d ? "body="+d.HP : "";
            Debug.Log($"[Near] {frame} {key} {p.X},{p.Y},{(int)p.Level} {e.BlueprintName} {state} seen={p.IsVisible} owner={p.GetTopVisibleObject()?.BlueprintName}");
        }
    }
    internal static void Report(InputHandler input, int frame, char key)
    {
        var zone = input.CurrentZone;
        var player = input.PlayerEntity;
        var c = zone.GetEntityCell(player);
        if(watch) Observe(input,frame,key,c);
        var bag = player.GetPart<InventoryPart>();
        Debug.Log($"[Walk] {frame} {key} {zone.ZoneID} {c.X},{c.Y},{(int)c.Level} T{WorldClock.CurrentTick} HP{player.GetStatValue("Hitpoints")} bag={string.Join(",",bag.Objects.Select(e=>e.BlueprintName))}");
    }
    // The atlas itself is GPU-only after upload. Read the native painter buffers.
    internal static void Art(string output)
    {
        using var palette = new PeatWorksPalette();
        var pixels = (Color32[])typeof(PeatWorksPalette).GetField("endpoints",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(palette);
        int width = 32*16, count = pixels.Length/(16*24*2);
        void Sheet(string name, int first, int n, int columns)
        {
            int rows = n/columns;
            var sheet = new Texture2D(columns*16,rows*24*2,TextureFormat.RGBA32,false);
            var data = new Color32[sheet.width*sheet.height];
            for(int p=0;p<2;p++)
            for(int i=0;i<n;i++)
            {
                int f = first+i+count*p;
                for(int y=0;y<24;y++)
                    Array.Copy(pixels,(f/32*24+y)*width+f%32*16,data,
                        (((2-p)*rows-1-i/columns)*24+y)*sheet.width+i%columns*16,16);
            }
            sheet.SetPixels32(data);
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(output,name+".png"),sheet.EncodeToPNG());
            UnityEngine.Object.Destroy(sheet);
        }
        Sheet("column",PeatWorksPalette.Pillar,40,8);
        Sheet("wall",PeatWorksPalette.Braid,80,16);
        Sheet("bed",PeatWorksPalette.RaisedBed,32,8);
        Sheet("water",PeatWorksPalette.FenWater(0,0,0) - 16*(PeatWorksRelief.Pattern(0,0)&3),64,16);
        Sheet("fan",PeatWorksPalette.Fan,8,8);
        void NewSheet(string field, string file, int n, int columns, int start = 0)
        {
            var f = typeof(PeatWorksPalette).GetField(field,
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            if (f != null) Sheet(file, (int)f.GetRawConstantValue()+start, n, columns);
        }
        NewSheet("Pipe","pipes",48,8);
        NewSheet("Gill","gills",144,16);
        NewSheet("TendedBed","return",64,16);
        NewSheet("TendedPocket","cache",4,4);
        NewSheet("SourceBed","fresh",8,8);
        NewSheet("Corbel","small",24,4);
        NewSheet("Corbel","great",36,6,24);
    }
}
