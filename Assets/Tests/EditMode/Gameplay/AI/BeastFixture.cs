using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>The player on open ground in plain view of real creatures, with the real factions, and nothing able to kill anybody by accident.</summary>
    public abstract class BeastFixture : FiftyWorldFixture
    {
        Entity oldPlayer;
        [SetUp] public void Watch()
        {
            FactionManager.Initialize(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/Factions.json"))); oldPlayer = StoryletPart.LocalPlayer; StoryletPart.LocalPlayer = Actor; Diag.ResetAll(); Diag.SetChannel("ai", true);
            var hp = Actor.GetStat("Hitpoints"); hp.Max = 5000; hp.BaseValue = 5000; Actor.GetStat("Agility").BaseValue = 1;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            MessageLog.Clear();
        }
        [TearDown] public void LookAway() { StoryletPart.LocalPlayer = oldPlayer; FactionManager.Reset(); Diag.ResetAll(); }

        protected Entity Beast(string blueprint, int x, int y = 10)
        {
            var who = Place(blueprint, x, y); var brain = who.GetPart<BrainPart>(); brain.CurrentZone = Zone; brain.Rng = new Random(5);
            who.GetPart<RenderPart>().Visible = true; return who;
        }
        protected static void Wound(Entity who) { var hp = who.GetStat("Hitpoints"); hp.Max = 500; hp.BaseValue = 499; }
        protected static void Hale(Entity who) { var hp = who.GetStat("Hitpoints"); hp.Max = 500; hp.BaseValue = 500; }
        protected static void Act(Entity who) => who.FireEventAndRelease(GameEvent.New("TakeTurn"));
        protected int Gap(Entity a, Entity b) => SpatialQuery.Distance(Zone, a, b);
        protected bool Struck => Log.Any(m => m.Contains(" hits you") || m.Contains(" misses you") || m.Contains("you for") || m.Contains("you but"));
        protected static List<string> Log => MessageLog.GetRecent(200).ToList();
        protected static string Said => string.Join("|", Log);
        protected static string[] Notes => Log.Where(m => m.StartsWith("You notice: ")).ToArray();
        protected string Look(Entity target) { var at = Zone.GetEntityCell(target); return string.Join("|", LookQueryService.BuildSnapshot(Actor, Zone, at.X, at.Y).DetailLines); }
        protected static int Told(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "ai", Kind = kind }).Records.Count;
        /// <summary>Lets it act and gives back the nearest it came.</summary>
        protected int Nearest(Entity who, int turns)
        { int near = int.MaxValue; for (int i = 0; i < turns; i++) { Act(who); near = Math.Min(near, Gap(who, Actor)); } return near; }
        protected Entity Reload(Entity from)
        {
            using var stream = new MemoryStream(); SaveGraphSerializer.SaveEntityBody(from, new SaveWriter(stream)); stream.Position = 0;
            var to = new Entity(); SaveGraphSerializer.LoadEntityBody(to, new SaveReader(stream, Factory)); return to;
        }
    }
}
