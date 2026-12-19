using System.Collections.Generic;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    // Only project ambience, foley and spell stems. Crossing a cue fires it
    // once even if a slow rendered frame spans the exact contact time.
    internal sealed class FellingSound
    {
        const string World="Audio/World/", Spell="Audio/StarterSpells/";
        readonly List<(float at, AudioClip clip, float volume, float pitch, float pan)> cues=new();
        readonly AudioSource[] voices=new AudioSource[16];
        readonly AudioSource air;
        int next,slot;

        internal FellingSound(GameObject host,float[] blows,FellingCutscene.Pass[] passes)
        {
            AudioSource Voice()
            {
                var s=host.AddComponent<AudioSource>();
                s.playOnAwake=false;
                s.spatialBlend=0;
                return s;
            }
            for(int i=0;i<voices.Length;i++) voices[i]=Voice();
            air=Voice();
            air.clip=Resources.Load<AudioClip>(World+"Places/dry_wind");
            air.loop=true;
            air.pitch=.76f;
            void Add(float at,string path,float gain,float pitch=1,float pan=0)
            {
                var clip=Resources.Load<AudioClip>(path);
                if (!clip) Debug.LogError("Missing Felling sound "+path);
                else cues.Add((at,clip,gain,pitch,pan));
            }

            const string creak=World+"Places/wood_creak_0", step=World+"Sfx/step_soft_0",
                rustle=World+"Atmospheric/leaf_rustle_0", split=World+"Atmospheric/wood_settle_0";
            Add(0,rustle+"1",.35f,.81f,-.3f);
            Add(.25f,Spell+"calm_01_warm_bowl_body_post",.44f,.51f);
            Add(.95f,Spell+"calm_01_human_exhale_post",.48f,.73f);
            for(int j=0;j<4;j++) Add(3.26f+j*.17f,step+(1+j%2),.3f-j*.05f);
            for(int i=0;i<blows.Length;i++)
            {
                float t=blows[i],pan=i<3?-.24f:.24f;
                string v=(1+i%2).ToString();
                var pass=passes[i];
                float side=pass.Centre.x/140;
                Add(pass.Time-.71f,step+"1",.22f,.91f,side);
                Add(pass.Time-.49f,step+"2",.2f,.82f,side);
                Add(pass.Time-.12f,World+"Utility/handle_wood_01",.54f,.81f,side);
                Add(pass.Time+.08f,World+"Utility/handle_metal_01",.26f,.64f,side);
                Add(pass.Time+.57f,step+"1",.27f,.9f,pan);
                Add(t-.64f,step+"2",.25f,.95f,pan);
                Add(t-.17f,World+"Combat/swing_blade_0"+v,.61f,.92f,pan);
                Add(t,World+"Atmospheric/work_repair_wood_0"+v,.94f,.9f-.045f*i,pan);
                Add(t,World+"Combat/hit_cut_0"+v,.73f,.83f,pan);
                Add(t+.025f,split+v,.36f+i*.08f,.82f-.049f*i);
                Add(t+.1f,Spell+"calm_01_warm_bowl_body_post",.50f,.69f-.047f*i,pan);
                Add(t+.16f,Spell+"ground_surge_01_ground_fracture_post",.21f+.052f*i,.78f-.05f*i);
            }
            const float hit=FellingCutscene.Impact;
            Add(hit-6.53f,step+"1",.23f,.87f,.20f);
            Add(hit-6.24f,step+"2",.17f,.78f,.12f);
            Add(hit-5.82f,World+"Utility/handle_wood_01",.36f,.8f);
            Add(hit-4.62f,creak+"1",.55f,.51f);
            Add(hit-4.51f,rustle+"1",.47f,.58f);
            Add(hit-4.2f,split+"1",.74f,.44f);
            Add(hit-3.29f,creak+"2",.86f,.38f);
            Add(hit-2.4f,Spell+"ground_surge_02_ground_fracture_post",.77f,.4f);
            Add(hit-1.7f,split+"2",.83f,.46f);
            Add(hit-1.31f,rustle+"2",.82f,.83f,.29f);
            Add(hit-.67f,World+"Combat/swing_blunt_01",.86f,.34f,.34f);
            Add(hit,World+"Combat/hit_blunt_02",.93f,.5f);
            Add(hit,Spell+"ground_surge_01_ground_fracture_post",1,.4f);
            Add(hit+.04f,World+"Atmospheric/stone_shift_01",.96f,.42f,.29f);
            Add(hit+.11f,Spell+"ground_surge_01_grit_displacement_post",.95f,.54f);
            Add(hit+.18f,split+"2",.86f,.58f,-.24f);
            Add(hit+.28f,rustle+"1",.65f,1,.34f);
            cues.Sort((a,b)=>a.at.CompareTo(b.at));
        }

        internal void Advance(float t)
        {
            if (next==0) air.Play();
            air.volume=.42f*(1-Mathf.InverseLerp(FellingCutscene.Impact-10,FellingCutscene.Impact-7,t));
            while(next<cues.Count && cues[next].at<=t)
            {
                var cue=cues[next++];
                var voice=voices[slot++%voices.Length];
                voice.clip=cue.clip;
                voice.volume=cue.volume;
                voice.pitch=cue.pitch;
                voice.panStereo=cue.pan;
                voice.Play();
            }
            float tail=1-Mathf.InverseLerp(FellingCutscene.Duration-.25f,FellingCutscene.Duration,t);
            if(tail<1) foreach(var s in voices) s.volume=Mathf.Min(s.volume,tail);
            if(tail==0) Stop();
        }

        internal void Stop()
        {
            next=slot=0;
            air.Stop();
            foreach(var s in voices) s.Stop();
        }
    }
}
