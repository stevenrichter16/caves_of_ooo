using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using UnityEngine;
namespace CavesOfOoo.Tests
{
    public sealed class MireComparison
    {
        [TestCase(1,false)] [TestCase(64,false)] [TestCase(1729,false)]
        [TestCase(1,true)] [TestCase(64,true)] [TestCase(1729,true)]
        public void OriginalWaterCheck(int seed, bool loadLiquids)
        {
            LiquidRegistry.ResetForTests();
            try
            {
                if (loadLiquids) LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath,
                    "Resources/Content/Data/LiquidDefinitions"), "*.json").Select(File.ReadAllText));
                var actor = SoddenDistrictGenerationTests.Factory().CreateEntity("MirePool");
                var id = actor.GetPart<TileStateSourcePart>().EffectiveCoating;
                Debug.Log("PEAT_WATER_COMPARISON: seed=" + seed + " loaded=" + loadLiquids + " coating=" + id);
                new SoddenDistrictGenerationTests().NativeOwnersExposeFiniteWorkStockAndAnInhabitedPreparationStop(seed);
            }
            finally { LiquidRegistry.ResetForTests(); }
        }
    }
}
