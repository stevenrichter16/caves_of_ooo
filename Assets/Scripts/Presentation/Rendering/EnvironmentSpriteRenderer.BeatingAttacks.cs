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

        internal bool DesertStroke(Sprite sprite) => fightSheet!=null && fightSheet.Contains(sprite);

        internal bool WaitingForDesertImpact(Entity target, Cell at)
        {
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(!stroke.Through || stroke.Target!=target || stroke.To!=at || !DrawingOpenFlats ||
                    !stroke.InView(foliageZone)) continue;
                // The queue can be drained before or after the tile body pass.
                if(stroke.Age>=0 && _bodyFrame!=Time.frameCount) stroke.Age+=CellStride.FrameDelta;
                if(stroke.Phase==0) return true;
            }
            return false;
        }

        void OnDesertStrike(Entity actor,Entity target,Zone zone)
        {
            if(!RenderingEnabled || !FlatPixelGreyboxEnabled || !enabled || !DrawingOpenFlats ||
                zone==null || zone!=foliageZone || actor?.BlueprintName is not ("SkeletalSentry" or "Scorpion") ||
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
                    stroke.From.ParentZone!=zone ||
                    weapon?.BlueprintName!=(actor.BlueprintName=="Scorpion"?"NaturalWeapon_sting":"NaturalWeapon_bone blade")) continue;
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

        static bool CanUseSting(StaticAfflictionBody body) =>
            body.Source is SeasonalStandTile && body.Source.sprite &&
            body.Source.sprite.name=="Scorpion 0" && body.Source.sprite.texture.name=="scorpion_sand" &&
            body.Owner.GetProperty("NaturalWeapon")=="ScorpionSting" &&
            body.Owner.GetPart<InventoryPart>()?.GetEquippedWithPart<MeleeWeaponPart>()==null;

        Tile DesertStrikeFrame(StaticAfflictionBody body,bool free,bool west)
        {
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.Actor!=body.Owner) continue;
                bool sting=body.Owner.BlueprintName=="Scorpion";
                if(!free || !DrawingOpenFlats || body.Cell!=stroke.From ||
                    !(sting?CanUseSting(body):_beating.IsSentry(body.Source)) || !stroke.InView(foliageZone))
                {
                    desertStrikes.RemoveAt(i);
                    return null;
                }
                return (fightSheet??=new BeatingFightSheet()).Frame(
                    stroke.To.X-stroke.From.X,stroke.To.Y-stroke.From.Y,west,
                    stroke.Phase,!sting && _beating.WearingHelm(body.Source),stroke.Through,sting);
            }
            return null;
        }
    }
}
