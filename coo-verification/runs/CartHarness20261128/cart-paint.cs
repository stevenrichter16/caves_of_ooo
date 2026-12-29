var renderer=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.EnvironmentSpriteRenderer>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var map=(UnityEngine.Tilemaps.Tilemap)renderer.GetType().GetField("_overlayTilemap",flags).GetValue(renderer);
var pos=new UnityEngine.Vector3Int(62,CavesOfOoo.Core.Zone.Height - 1 - 2,0);
var color=map.GetColor(pos);
return new {tile=map.GetTile(pos)?.name,color=new[]{color.r,color.g,color.b,color.a}};
