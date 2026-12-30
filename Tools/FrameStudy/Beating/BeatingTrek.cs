using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Core.Inventory.Commands;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class GroveDepthFilm
{
    // Long seam audit only. Start a single life with the game's own wearable
    // kit and tonics. Ordinary collision, damage, hostile turns and FOV remain.
    IEnumerator Trek(BeatingRun.Take t)
    {
        var player=input.PlayerEntity;
        if(int.TryParse(Environment.GetEnvironmentVariable("COO_TREK_LEVEL"),out int tier))
        {
            for(int lv=player.GetStatValue("Level",1);lv<Math.Min(20,tier);lv++)
                player.GetStat("Experience").BaseValue+=LevelingSystem.XPToNextLevel(lv);
            LevelingSystem.CheckLevelUp(player,input.CurrentZone);
        }
        var bag=player.GetPart<InventoryPart>();
        foreach (string item in new[]{"ShadefanHood","RivetedPlate","TemperedLongSword"})
        {
            var gear=input.EntityFactory.CreateEntity(item);
            bool equipped=gear!=null && bag.AddObject(gear) &&
                InventorySystem.ExecuteCommand(new EquipCommand(gear),player,input.CurrentZone).Success;
            Debug.Log($"[Trek] {item} equipped={equipped}");
        }
        int supplies=0;
        for (int i=0;i<68;i++)
        {
            if(!bag.AddObject(input.EntityFactory.CreateEntity("HealingTonic"))) break;
            supplies++;
        }
        Debug.Log($"[Trek] supplies={supplies} head={BeatingGlareSystem.HasHeadCover(player)}");
        var end=new WaitForEndOfFrame();
        var hp=player.GetStat("Hitpoints");
        int danger=hp.Value-12;
        Debug.Log($"[Trek] level={player.GetStatValue("Level",1)} hp={hp.Value}");
        using var log=new StreamWriter(FileAt(t.Name+".tsv")) {AutoFlush=true};
        log.WriteLine("frame\tcommand\tzone\tx\ty\tlevel\ttick\tseason\train\tcamera\txWorld\tyWorld\tscreen\thp\taction");
        int frame=0;
        for (int i=0;i<t.Hold;i++)
        {
            Press(i==2?Key.F5:Key.None);
            yield return null;
        }
        var place=input.CurrentZone;
        log.WriteLine($"{frame++}\t-\t{BeatingRun.CameraMark(input)}\t{hp.Value}\t0");
        Photograph(t.Name+"-out");
        var state=typeof(InputHandler).GetField("_inputState",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int held=0;
        for (int i=0;i<t.Keys.Length;)
        {
            if (held>0) yield return new WaitForSecondsRealtime(.20f);
            bool drink=false;
            var at=place.GetEntityCell(player);
            string mode=state.GetValue(input).ToString();
            if (mode=="Normal" && hp.Value<=danger && (held==0 || held%3==1))
            {
                var tonic=bag.Objects.FirstOrDefault(e=>e.BlueprintName=="HealingTonic");
                if (tonic!=null)
                {
                    drink=InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(tonic,"ApplyTonic"),player,place).Success;
                    Debug.Log($"[Trek] drink={drink} hp={hp.Value}");
                }
            }
            char action=mode=="AnnouncementOpen"?'E':drink?'.':mode=="Normal"?t.Keys[i]:'-';
            for(int k=0;k<t.Spacing;k++)
            {
                Press(k==0?Command(action):Key.None);
                yield return null;
                yield return end;
                var zone=input.CurrentZone;
                var c=zone?.GetEntityCell(player);
                if (c==null || held>66)
                {
                    Photograph(t.Name+"-stopped");
                    Debug.LogError($"[Trek] Stopped before {i} at {at.X},{at.Y} hp={hp.Value} tick={WorldClock.CurrentTick}");
                    Application.Quit(4);
                    yield break;
                }
                if (zone!=place && k==0) BeatingRun.Synchronize(input);
                log.WriteLine($"{frame++}\t{(k==0?action:'-')}\t{BeatingRun.CameraMark(input)}\t{hp.Value}\t{i}");
            }
            if (input.CurrentZone!=place)
            {
                place=input.CurrentZone;
                Photograph(t.Name+"-"+i.ToString("D4"));
            }
            if (place.GetEntityCell(player)!=at) { ++i;held=0; }
            else
            {
                ++held;  // A bump attack or active reaction can take a turn.
                if (held%10==0)
                    Debug.Log($"[Trek] blocked at {at.X},{at.Y} action={action} mode={mode}");
            }
        }
        for (int i=0;i<t.Hold;i++)
        {
            Press(i==2?Key.F5:Key.None);
            yield return null;
        }
        Photograph(t.Name+"-back");
    }
}
