using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using System;
using System.IO;
using System.Linq;
using UnityEngine.InputSystem;

public sealed partial class GroveDepthFilm
{
    // Offline video is stepped at the playback rate even if the interval
    // between two encoded frames differs. Use the same clock for the
    // spell as the feet. Limit this to these matched films, never timing.
    internal static bool CapturingSpell { get; private set; }

    // Only on the stand-alone fire walks. Use the traveler's own starting
    // slot. Do not force ignition, change hitpoints, or suppress spread.
    sealed class FireWalk : IDisposable
    {
        const string Spell="CommandFlamingHands";
        readonly StreamWriter states;
        string previous;
        readonly bool paired=Option("SYNC")=="1";
        readonly int trial=int.TryParse(Option("BURN_TRIAL"),out int n) ? n : 0;
        readonly System.Collections.Generic.HashSet<BurningEffect> rolls=new();

        internal FireWalk(string path)
        {
            CapturingSpell=true;
            states=new StreamWriter(path){ AutoFlush=true };
            states.WriteLine("frame\ttick\thp\tcooldown\tbrush\tburning\tash");
        }

        static int Slot(Entity actor)
        {
            var powers=actor.GetPart<ActivatedAbilitiesPart>();
            for(int i=0;i<ActivatedAbilitiesPart.SlotCount;i++)
                if(powers.GetAbilityBySlot(i)?.Command==Spell)return i;
            throw new InvalidOperationException("Flaming Hands is not bound");
        }

        internal static Key Cast(Entity actor)
        {
            int n=Slot(actor);
            return (Key)Enum.Parse(typeof(Key),"Digit"+(n+1)%10);
        }

        internal void Sample(int frame,InputHandler input)
        {
            var actor=input.PlayerEntity;
            var slot=actor.GetPart<ActivatedAbilitiesPart>().GetAbilityBySlot(Slot(actor));
            var zone=input.CurrentZone;
            var all=zone.GetReadOnlyEntities();
            var fires=all.Where(e=>e.HasEffect<BurningEffect>()).Select(e=>
            {
                var c=zone.GetEntityCell(e);
                // ThermalPart gives each new plant fire a fresh wall-clock
                // Random. Pair only those rolls, once, in synchronized
                // captures. Leave durations, fuel, spread and damage intact.
                if(paired && c!=null && e.BlueprintName=="DryBrush" &&
                    e.GetEffect<BurningEffect>() is BurningEffect lit && rolls.Add(lit))
                {
                    var address=WorldMap.FromZoneID(zone.ZoneID);
                    int basis=BeatingRun.Seed*397+address.x*211+address.y*53;
                    int key=unchecked(basis*2017+c.X+Zone.Width*c.Y+347*trial);
                    lit.Rng=new Random(key);
                }
                return $"{e.BlueprintName}@{c?.X},{c?.Y}={e.GetPart<DestructiblePart>()?.HP}/{c?.IsVisible}";
            });
            int brush=all.Count(e=>e.BlueprintName=="DryBrush");
            int ash=all.Count(e=>e.BlueprintName=="Ash");
            string row=$"{input.TurnManager.TickCount}\t{actor.GetStatValue("Hitpoints")}\t{slot.CooldownRemaining}\t{brush}\t{string.Join(" ",fires.OrderBy(s=>s))}\t{ash}";
            if(previous!=row)states.WriteLine($"{frame}\t{row}");
            previous=row;
        }

        public void Dispose()
        {
            CapturingSpell=false;
            states.Dispose();
        }
    }
}
