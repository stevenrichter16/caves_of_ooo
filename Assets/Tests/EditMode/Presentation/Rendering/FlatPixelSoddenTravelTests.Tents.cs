using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        // Tent towns use the regular desert ground and one additional
        // point-filtered page for the actual site. Verify the page owned
        // by this renderer, rather than accepting any custom texture.
        static bool TentArt(Paint p,string address,UnityEngine.Tilemaps.Tile t)
        {
            if(!t || !t.sprite)return false;
            var relief=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
            string name=address==LastCounterCompositionPlan.ZoneID?"Last Counter · consignments":
                address==StillleafSaltVault.ZoneId?"The Salt-Vault · index":
                address==FirstTentCompositionPlan.ZoneID?"First Tent · the oath":"Wellmeet · woven walls";
            return t.sprite.texture==(Read(relief,"shelterSheet") as Texture2D) &&
                t.sprite.texture.name==name && t.sprite.texture.filterMode==FilterMode.Point &&
                t.sprite.rect.width==16 && t.sprite.rect.height==24;
        }

        [Test] public void GuestScalesUseAllThreePublishedConditionsAndYieldToOtherArt()
        {
            zone=Attach(WellmeetCompositionPlan.ZoneID);
            Add("Sand");
            var scale=Add("PanScales").GetPart<RenderPart>();
            using var p=new Paint(world,zone);
            var seen=new HashSet<UnityEngine.Tilemaps.Tile>();
            foreach(string cue in new[]{"&y","&W","&c"})
            {
                scale.ColorString=cue;
                p.Dirty(X,Y);p.Step();
                Assert.True(TentArt(p,zone.ZoneID,p.At(X,Y)));
                Assert.True(seen.Add(p.At(X,Y)));
            }
            scale.VisualVariant="custom";
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)) || TentArt(p,zone.ZoneID,p.At(X,Y)));
        }

        [Test] public void GuestSheetsAreBuiltOnDemandAndReleasedTogether()
        {
            zone=Attach(WellmeetCompositionPlan.ZoneID);
            Add("Sand");Add("TentWall");
            Texture2D common,village,desert;
            using (var p=new Paint(world,zone))
            {
                p.Step();
                var relief=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
                common=p.GroundAt(X,Y).sprite.texture;
                village=p.At(X,Y).sprite.texture;
                Assert.AreNotSame(common,village);
                Assert.IsNull(Read(relief,"crossings"));
                var villageZone=zone;
                zone=Attach("Overworld.19.14.0");
                Add("Sand");Add("DuneCrest");
                p.Renderer.SetZone(zone);p.Step();
                desert=p.At(X,Y).sprite.texture;
                Assert.AreNotSame(village,desert);
                Assert.AreSame(desert,Read(relief,"crossings"));
                manager.SetActiveZone(villageZone);
                p.Renderer.SetZone(villageZone);p.Step();
                Assert.AreSame(village,p.At(X,Y).sprite.texture);
                Assert.AreSame(common,p.GroundAt(X,Y).sprite.texture);
            }
            Assert.False(common || village || desert);
        }

        [TestCase(WellmeetCompositionPlan.ZoneID)]
        [TestCase(FirstTentCompositionPlan.ZoneID)]
        public void GuestClothLinksOnlyToVisibleIntactShelters(string id)
        {
            zone=Attach(id);
            Add("Sand");Add("Sand",X+1,Y);
            var wall=Add("TentWall");
            using var p=new Paint(world,zone);
            p.Step();
            var end=p.At(X,Y);
            Assert.True(TentArt(p,id,end));
            var east=Add("TentWall",X+1,Y);
            p.Dirty(X+1,Y);p.Step();
            var linked=p.At(X,Y);
            Assert.True(TentArt(p,id,linked));
            Assert.AreNotSame(end,linked);
            zone.GetCell(X+1,Y).IsVisible=false;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(end,p.At(X,Y));
            zone.GetCell(X+1,Y).IsVisible=true;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(linked,p.At(X,Y));
            Assert.True(zone.RemoveEntity(east));
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(end,p.At(X,Y));
            Assert.True(DryArt(p.GroundAt(X+1,Y)));
            wall.GetPart<RenderPart>().VisualID="different";
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)) || TentArt(p,zone.ZoneID,p.At(X,Y)));
        }

        [TestCase(WellmeetCompositionPlan.ZoneID)]
        [TestCase(FirstTentCompositionPlan.ZoneID)]
        public void GuestArrivalFindsTheClothAndTheWaterOnSolidGround(string id)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(id); manager.SetActiveZone(zone); Reveal(zone);
            using var paint=new Paint(world,zone);
            int version=zone.EntityVersion;
            paint.Step();
            var missing=new HashSet<string>();
            int poles=0,wells=0;
            foreach(var e in zone.GetReadOnlyEntities())
            {
                var cell=zone.GetEntityCell(e);
                if(cell.GetTopVisibleObject()!=e) continue;
                int x=cell.X,y=cell.Y;
                string name=e.BlueprintName;
                if(name=="GuestClothPole")poles++;
                if(name=="Well")wells++;
                if(name is "GuestClothPole" or "TentWall" or "Well" or "WellGroundMarker"
                    or "TentRightHost" or "SaltMaster" or "PanScales" or "WellmeetGuestLocker")
                    if(name=="WellGroundMarker" ? !DryArt(paint.At(x,y)) : !TentArt(paint,id,paint.At(x,y)))missing.Add(name);
                if(!DryArt(paint.GroundAt(x,y)) && !TentArt(paint,id,paint.GroundAt(x,y)))missing.Add("under "+name);
            }
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreEqual(2,wells);
            Assert.AreEqual(id==WellmeetCompositionPlan.ZoneID?1:5,poles);
            Assert.IsEmpty(missing,string.Join(", ",missing));
        }
    }
}
