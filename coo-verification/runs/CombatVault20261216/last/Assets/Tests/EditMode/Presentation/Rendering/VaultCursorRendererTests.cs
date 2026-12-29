using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
namespace CavesOfOoo.Tests
{
    public sealed class VaultCursorRendererTests
    {
        [TestCase(false)] [TestCase(true)]
        public void VaultObservation_StationaryCursorOnlyKnowsDisclosedOccupants(bool shortLanding)
        {
            using var content=new HaulingContentScope();
            var go=new GameObject("vault observed");
            try
            {
                var z=new Zone();var p=content.Factory.CreateEntity("Player");z.AddEntity(p,10,10);
                for(int x=10;x<=12;x++)z.GetCell(x,10).Explored=z.GetCell(x,10).IsVisible=true;
                if(shortLanding)z.AddEntity(content.Factory.CreateEntity("MarlbackScrabbler"),12,10);
                var r=new WorldCursorRenderer(go.transform,null,0);r.SetZone(z);
                var s=new WorldCursorState();s.Activate(WorldCursorMode.AbilityTarget,z,12,10,10,10,2);
                r.SetCursor(s,p);var color=r.CurrentColor;var landing=r.LandingCell;
                var npc=content.Factory.CreateEntity("MarlbackScrabbler");
                var render=npc.GetPart<RenderPart>();render.Visible=false;
                z.AddEntity(npc,shortLanding?11:12,10);r.SetCursor(s,p);
                Assert.AreEqual(color,r.CurrentColor);Assert.AreEqual(landing,r.LandingCell);
                render.Visible=true;r.SetCursor(s,p);
                Assert.AreEqual(shortLanding?QudColorParser.Gray:QudColorParser.BrightRed,r.CurrentColor);
                render.Visible=false;r.SetCursor(s,p);
                Assert.AreEqual(color,r.CurrentColor);Assert.AreEqual(landing,r.LandingCell);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(false)] [TestCase(true)]
        public void PreviewSeparatesRedCreatureTargetFromYellowLanding(bool creature)
        {
            using(var c=new HaulingContentScope())
            {
                var go=new GameObject("vault preview");
                try
                {
                    var z=new Zone();var p=c.Factory.CreateEntity("Player");z.AddEntity(p,10,10);z.GetCell(12,10).Explored=z.GetCell(12,10).IsVisible=true;
                    if(creature)z.AddEntity(c.Factory.CreateEntity("MarlbackScrabbler"),12,10);
                    var r=new WorldCursorRenderer(go.transform,null,0);r.SetZone(z);
                    var s=new WorldCursorState();s.Activate(WorldCursorMode.AbilityTarget,z,12,10,10,10,2);r.SetCursor(s,p);
                    Assert.AreEqual(creature?QudColorParser.BrightRed:QudColorParser.BrightYellow,r.CurrentColor);
                    var property=typeof(WorldCursorRenderer).GetProperty("LandingCell");Assert.NotNull(property);
                    Assert.AreEqual(new Vector2Int(creature?11:12,10),property.GetValue(r));
                    for (int i=0;i<100;i++) r.SetCursor(s,p);
                    long before=System.GC.GetAllocatedBytesForCurrentThread();
                    for (int i=0;i<10000;i++) r.SetCursor(s,p);
                    Assert.AreEqual(0,System.GC.GetAllocatedBytesForCurrentThread()-before,"Cached preview must not allocate every frame.");
                    z.GetCell(12,10).IsVisible=false; r.SetCursor(s,p);
                    Assert.AreEqual(QudColorParser.Gray,r.CurrentColor);
                    Assert.AreEqual(new Vector2Int(-1,-1),r.LandingCell,"Hidden cells reveal neither a target nor a landing.");
                    r.SetZone(new Zone());Assert.False(r.IsVisible);
                    Assert.AreEqual(new Vector2Int(-1,-1),property.GetValue(r));
                }
                finally{Object.DestroyImmediate(go);}
            }
        }
    }
}
