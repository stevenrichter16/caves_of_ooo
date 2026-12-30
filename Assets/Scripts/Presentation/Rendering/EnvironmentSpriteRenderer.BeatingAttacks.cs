using CavesOfOoo.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // Visual receipts own neither the hit result nor the turn clock.
        // Watch both ends. Never complete a stroke into newly hidden ground.
        struct DesertStrike
        {
            internal Entity Actor, Target;
            internal Cell From, To;
            internal float Age;
            internal bool Through;
            internal int Phase => Age<.038f?0:Age<.08f?1:Age<.131f?2:Age<.19f?3:-1;

            internal bool InView(Zone zone) =>
                From.ParentZone==zone && PresentAt(Actor,From) && PresentAt(Target,To) &&
                (From.X==To.X || From.Y==To.Y ||
                    zone.GetCell(From.X,To.Y) is { IsVisible:true,Explored:true } &&
                    zone.GetCell(To.X,From.Y) is { IsVisible:true,Explored:true });
        }

        readonly List<DesertStrike> desertStrikes=new(4);
        BeatingFightSheet fightSheet;

        void OnDesertStrike(Entity actor,Entity target,Zone zone)
        {
            if(!RenderingEnabled || !FlatPixelGreyboxEnabled || !enabled || !DrawingOpenFlats ||
                zone==null || zone!=foliageZone || actor?.BlueprintName!="SkeletalSentry" ||
                target==null || actor==target) return;
            var from=zone.GetEntityCell(actor);
            var to=zone.GetEntityCell(target);
            if(from==null || to==null || from==to || Mathf.Abs(to.X-from.X)>1 || Mathf.Abs(to.Y-from.Y)>1) return;
            var stroke=new DesertStrike { Actor=actor, Target=target, From=from, To=to, Age=-1 };
            if(!stroke.InView(zone)) return;
            for(int i=desertStrikes.Count-1;i>=0;i--)
                if(desertStrikes[i].Actor==actor) desertStrikes.RemoveAt(i);
            desertStrikes.Add(stroke);
            _lastAfflictionStep=-1;
        }

        void OnDesertHit(Entity actor,Entity target,Zone zone,Entity weapon,bool critical)
        {
            // Only the matching, just-issued blow can draw through the
            // opponent. A parry, miss or later damage leaves a shorter arc.
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.Age>=0 || stroke.Actor!=actor || stroke.Target!=target ||
                    stroke.From.ParentZone!=zone) continue;
                stroke.Through=true;
                desertStrikes[i]=stroke;
                return;
            }
        }

        bool AdvanceDesertStrikes(float delta)
        {
            bool changed=false;
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                int old=stroke.Phase;
                if(stroke.Age<0)stroke.Age=0;
                else if(!_flatStateOwner || !_flatStateOwner.Paused)stroke.Age+=delta;
                if(stroke.Phase<0 || !DrawingOpenFlats || !stroke.InView(foliageZone))
                {
                    desertStrikes.RemoveAt(i);
                    changed=true;
                    continue;
                }
                changed|=old!=stroke.Phase;
                desertStrikes[i]=stroke;
            }
            return changed;
        }

        Tile DesertStrikeFrame(StaticAfflictionBody body,bool free,bool west)
        {
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.Actor!=body.Owner) continue;
                if(!free || !DrawingOpenFlats || body.Cell!=stroke.From ||
                    !_beating.IsSentry(body.Source) || !stroke.InView(foliageZone))
                {
                    desertStrikes.RemoveAt(i);
                    return null;
                }
                return (fightSheet??=new BeatingFightSheet()).Frame(
                    stroke.To.X-stroke.From.X,stroke.To.Y-stroke.From.Y,west,
                    stroke.Phase,_beating.WearingHelm(body.Source),stroke.Through);
            }
            return null;
        }
    }
}
