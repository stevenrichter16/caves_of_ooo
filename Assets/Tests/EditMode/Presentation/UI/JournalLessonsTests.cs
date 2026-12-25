using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S5: Field notes keep what was seen.</summary>
    public class JournalLessonsTests
    {
        Entity oldPlayer; GameObject host; QuestLogUI ui;
        [SetUp] public void SetUp()
        {
            oldPlayer = StoryletPart.LocalPlayer; TileReactionSystem.ResetForTests();
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
            host = new GameObject("lessons journal"); ui = host.AddComponent<QuestLogUI>(); ui.Tilemap = host.AddComponent<Tilemap>();
        }
        [TearDown] public void TearDown()
        { Object.DestroyImmediate(host); StoryletPart.LocalPlayer = oldPlayer; TileReactionSystem.ResetForTests(); }

        string Notes()
        {
            typeof(QuestLogUI).GetMethod("Rebuild", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(ui, null);
            return string.Join(" ", (List<string>)typeof(QuestLogUI).GetField("_noteLines", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui));
        }
        [Test] public void FieldNotesListALessonOnlyAfterItWasSeen()
        {
            var player = StoryletPart.LocalPlayer = new Entity();
            StringAssert.DoesNotContain("Seen and worked out", Notes());
            player.Properties[WorldLessons.Prefix + "water-freezes"] = "1";
            string notes = Notes();
            StringAssert.Contains("Seen and worked out", notes); StringAssert.Contains("Cold turns wet ground to ice", notes);
            StringAssert.DoesNotContain("Oil on the ground", notes);
        }
    }
}
