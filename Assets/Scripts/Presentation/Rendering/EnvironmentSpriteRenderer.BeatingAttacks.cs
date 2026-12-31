using CavesOfOoo.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // One optional receipt per real impact. The combat router has
        // already checked the source, cue and listener. Release it with
        // the pose only if the two bodies are still disclosed.
        struct ImpactSound
        {
            internal WorldAudioPlayer Voice;
            internal WorldAudioCue Cue;
            internal float Pan;
            internal void Play()
            {
                Voice?.TryPlayCombat(Cue,Pan);
                Voice=null;
            }
        }

        const float SnapTime=.038f;
        const float NextBite=.116f;
        // Watch both ends. Never complete a stroke into newly hidden ground.
        struct DesertStrike
        {
            internal Entity Actor, Target;
            internal Cell From, To;
            internal float Age;
            internal bool Through, Landing, Pair, FirstHit, Reply;
            internal ImpactSound Sound, FirstSound;
            internal string SecondBite, ActionId, FirstActionId;
            internal bool Before(float at,int submittedFrame)
            {
                // UI and body passes can submit in either order.
                float lead=Age>=0 && submittedFrame!=Time.frameCount?CellStride.FrameDelta:0;
                return Landing || Age+lead<at;
            }
            // A pack hunter can close twice in the same world tick. Keep
            // the two jaw closures distinct, with one clean reset between.
            internal bool First => Pair && Age<NextBite;
            internal float Swing => Pair && !First ? Age-NextBite : Age;
            internal int Phase => Swing<SnapTime?0:Swing<.08f?1:Swing<.131f?2:Swing<.19f?3:-1;

            internal bool InView(Zone zone) =>
                From.ParentZone==zone && PresentAt(Actor,From) && PresentAt(Target,To) &&
                (From.X==To.X || From.Y==To.Y ||
                    zone.GetCell(From.X,To.Y) is { IsVisible:true,Explored:true } &&
                    zone.GetCell(To.X,From.Y) is { IsVisible:true,Explored:true });
        }

        readonly List<DesertStrike> desertStrikes=new(4);
        BeatingFightSheet fightSheet;
        bool desertReady;

        void PrepareDesertStrikes()
        {
            // One renderer-owned sheet regardless of who might be nearby.
            // Keep the ordinary immediate path for a hit on the entry frame.
            if (fightSheet==null)
            {
                fightSheet=new BeatingFightSheet();
                return;
            }
#if ENABLE_MONO && !ENABLE_IL2CPP && (UNITY_EDITOR || UNITY_STANDALONE)
            desertReady=MeleeCodePreparation.AdvanceDesert();
#else
            desertReady=true;
#endif
        }

        internal bool DesertStroke(Sprite sprite) => fightSheet!=null && fightSheet.Contains(sprite);

        internal bool WaitingForDesertImpact(Entity target, Cell at)
        {
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(!(stroke.Through || stroke.FirstHit) || stroke.Target!=target || stroke.To!=at || !DrawingOpenFlats ||
                    !stroke.InView(foliageZone)) continue;
                if(stroke.Before(SnapTime+(stroke.Pair && !stroke.FirstHit?NextBite:0),_bodyFrame)) return true;
            }
            return false;
        }

        internal bool WaitingForDesertMiss(int x,int y)
        {
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.To.X!=x || stroke.To.Y!=y || stroke.Through && (!stroke.Pair || stroke.FirstHit) ||
                    !DrawingOpenFlats || !stroke.InView(foliageZone)) continue;
                if(stroke.Before(SnapTime+(stroke.Pair && stroke.FirstHit?NextBite:0),_bodyFrame))return true;
            }
            return false;
        }

        // Two ordinary misses share a cell and their 150 ms dashes would
        // overlap. Lift the first at the next windup, then release the
        // second at its own jaw closure. Always sample the body clock.
        internal AsciiFxRenderer.BiteMiss PairedMiss(string actionId)
        {
            if(actionId==null)return AsciiFxRenderer.BiteMiss.Unpaired;
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(!stroke.Pair || stroke.ActionId==stroke.FirstActionId)continue;
                bool first=stroke.FirstActionId==actionId;
                if(!first && stroke.ActionId!=actionId)continue;
                if(!DrawingOpenFlats || !stroke.InView(foliageZone) ||
                    first && !stroke.Before(NextBite,_bodyFrame))return AsciiFxRenderer.BiteMiss.End;
                return stroke.Before(SnapTime+(first?0:NextBite),_bodyFrame)
                    ? AsciiFxRenderer.BiteMiss.Hold : AsciiFxRenderer.BiteMiss.Show;
            }
            return AsciiFxRenderer.BiteMiss.Unpaired;
        }

        internal bool WaitingForSecondBite(string id)
        {
            if(id==null)return false;
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.SecondBite==id && DrawingOpenFlats && stroke.InView(foliageZone))
                    return stroke.Before(SnapTime+NextBite,_bodyFrame);
            }
            return false;
        }

        internal bool QueueDesertImpact(WorldAudioCombatReceipt receipt,WorldAudioPlayer voice,float pan)
        {
            var a=receipt.Attempt;
            if(desertStrikes.Count==0 || !receipt.IsImpact || voice==null || !a.IsValid ||
                !a.TargetWasVisible || a.Zone!=foliageZone ||
                !DrawingOpenFlats || a.Defender.GetStatValue("Hitpoints",0)<=0) return false;
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(!stroke.Through || stroke.Age>=0 || stroke.Actor!=a.Attacker || stroke.Target!=a.Defender ||
                    stroke.To.X!=a.Contact.X || stroke.To.Y!=a.Contact.Y || stroke.Sound.Voice!=null ||
                    !stroke.InView(foliageZone)) continue;
                stroke.Sound=new ImpactSound {Voice=voice,Cue=receipt.Cue,Pan=pan};
                desertStrikes[i]=stroke;
                return true;
            }
            return false;
        }

        void OnDesertStrike(Entity actor,Entity target,Zone zone)
        {
            if(!RenderingEnabled || !FlatPixelGreyboxEnabled || !enabled || !DrawingOpenFlats ||
                zone==null || zone!=foliageZone || actor?.BlueprintName is not ("SkeletalSentry" or "Scorpion" or "BrittleHound" or "SunStriker") ||
                target==null || actor==target) return;
            var from=zone.GetEntityCell(actor);
            var to=zone.GetEntityCell(target);
            if(from==null || to==null || from==to || Mathf.Abs(to.X-from.X)>1 || Mathf.Abs(to.Y-from.Y)>1) return;
            var stroke=new DesertStrike { Actor=actor, Target=target, From=from, To=to, Age=-1,
                ActionId=MeleeStrikeScope.Current.ActionId };
            if(!stroke.InView(zone)) return;
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var prior=desertStrikes[i];
                if(prior.Actor!=actor) continue;
                if((actor.BlueprintName=="BrittleHound" || actor.BlueprintName=="SunStriker") && prior.Age<0 && prior.Target==target
                    && prior.From==from && prior.To==to)
                {
                    stroke.Pair=true;
                    stroke.FirstActionId=prior.ActionId;
                    stroke.FirstHit=prior.Through;
                    stroke.FirstSound=prior.Sound;
                }
                desertStrikes.RemoveAt(i);
            }
            stroke.Landing=Approaching(stroke);
            desertStrikes.Add(stroke);
            _lastAfflictionStep=-1;
        }

        // The world can resolve a fist and its answer before drawing a
        // single frame. The normal hit already holds the target tile. Wait
        // on that same owner until the fist has landed and let go.
        internal bool HoldSunReply(Entity source,Entity target,Zone zone)
        {
            if(!DrawingOpenFlats || source==null || source!=_struck.Owner || _struck.Lethal ||
                source.BlueprintName!="SunStriker" || zone!=foliageZone ||
                !_staticAfflictionBodies.TryGetValue(_struck.Position,out var body) ||
                body.Owner!=source || !CanSnap(body))return false;
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.Actor!=source || stroke.Target!=target || stroke.From!=_struck.Cell ||
                    stroke.Age>=0 || !stroke.InView(zone))continue;
                stroke.Reply=stroke.Landing=true;
                desertStrikes[i]=stroke;
                return true;
            }
            return false;
        }

        bool WaitingForFist(in DesertStrike stroke) =>
            stroke.Reply && _struck.Owner==stroke.Actor && _struck.Cell==stroke.From;

        void OnDesertHit(Entity actor,Entity target,Zone zone,Entity weapon,bool critical)
        {
            // Only the matching, just-issued blow can draw through the
            // opponent. A parry, miss or later damage leaves a shorter arc.
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.Age>=0 || stroke.Actor!=actor || stroke.Target!=target ||
                    stroke.From.ParentZone!=zone ||
                    weapon?.BlueprintName!=(actor.BlueprintName switch
                    {
                        "Scorpion"=>"NaturalWeapon_sting",
                        "SunStriker"=>"NaturalWeapon_bite",
                        "BrittleHound"=>"NaturalWeapon_glass fangs",
                        _=>"NaturalWeapon_bone blade"
                    })) continue;
                stroke.Through=true;
                if(stroke.Pair)stroke.SecondBite=MeleeStrikeScope.Current.StrikeId;
                desertStrikes[i]=stroke;
                return;
            }
        }

        // A single turn can include a step and a blow. Wind up in the
        // last half tile, with contact on the plant. Sample a copy so that
        // querying a pose cannot advance the walk or change its duration.
        bool Approaching(in DesertStrike stroke)
        {
            if(!_tileWalks.TryGetValue(stroke.Actor,out var walk) || walk.Cell!=stroke.From) return false;
            var stride=walk.Stride;
            var offset=walk.Position(ref stride,_walkClock-walk.Started);
            return offset.sqrMagnitude>.25f;
        }

        bool AdvanceDesertStrikes(float delta)
        {
            bool changed=false;
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                int old=stroke.Phase;
                if(stroke.Age<0 || stroke.Landing)
                {
                    stroke.Age=0;
                    bool was=stroke.Landing;
                    stroke.Landing=WaitingForFist(stroke) || Approaching(stroke);
                    changed|=was!=stroke.Landing;
                }
                else if(!_flatStateOwner || !_flatStateOwner.Paused)stroke.Age+=delta;
                if(stroke.Phase<0 || !DrawingOpenFlats || !stroke.InView(foliageZone))
                {
                    desertStrikes.RemoveAt(i);
                    changed=true;
                    continue;
                }
                if(stroke.Age>=SnapTime)stroke.FirstSound.Play();
                if(stroke.Age>=SnapTime+(stroke.Pair?NextBite:0))stroke.Sound.Play();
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

        static bool CanBite(StaticAfflictionBody body) =>
            body.Source.sprite && body.Source.sprite.name=="Live16x24 shared brittle hound" &&
            body.Source.sprite.texture.name=="wild_brittle_hound" &&
            body.Owner.GetProperty("NaturalWeapon")=="BrittleFangs" &&
            body.Owner.GetPart<InventoryPart>()?.GetEquippedWithPart<MeleeWeaponPart>()==null;

        static bool CanSnap(StaticAfflictionBody body) =>
            body.Source.sprite && body.Source.sprite.name=="Live16x24 wild sun_striker" &&
            body.Source.sprite.texture.name=="sun_striker" &&
            body.Owner.GetProperty("NaturalWeapon")=="DefaultBite" &&
            body.Owner.GetPart<InventoryPart>()?.GetEquippedWithPart<MeleeWeaponPart>()==null;

        Tile DesertStrikeFrame(StaticAfflictionBody body,bool able,bool west)
        {
            for(int i=desertStrikes.Count-1;i>=0;i--)
            {
                var stroke=desertStrikes[i];
                if(stroke.Actor!=body.Owner) continue;
                if(WaitingForFist(stroke) && stroke.InView(foliageZone))return null;
                var kind=body.Owner.BlueprintName switch
                {
                    "Scorpion"=>BeatingFightSheet.Strike.Sting,
                    "SunStriker"=>BeatingFightSheet.Strike.Snap,
                    "BrittleHound"=>BeatingFightSheet.Strike.Bite,
                    _=>BeatingFightSheet.Strike.Cut
                };
                bool authentic=kind switch
                {
                    BeatingFightSheet.Strike.Sting=>CanUseSting(body),
                    BeatingFightSheet.Strike.Snap=>CanSnap(body),
                    BeatingFightSheet.Strike.Bite=>CanBite(body),
                    _=>_beating.IsSentry(body.Source)
                };
                if(!able || !DrawingOpenFlats || body.Cell!=stroke.From ||
                    !authentic || !stroke.InView(foliageZone))
                {
                    // e.g. a wounded pose won the tile this frame.
                    if(DrawingOpenFlats && stroke.InView(foliageZone))
                    {
                        stroke.FirstSound.Play();
                        stroke.Sound.Play();
                    }
                    desertStrikes.RemoveAt(i);
                    return null;
                }
                if(stroke.Landing || stroke.Age<0 && Approaching(stroke)) return null;
                return (fightSheet??=new BeatingFightSheet()).Frame(
                    stroke.To.X-stroke.From.X,stroke.To.Y-stroke.From.Y,west,
                    stroke.Phase,kind==BeatingFightSheet.Strike.Cut && _beating.WearingHelm(body.Source),
                    stroke.First?stroke.FirstHit:stroke.Through,kind);
            }
            return null;
        }
    }
}
