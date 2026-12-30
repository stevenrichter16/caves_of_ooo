using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void BrokenOrdersReadLowerThanRealBlockingPillars()
        {
            var form=new BeatingForms();
            int Top()
            {
                int i=0;
                while(i<form.Pixels.Length && form.Pixels[i]==0) i++;
                Assert.Less(i,form.Pixels.Length);
                Assert.AreEqual(21,System.Array.FindLastIndex(form.Pixels,c=>c!=0)/16);
                return i/16;
            }
            form.Capital();
            Assert.Less(Top(),3);
            for(int i=0;i<8;i++)
            {
                form.Fragment(i);
                Assert.That(Top(),Is.InRange(8,12));
                for(int y=0;y<24;y++)
                {
                    Assert.Zero(form.Pixels[y*16],"Touches neighbor to the west");
                    Assert.Zero(form.Pixels[y*16+15],"Touches neighbor to the east");
                }
            }
            for(int i=0;i<4;i++)
            {
                form.Spalls(i);
                Assert.GreaterOrEqual(Top(),12);
            }
        }

        [Test]
        public void FiveBrokenShaftsHaveDifferentOutlinesInEveryRotation()
        {
            zone=Attach("Overworld.6.18.0");
            using var art=new BeatingImprint();
            art.Prepare(zone);
            for(int angle=0;angle<4;angle++)
            {
                int seen=0;
                foreach(var point in new[]{(1,0),(0,1),(1,1),(1,2),(2,2)})
                {
                    var (u,v)=point;
                    for(int i=0;i<angle;i++) (u,v)=(-v,u);
                    int member=1<<art.MemberAt(35+u,18+v);
                    Assert.Zero(seen&member);
                    seen|=member;
                }
            }
        }

        [Test]
        public void ActualFragmentGroupKeepsSixDifferentBreaksAndNoCollision()
        {
            zone=Attach("Overworld.6.18.0");
            var seen=new System.Collections.Generic.HashSet<Tile>();
            for(int y=Y;y<Y+3;y++)
            for(int x=X;x<X+2;x++)
            {
                Add("SandstoneFloor",x,y);
                var part=Add("BrokenColumn",x,y);
                var cell=View(x,y);
                Assert.True(cell.LocalGround);
                Assert.AreSame(part,cell.Owner);
                Assert.False(cell.BlocksMovement);
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            for(int y=Y;y<Y+3;y++)
            for(int x=X;x<X+2;x++)
            {
                var tile=paint.At(x,y);
                Assert.IsNotNull(tile);
                Assert.True(seen.Add(tile),"Repeated break beside another");
                Assert.AreEqual("The Beating",tile.sprite.texture.name);
                Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size);
                Assert.AreEqual(new Vector2(8,12),tile.sprite.pivot);
                Assert.AreEqual(FilterMode.Point,tile.sprite.texture.filterMode);
                Assert.AreEqual(Tile.ColliderType.None,tile.colliderType);
            }
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.False(seen.Contains(paint.At(X,Y)));
            Assert.True(seen.Contains(paint.At(X+1,Y)));
        }

        [TestCase("Pillar")]
        [TestCase("SandstoneWall")]
        public void LooseBreaksRequireActualWreckage(string obstacle)
        {
            zone=Attach("Overworld.19.12.0");
            Add("SandstoneFloor");
            var stone=Add(obstacle);
            var factory=DestructionSystem.EntityFactoryRef;
            using var paint=new Paint(world,zone);
            paint.Step();
            var whole=paint.At(X,Y);
            Assert.True(View().BlocksMovement);
            try
            {
                DestructionSystem.EntityFactoryRef=content.Factory;
                Assert.AreEqual(DestroyVerdict.Destroyed,DestructionSystem.Damage(stone,999,null,zone));
                paint.Step();
                var wreckage=View();
                Assert.AreEqual("Rubble",wreckage.Owner?.BlueprintName);
                Assert.False(wreckage.BlocksMovement);
                var loose=paint.At(X,Y);
                Assert.AreNotSame(whole,loose);
                Assert.IsNotNull(loose);
                Assert.AreSame(whole.sprite.texture,loose.sprite.texture);
                Assert.LessOrEqual(loose.sprite.rect.yMax,loose.sprite.texture.height);
                Assert.AreEqual(27*24,loose.sprite.texture.height,"No extra atlas row");
                var rubble=wreckage.Owner;
                var render=rubble.GetPart<RenderPart>();
                render.VisualID="alternate-monument";
                paint.Dirty(X,Y);paint.Step();
                Assert.AreNotSame(loose,paint.At(X,Y));
                render.VisualID=null;
                paint.Dirty(X,Y);paint.Step();
                Assert.AreSame(loose,paint.At(X,Y));
                Assert.True(zone.RemoveEntity(rubble));
                paint.Dirty(X,Y);paint.Step();
                Assert.AreNotSame(loose,paint.At(X,Y));
            }
            finally { DestructionSystem.EntityFactoryRef=factory; }
        }
    }
}
