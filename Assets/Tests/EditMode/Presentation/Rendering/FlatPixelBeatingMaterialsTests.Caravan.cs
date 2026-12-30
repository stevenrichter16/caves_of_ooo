using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void AlternatePlatformPreviewsKeepTheirOwnWaystationCloth()
        {
            var prior=ArchwayArt.PlatformSetting;
            try
            {
                zone=manager.GetZone("Overworld.19.13.0");
                manager.SetActiveZone(zone);
                Reveal(zone);
                foreach(var cell in zone.UpperCells)cell.Explored=cell.IsVisible=true;
                foreach(var style in new[]{PlatformArtMode.Polished,PlatformArtMode.Native,
                                        PlatformArtMode.Pastoral,PlatformArtMode.PastoralForms})
                {
                    ArchwayArt.PlatformSetting=style;
                    using var art=new ArchwayArt(zone);
                    Assert.False(art.Desert,style.ToString());
                    Assert.True(art.RefreshAwning(zone));
                    Assert.True(art.AwningTile(41,5));
                    var motion=art.Breeze(2,new Vector4(-1,0,1,.1f),false);
                    Assert.AreEqual(-32,motion.x);
                    Assert.Zero(motion.y);
                }
            }
            finally { ArchwayArt.PlatformSetting=prior; }
        }

        [Test]
        public void AReversingGustCarriesTheFringePastTheLastStitchAndPinsTheTies()
        {
            var poses=new System.Collections.Generic.HashSet<int>();
            bool after=false;
            for(int phase=-32;phase<32;phase++)
            {
                int right=ArchwayArt.TradeWind.Pose(phase,1f,1);
                int left=ArchwayArt.TradeWind.Pose(phase,1f,-1);
                poses.Add(right);
                poses.Add(left);
                Assert.Zero(ArchwayArt.TradeWind.Pose(phase,.05f,-1));
                Assert.AreEqual(right,ArchwayArt.TradeWind.Pose(phase+32,1f,1));
                Assert.Zero(ArchwayArt.TradeWind.LiftAt(9,right));
                Assert.Zero(ArchwayArt.TradeWind.LiftAt(38,right));
                bool level=true;
                for(int x=0;x<48;x++)
                {
                    int lift=ArchwayArt.TradeWind.LiftAt(x,right);
                    int pull=ArchwayArt.TradeWind.Swing(x,right);
                    Assert.LessOrEqual(System.Math.Abs(lift),1);
                    Assert.LessOrEqual(System.Math.Abs(pull),3);
                    Assert.AreEqual(lift,ArchwayArt.TradeWind.LiftAt(47-x,left));
                    Assert.AreEqual(-pull,ArchwayArt.TradeWind.Swing(47-x,left));
                    level&=lift==0;
                }
                if(level && ArchwayArt.TradeWind.Swing(31,right)!=0)after=true;
            }
            Assert.True(after);
            CollectionAssert.AreEquivalent(System.Linq.Enumerable.Range(0,ArchwayArt.TradeWind.Count),poses);
        }

        [TestCase("Overworld.19.13.0",41,5,true)]
        [TestCase("Overworld.2.15.0",46,17,false)]
        public void AWorkingSailKeepsNineStonesThroughWindWeatherAndDamage(string address,int x,int y,bool water)
        {
            var prior=ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                zone=manager.GetZone(address);
                manager.SetActiveZone(zone);
                Reveal(zone);
                foreach(var cell in zone.UpperCells)cell.Explored=cell.IsVisible=true;
                Assert.True(zone.HasWaystation,address);
                Assert.AreEqual(water,zone.IsWaterCourt);
                var peg=zone.GetCell(x,y,WalkLevel.Upper);
                Assert.NotNull(peg,address);
                Entity cloth=null;
                foreach(var e in peg.Objects)if(e.HasPart<ShadePart>())cloth=e;
                Assert.NotNull(cloth);
                using var art=new ArchwayArt(zone);
                Assert.True(art.RefreshAwning(zone));
                var intact=art.AwningTile(x,y);
                Assert.True(intact);
                var sheet=intact.sprite.texture;
                Assert.AreEqual(FilterMode.Point,sheet.filterMode);
                var updates=sheet.updateCount;
                var calm=art.Breeze(1,Vector4.zero,false);
                Assert.GreaterOrEqual(calm.x,0);
                Assert.Zero(calm.y);
                Assert.Zero(calm.z,"Never project dry dune grains across brick.");
                var visits=new System.Collections.Generic.HashSet<float>();
                for(int i=0;i<800;i++)
                {
                    int sign=i<400 ? 1 : -1;
                    var motion=art.Breeze(i/24f,new Vector4(sign,0,1,.74f),i%2==1);
                    visits.Add(motion.y);
                    Assert.Zero(motion.z);
                    Assert.AreEqual(calm.x,motion.x);
                    Assert.AreEqual(calm.w,motion.w);
                    Assert.Zero(motion.y%27);
                    Assert.Less(motion.x+motion.y+26,motion.w);
                }
                Assert.GreaterOrEqual(visits.Count,5);
                Assert.LessOrEqual((calm.w+9)*16*art.SliceHeight,sheet.width*sheet.height);
                Assert.AreSame(intact,art.AwningTile(x,y));
                Assert.AreEqual(updates,sheet.updateCount);
                var strength=cloth.GetPart<DestructiblePart>();
                strength.HP=strength.MaxHP-1;
                Assert.True(art.RefreshAwning(zone));
                var worn=art.AwningTile(x,y);
                Assert.AreNotSame(intact,worn);
                strength.HP=1;
                Assert.True(art.RefreshAwning(zone));
                Assert.AreNotSame(worn,art.AwningTile(x,y));
                int covered=0;
                foreach(var cell in zone.UpperCells)
                {
                    var tile=art.AwningTile(cell.X,cell.Y);
                    Assert.AreEqual(ShadePart.CoversFromAbove(zone,cell),tile!=null);
                    if(!tile)continue;
                    covered++;
                    Assert.AreSame(sheet,tile.sprite.texture);
                    Assert.False(ShadePart.Covers(zone,zone.GetCell(cell.X,cell.Y)));
                }
                Assert.AreEqual(9,covered);
                foreach(var cell in new[]{peg,zone.GetCell(x,y)})
                {
                    cell.IsVisible=false;
                    Assert.True(art.RefreshAwning(zone));
                    Assert.IsNull(art.AwningTile(x,y));
                    Assert.Zero(art.Breeze(4,new Vector4(1,0,1,0),false).y);
                    cell.IsVisible=true;
                    Assert.True(art.RefreshAwning(zone));
                }
                Assert.True(zone.RemoveEntity(cloth));
                Assert.True(art.RefreshAwning(zone));
                foreach(var cell in zone.UpperCells)Assert.IsNull(art.AwningTile(cell.X,cell.Y));
                Assert.AreEqual(updates,sheet.updateCount);
            }
            finally { ArchwayArt.PlatformSetting=prior; }
        }
    }
}
