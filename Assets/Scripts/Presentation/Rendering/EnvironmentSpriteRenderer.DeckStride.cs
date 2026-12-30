using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // Only single-tile creatures without an animated actor view.
        // Keep the last actual paint so an unseen departure never supplies
        // a moving body. The real upper object remains the sole figure.
        Dictionary<Vector3Int,(Cell Cell,Entity Owner)> deckWalkers;
        static readonly Matrix4x4 DeckLift=Matrix4x4.Translate(Vector3.up*(ArchwayArt.FootInset/16f));

        void ClearDeckWalkers()
        {
            if(deckWalkers==null)return;
            foreach(var last in deckWalkers.Values) _tileWalks.Remove(last.Owner);
            deckWalkers.Clear();
        }

        void RememberDeckWalker(Vector3Int pos,Cell cell,Entity owner)
        {
            if(owner==null)
            {
                if(deckWalkers!=null && deckWalkers.Remove(pos))
                    DeckPose(pos,Matrix4x4.identity,Matrix4x4.identity,Matrix4x4.identity);
                return;
            }
            deckWalkers??=new();
            deckWalkers[pos]=(cell,owner);
            if(_tileWalks.TryGetValue(owner,out var walk) && walk.Cell==cell)
                AdvanceDeckWalker(pos,owner,walk);
            else DeckPose(pos,DeckLift,Matrix4x4.identity,Matrix4x4.identity);
        }

        static void PlaceLayer(Tilemap map,Vector3Int pos,Matrix4x4 next)
        {
            if(!map || !map.HasTile(pos) || map.GetTransformMatrix(pos)==next)return;
            map.SetTransformMatrix(pos,next);
            Perf.TilemapWrites++;
        }

        void DeckPose(Vector3Int pos,Matrix4x4 figure,Matrix4x4 lid,Matrix4x4 shade)
        {
            PlaceLayer(upperObjects,pos,figure);
            PlaceLayer(upperLids,pos,lid);
            PlaceLayer(upperShadows,pos,shade);
        }

        bool AdvanceDeckWalker(Vector3Int pos,Entity owner,TileWalk walk)
        {
            var cell=walk.Cell;
            if(deckWalkers==null || !deckWalkers.TryGetValue(pos,out var current) ||
                current.Owner!=owner || current.Cell!=cell)return false;
            if(!RenderingEnabled || !FlatPixelGreyboxEnabled || !cell.IsVisible || !cell.Explored ||
                cell.ParentZone!=upperZone || upperZone.GetEntityCell(owner)!=cell || UpperOwner(cell)!=owner)
            {
                DeckPose(pos,DeckLift,Matrix4x4.identity,Matrix4x4.identity);
                return false;
            }
            var offset=TileActorOffset(owner,cell,out var rotation,out var scale);
            var motion=Matrix4x4.TRS(offset,rotation,scale);
            // The landing is already raised by its transform. Add the
            // inset only once. Leave bounding and lean off the footprint.
            var trace=CellStride.Snap(walk.Trace);
            DeckPose(pos,DeckLift*motion,motion,Matrix4x4.Translate(trace));
            return walk.Stride.Active && _walkClock-walk.Started<walk.Duration;
        }
    }
}
