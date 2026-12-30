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
        public void AVisibleMissClearsTheHoodAndLeavesTheLegacyDashAlone()
        {
            var grid=new GameObject("Beating miss",typeof(Grid));
            grid.GetComponent<Grid>().cellSize=new Vector3(1,1.5f,0);
            var plane=new GameObject("Readouts",typeof(Tilemap),typeof(TilemapRenderer));
            plane.transform.SetParent(grid.transform,false);
            var map=plane.GetComponent<Tilemap>();
            var renderer=new AsciiFxRenderer(map);
            var pos=new Vector3Int(X,Zone.Height-1-Y);
            try
            {
                Matrix4x4 Show(Zone here,bool compact,string color)
                {
                    renderer.SetZone(here);
                    renderer.CompactReadouts=compact;
                    renderer.AcceptRequest(new AsciiFxRequest
                    {
                        Zone=here, Type=AsciiFxRequestType.Particle, X=X, Y=Y, Glyph='-', ColorString=color, Lifetime=.15f
                    });
                    renderer.Update(0);
                    Assert.IsNotNull(map.GetTile(pos));
                    return map.GetTransformMatrix(pos);
                }
                Assert.AreEqual(Matrix4x4.identity,Show(zone,false,"&y"));
                Assert.AreEqual(Matrix4x4.identity,Show(zone,true,"&R"));
                var far=new Zone("Distant");
                far.GetCell(X,Y).Explored=far.GetCell(X,Y).IsVisible=true;
                Assert.AreEqual(Matrix4x4.identity,Show(far,true,"&y"));
                var legacy=map.GetTile(pos);
                Assert.AreEqual(Matrix4x4.identity,Show(zone,true,"&y"));
                var mark=map.GetTile<Tile>(pos);
                Assert.AreNotSame(legacy,mark);
                var sprite=mark.sprite;
                int y=(int)sprite.rect.y;
                for(int i=0;i<24;i++)
                for(int j=0;j<16;j++)
                {
                    var p=sprite.texture.GetPixel(j,y+i);
                    bool ink=i>=21 && j>=9;
                    Assert.AreEqual(ink?1f:0f,p.a);
                    if(ink) Assert.AreEqual(i==22 && j>9 && j<15,p.r>.5f);
                }
                Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);
                Assert.IsFalse(renderer.HasBlockingFx);
                zone.GetCell(X,Y).IsVisible=false;
                renderer.Update(.02f);
                Assert.IsNull(map.GetTile(pos));
                zone.GetCell(X,Y).IsVisible=true;
                renderer.Update(.2f);
                Assert.IsNull(map.GetTile(pos));
            }
            finally
            {
                renderer.CompactReadouts=false;
                Object.DestroyImmediate(grid);
            }
        }
    }
}
