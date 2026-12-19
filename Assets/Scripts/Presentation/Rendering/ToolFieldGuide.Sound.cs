using System.Collections.Generic;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        readonly AudioSource[] sounds=new AudioSource[8];
        readonly List<(float at,AudioClip sound,float pitch,float gain)> cues=new();
        readonly Dictionary<string,AudioClip> clips=new();
        int next;
        const string WoodHit="Atmospheric/work_repair_wood_01",Rustle="Atmospheric/reed_rustle_01",
            Metal="Atmospheric/work_forge_01",Fill="Utility/water_fill_01",Pour="Utility/water_pour_01",
            Tap="Utility/handle_wood_01",Soft="Utility/handle_soft_01",Drop="Atmospheric/water_drop_02";
        void InitAudio()
        {
            for(int i=0;i<sounds.Length;i++)
            {
                var a=sounds[i]=gameObject.AddComponent<AudioSource>();
                a.playOnAwake=false;
                a.spatialBlend=0;
            }
        }
        AudioClip Clip(string path)
        {
            if(!clips.TryGetValue(path,out var clip))
            {
                clips[path]=clip=Resources.Load<AudioClip>("Audio/World/"+path);
                if(!clip) Debug.LogError("Missing field guide sound "+path);
            }
            return clip;
        }
        void Cue(float when,string path,float pitch=1,float volume=.58f) => cues.Add((when,Clip(path),pitch,volume));
        void Score()
        {
            foreach(var source in sounds) source.Stop();
            next=0; cues.Clear();
            var air=sounds[0];
            air.clip=Clip(current.Setting switch
            {
                Place.Shore=>"Places/water_lap_01", Place.Cave=>"Places/dry_wind", Place.Shop=>"Places/fire_01",
                Place.Camp=>"Places/night_field",_=>"Ambience/forest"
            });
            air.volume=.1f;
            air.loop=true; air.Play();
            Cue(.28f,Soft,.9f,.31f);
            switch(tool)
            {
                case Tool.Magic:
                    if(chapter>=6)
                    {
                        if(power.Rite) Cue(1.16f,"Sfx/page",.75f,.42f);
                        Cue(1.78f,shape==Pattern.Melee?"Combat/swing_blade_01":"Combat/swing_blunt_02",.69f,.43f);
                        string contactClip=tint switch
                        {
                            Fire=>"Places/fire_01", Water=>Pour, Foam=>"Atmospheric/stone_shift_01",
                            Gold=>"Combat/hit_pierce_02", Leaf=>"Atmospheric/water_drop_01", _=>"Sfx/use"
                        };
                        Cue(2.35f,contactClip,.82f,.42f);
                    }
                    break;
                case Tool.Hatchet: case Tool.WoodenHoe:
                    Cue(1.86f,"Combat/swing_blade_01",.88f); Cue(2.08f,tool==Tool.Hatchet?WoodHit:Rustle);
                    Cue(3.06f,"Combat/swing_blade_02",.82f); Cue(3.28f,tool==Tool.Hatchet?WoodHit:Rustle,.83f); break;
                case Tool.Dagger: case Tool.ShortSword:
                    Cue(2.04f,"Combat/hit_cut_01"); Cue(3.23f,"Combat/hit_cut_02",.87f); break;
                case Tool.HandSieve: case Tool.SeedFrame:
                    for(int i=0;i<5;i++) Cue(1.46f+i*.39f,Rustle,.85f+i*.12f,.42f); break;
                case Tool.Scraper: case Tool.CampSettlingTray: Cue(1.54f,Tap); Cue(2.4f,"Utility/harvest_mineral_01"); break;

                case Tool.CampPumpIntake: case Tool.HandPump:
                    for(int i=0;i<3;i++) { Cue(1.53f+.75f*i,Tap,.8f); Cue(1.73f+.75f*i,Pour,.95f); } break;
                case Tool.SunbladderShell: case Tool.GreybladderCup: case Tool.CampStill:
                case Tool.CampTrough: case Tool.AlchemyStill: case Tool.InkVial:
                    Cue(1.64f,Pour); Cue(3.15f,Drop); break;
                case Tool.Waterskin: case Tool.ClayFlask: case Tool.LiquidFlask: case Tool.TonicFlask:
                case Tool.DrawgourdShell: case Tool.RaingourdCup: case Tool.SteamCondenser:
                    Cue(1.91f,Fill); Cue(3,Drop); break;
                case Tool.Warhammer: case Tool.CampBench: case Tool.SmithAnvil: case Tool.PeatMallet: case Tool.TinkersForge:
                    Cue(1.98f,Metal); Cue(3.29f,Metal,.82f); break;
                case Tool.FlintStriker: case Tool.Torch: case Tool.HearthNozzle: case Tool.WickrushCandle:
                    Cue(2.05f,"Utility/handle_metal_01",1.15f); Cue(2.2f,"Places/fire_01",1,.31f); break;
                case Tool.CampHearth: Cue(1.71f,"Utility/cook_prepare_01"); break;
                case Tool.CampBedroll: case Tool.CampAwning: case Tool.HushStrip: case Tool.GripfrondWrap:
                    Cue(1.35f,Rustle); Cue(2.43f,"Sfx/step_soft_01"); break;
                case Tool.CampBox: case Tool.BaseChest: case Tool.HingedTimberDoor:
                    Cue(1.92f,"Sfx/door_open"); if(tool!=Tool.HingedTimberDoor) Cue(3.73f,"Sfx/door_close"); break;
                case Tool.AbandonedFieldWorkRig: case Tool.IronshodBoots: case Tool.SoundingRod: case Tool.GlowQuartz:
                    Cue(2.13f,"Atmospheric/stone_shift_01"); Cue(2.5f,"Places/stone_tick_01"); break;
                case Tool.LampveinFan: case Tool.HandBellows: Cue(1.82f,Rustle,.62f); Cue(2.82f,Rustle,.82f); break;
                case Tool.DischargeRod: case Tool.GroundwireScreen:
                    Cue(1.26f,"Utility/handle_metal_01"); Cue(2.68f,"Combat/hit_pierce_01",1.5f); break;
                case Tool.WritingInkVial: case Tool.SilverSand: case Tool.PeatlanternCup:
                    Cue(1.81f,"Sfx/page"); Cue(3.03f,Soft); break;
                case Tool.SpringTrap: Cue(1.38f,"Utility/handle_metal_01"); Cue(3.61f,"Combat/hit_pierce_01"); break;
                case Tool.CargoSled: Cue(1.45f,Tap); Cue(2.6f,"Places/wood_creak_01"); break;
                case Tool.CampGuard: case Tool.TimberWallPanel: case Tool.IronSpikeComponent: case Tool.FieldHaftComponent:
                    Cue(1.45f,Tap); Cue(2.54f,WoodHit); break;
                case Tool.KnotflaxCastNet: Cue(1.48f,Rustle); Cue(2.34f,Pour); Cue(3.32f,Fill); break;
                case Tool.CampFishTrap: case Tool.WovenFishTrap: Cue(1.6f,Tap); Cue(3.22f,Fill); break;
            }
            if(!magic) Cue(3.8f,"Sfx/pickup",1.13f,.25f);
            cues.Sort((a,b)=>a.at.CompareTo(b.at));
        }
        void PlayCues()
        {
            sounds[0].volume=.2f*S(0,.23f)*S(6,5.61f);
            while(next<cues.Count && t>=cues[next].at)
            {
                var a=sounds[1+next%(sounds.Length-1)];
                var cue=cues[next++];
                a.clip=cue.sound; a.volume=cue.gain; a.pitch=cue.pitch;
                a.Play();
            }
            if(t>5.6f) for(int i=1;i<sounds.Length;i++) sounds[i].volume=Mathf.Min(sounds[i].volume,S(6,5.6f));
        }
    }
}
