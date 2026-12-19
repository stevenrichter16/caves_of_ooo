using System;
using System.Collections;
using System.IO;
using CavesOfOoo.Rendering;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CavesOfOoo.Editor
{
    // Optional frame-locked take of the same camera and master mix as Play.
    // Never auto-run on opening a scene or entering ordinary Play.
    [InitializeOnLoad]
    public static class FellingCapture
    {
        const string Key="CavesOfOoo.FellingCapture";
        const string GuideKey="CavesOfOoo.ToolGuideCapture";
        [MenuItem("Caves Of Ooo/Scenes/Record Spell Field Guide",true)]
        static bool ReadyMagic() => ReadyGuide();
        [MenuItem("Caves Of Ooo/Scenes/Record Spell Field Guide")]
        public static void RecordMagic() => RecordVolume(2);
        [MenuItem("Caves Of Ooo/Scenes/Record Tool Field Guide",true)]
        static bool ReadyGuide() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetActiveScene().path==DefaultSceneLoader.ToolGuideScenePath;

        [MenuItem("Caves Of Ooo/Scenes/Record Tool Field Guide")]
        public static void RecordGuide() => RecordVolume(1);
        static void RecordVolume(int volume)
        {
            if (!ReadyGuide()) throw new InvalidOperationException("Open Tool Field Guide first and exit Play.");
            SessionState.SetInt(GuideKey,volume);
            EditorApplication.EnterPlaymode();
        }
        static bool recording;
        static float oldDelta;

        static FellingCapture() => EditorApplication.playModeStateChanged+=Changed;

        [MenuItem("Caves Of Ooo/Scenes/Record The Felling",true)]
        static bool Ready() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetActiveScene().path==DefaultSceneLoader.FellingScenePath;

        [MenuItem("Caves Of Ooo/Scenes/Record The Felling")]
        public static void Record()
        {
            if (!Ready()) throw new InvalidOperationException("Open The Felling first and exit Play.");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        static void Changed(PlayModeStateChange state)
        {
            if (state==PlayModeStateChange.ExitingPlayMode || state==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Key);
                SessionState.EraseInt(GuideKey);
                Finish();
            }
            if (state!=PlayModeStateChange.EnteredPlayMode) return;
            int volume=SessionState.GetInt(GuideKey,0);
            if (volume>0)
            {
                SessionState.EraseInt(GuideKey);
                var guide=UnityEngine.Object.FindFirstObjectByType<ToolFieldGuide>();
                if (guide)
                {
                    guide.Recording=true;
                    bool magic=volume==2;
                    int count=magic?ToolFieldGuide.MagicCount:ToolFieldGuide.Count;
                    guide.StartCoroutine(Frames(magic?"SpellFieldGuide":"ToolFieldGuide",ToolFieldGuide.Rate,count*ToolFieldGuide.Seconds,
                        ()=>guide.SelectVolume(magic),()=>guide.Picture,()=>(float)guide.Elapsed));
                }
                return;
            }
            if (!SessionState.GetBool(Key,false)) return;
            SessionState.EraseBool(Key);
            var cut=UnityEngine.Object.FindFirstObjectByType<FellingCutscene>();
            if (cut) cut.StartCoroutine(Frames("Felling",60,FellingCutscene.Duration,cut.Replay,()=>cut.Picture,()=>cut.Elapsed));
        }

        static void Finish()
        {
            if (!recording) return;
            recording=false;
            AudioRenderer.Stop();
            Time.captureDeltaTime=oldDelta;
        }

        static IEnumerator Frames(string label,int rate,float duration,Action replay,Func<RenderTexture> pictureAtFrame,Func<float> elapsed)
        {
            string folder="Library/"+label+"/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            Directory.CreateDirectory(folder);
            if (label!="Felling")
            {
                using var list=new StreamWriter(folder+"/guide.tsv");
                for(int i=0;i<duration/ToolFieldGuide.Seconds;i++)
                    list.WriteLine(label=="SpellFieldGuide"?ToolFieldGuide.SpellChapter(i):ToolFieldGuide.Chapter(i));
            }
            oldDelta=Time.captureDeltaTime;
            Time.captureFramerate=rate;
            if (!AudioRenderer.Start())
            {
                Time.captureDeltaTime=oldDelta;
                throw new InvalidOperationException("Audio capture already in progress.");
            }
            recording=true;
            Texture2D image=null;
            try
            {
                // The editor can render once before EnteredPlayMode, especially
                // when domain reload is off. Align both clocks with frame zero.
                replay();
                int channels=AudioSettings.speakerMode switch
                {
                    AudioSpeakerMode.Mono=>1,
                    AudioSpeakerMode.Stereo=>2,
                    _=>throw new NotSupportedException("Use mono or stereo output for this capture.")
                };
                using var audio=new BinaryWriter(File.Create($"{folder}/mix-{AudioSettings.outputSampleRate}-{channels}.f32"));
                var end=new WaitForEndOfFrame();
                for(int frame=0;frame<rate*duration;frame++)
                {
                    yield return end;
                    if (Mathf.Abs(elapsed()-frame/(float)rate)>.5f/rate)
                        throw new InvalidOperationException($"Clock discontinuity at frame {frame} ({elapsed()}s).");
                    var picture=pictureAtFrame();
                    if (!image || image.width!=picture.width)
                    {
                        if (image) UnityEngine.Object.Destroy(image);
                        image=new Texture2D(picture.width,picture.height,TextureFormat.RGB24,false);
                    }
                    var previous=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=picture;
                        image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                    }
                    finally { RenderTexture.active=previous; }
                    File.WriteAllBytes($"{folder}/{frame.ToString(label=="Felling"?"D4":"D5")}.png",image.EncodeToPNG());
                    using var samples=new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame()*channels,Allocator.Temp);
                    if (!AudioRenderer.Render(samples)) throw new InvalidOperationException("Audio readback failed.");
                    audio.Write(samples.Reinterpret<byte>(sizeof(float)).ToArray());
                }
                Debug.Log("Recorded "+label+" to "+folder);
            }
            finally
            {
                if (image) UnityEngine.Object.Destroy(image);
                Finish();
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
