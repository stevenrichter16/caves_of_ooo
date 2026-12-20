using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    /// <summary>Prepared clip bindings. Resources are resolved once, never from the audio tick or action callback.</summary>
    public sealed class WorldAudioLibrary
    {
        public sealed class Entry
        { public readonly AudioClip Clip;public readonly float Gain;public Entry(AudioClip clip,float gain){Clip=clip;Gain=gain;} }
        readonly Dictionary<string,List<Entry>> music=new Dictionary<string,List<Entry>>(StringComparer.Ordinal);
        readonly Dictionary<string,Entry> ambience=new Dictionary<string,Entry>(StringComparer.Ordinal);
        readonly List<Entry>[] sounds=new List<Entry>[Enum.GetValues(typeof(WorldAudioCue)).Length];
        readonly Dictionary<string,List<Entry>> details=new Dictionary<string,List<Entry>>(StringComparer.Ordinal);
        // Preserve explicit replacement for callers that rebind a context.
        public void AddMusic(string id,AudioClip clip,float gain){if(Valid(id,clip,gain))music[id]=new List<Entry>{new Entry(clip,gain)};}
        /// <summary>Append one distinct full composition to an ordered prepared context.</summary>
        public void AddMusicChoice(string id,AudioClip clip,float gain)
        {
            if(!Valid(id,clip,gain))return;
            if(!music.TryGetValue(id,out var entries)){entries=new List<Entry>();music.Add(id,entries);}
            for(int i=0;i<entries.Count;i++)if(entries[i].Clip==clip)return;
            entries.Add(new Entry(clip,gain));
        }
        public int MusicCount(string id)
        {
            if(id==null||!music.TryGetValue(id,out var entries))return 0;
            int count=0;for(int i=0;i<entries.Count;i++)if(entries[i]?.Clip!=null)count++;return count;
        }
        public void AddAmbience(string id,AudioClip clip,float gain){if(Valid(id,clip,gain))ambience[id]=new Entry(clip,gain);}
        public void AddSound(WorldAudioCue cue,AudioClip clip,float gain)
        {
            int index=(int)cue;if(index<0||index>=sounds.Length||!Valid("cue",clip,gain))return;
            if(sounds[index]==null)sounds[index]=new List<Entry>(2);sounds[index].Add(new Entry(clip,gain));
        }
        public void AddDetail(string id,AudioClip clip,float gain)
        {if(!Valid(id,clip,gain))return;if(!details.TryGetValue(id,out var entries)){entries=new List<Entry>();details.Add(id,entries);}entries.Add(new Entry(clip,gain));}
        public Entry Detail(string id,int variant)
        {return id!=null&&details.TryGetValue(id,out var entries)&&entries.Count>0?entries[(int)((uint)variant%(uint)entries.Count)]:null;}
        static bool Valid(string id,AudioClip clip,float gain)=>!string.IsNullOrWhiteSpace(id)&&clip!=null&&clip.length>0&&float.IsFinite(gain)&&gain>0&&gain<=1;
        public Entry Music(string id,int variant=0)
        {
            int count=MusicCount(id);if(count==0)return null;int wanted=(int)((uint)variant%(uint)count);
            var entries=music[id];for(int i=0;i<entries.Count;i++)if(entries[i]?.Clip!=null&&wanted--==0)return entries[i];return null;
        }
        public Entry Ambience(string id)=>id!=null&&ambience.TryGetValue(id,out var entry)?entry:null;
        public Entry Sound(WorldAudioCue cue,int variant)
        {int i=(int)cue;if(i<0||i>=sounds.Length||sounds[i]==null||sounds[i].Count==0)return null;return sounds[i][(int)((uint)variant%(uint)sounds[i].Count)];}

        // Individual player attacks have distinct timings. Keep the recordings
        // separate from the shared cues used by NPCs and unanimated attacks.
        static void LoadPair(string prefix, float gain, Entry[] clips, int offset = 0)
        {
            for (int i = 0; i < 2; i++)
            {
                var clip = Resources.Load<AudioClip>(prefix + "_0" + (i + 1));
                if (Valid(prefix, clip, gain)) clips[offset + i] = new Entry(clip, gain);
            }
        }

        static Entry[] LoadSurfaces(string prefix, float gain, bool includeMetal = true)
        {
            var clips = new Entry[2 * ((int)ThrustMaterial.Other + 1)];
            LoadPair(prefix + "_flesh", gain, clips, 2 * (int)ThrustMaterial.Flesh);
            if (includeMetal) LoadPair(prefix + "_metal", gain, clips, 2 * (int)ThrustMaterial.Metal);
            LoadPair(prefix + "_bone", gain, clips, 2 * (int)ThrustMaterial.Bone);
            LoadPair(prefix + "_other", gain, clips, 2 * (int)ThrustMaterial.Other);
            return clips;
        }

        static Entry Surface(Entry[] clips, ThrustMaterial material, int variant)
        {
            int index = (int)material * 2 + (variant & 1);
            return clips != null && (uint)index < clips.Length ? clips[index] : null;
        }

        internal sealed class ThrustBank
        {
            readonly Entry[] rush = new Entry[2], hits, draws;

            internal ThrustBank(string folder)
            {
                LoadPair(folder + "rush", .36f, rush);
                hits = LoadSurfaces(folder + "hit", .56f);
                draws = LoadSurfaces(folder + "draw", .29f);
            }

            internal Entry Rush(int variant) => rush[variant & 1];
            internal Entry Contact(ThrustMaterial material, int variant, bool extraction)
                => Surface(extraction ? draws : hits, material, variant);
        }

        ThrustBank daggerBank, spearBank;
        internal ThrustBank Thrust(bool spear) => spear ? spearBank : daggerBank;
        Entry[] cleaves, smashes, hatchetHits, hatchetReleases;
        internal Entry Overhead(ThrustMaterial material, bool hammer, int variant)
            => Surface(hammer ? smashes : cleaves, material, variant);
        internal Entry Hatchet(ThrustMaterial material, int variant, bool release)
            => Surface(release ? hatchetReleases : hatchetHits, material, variant);

        [Serializable] sealed class Catalog {public int schemaVersion;public Row[] music,ambience,sounds,details;}
        [Serializable] sealed class Row {public string id,resource;public float gain;}
        public static WorldAudioLibrary LoadResources()
        {
            var result=new WorldAudioLibrary();
            LoadCatalog(result,"Audio/World/catalog");LoadCatalog(result,"Audio/World/places-catalog");
            LoadCatalog(result,"Audio/World/atmospheric-catalog");LoadCatalog(result,"Audio/World/utility-catalog");
            LoadCatalog(result,"Audio/World/regional-music-catalog");
            LoadCatalog(result,"Audio/World/defense-catalog");
            result.daggerBank = new ThrustBank("Audio/World/Dagger/");
            result.spearBank = new ThrustBank("Audio/World/Spear/");
            result.cleaves = LoadSurfaces("Audio/World/Overhead/cleave", .57f);
            result.smashes = LoadSurfaces("Audio/World/Overhead/hammer", .59f);
            result.hatchetHits = LoadSurfaces("Audio/World/Overhead/hatchet_hit", .57f, includeMetal: false);
            result.hatchetReleases = LoadSurfaces("Audio/World/Overhead/hatchet_release", .57f, includeMetal: false);
            return result;
        }
        static void LoadCatalog(WorldAudioLibrary result,string path)
        {
            var text=Resources.Load<TextAsset>(path);if(text==null)return;
            try
            {
                var catalog=JsonUtility.FromJson<Catalog>(text.text);if(catalog==null||catalog.schemaVersion!=1)return;
                Load(catalog.music,(row,clip)=>result.AddMusicChoice(row.id,clip,row.gain));
                Load(catalog.ambience,(row,clip)=>result.AddAmbience(row.id,clip,row.gain));
                Load(catalog.sounds,(row,clip)=>{if(Enum.TryParse(row.id,false,out WorldAudioCue cue))result.AddSound(cue,clip,row.gain);});
                Load(catalog.details,(row,clip)=>result.AddDetail(row.id,clip,row.gain));
            }
            catch(Exception exception){Debug.LogWarning("[WorldAudio] Catalog unavailable: "+exception.Message);}
        }
        static void Load(Row[] rows,Action<Row,AudioClip> accept)
        {
            if(rows==null)return;
            for(int i=0;i<rows.Length;i++)
            {
                var row=rows[i];if(row==null||row.resource==null||!row.resource.StartsWith("Audio/World/",StringComparison.Ordinal)||row.resource.Contains(".."))continue;
                var clip=Resources.Load<AudioClip>(row.resource);if(clip!=null)accept(row,clip);
            }
        }
    }
}
