using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace CavesOfOoo.Rendering
{
    /// <summary>Replayable demonstrations. Only presentation objects are created.
    /// No saves, purchases, inventory changes or turns are involved.</summary>
    [RequireComponent(typeof(Camera),typeof(AudioListener))]
    public sealed partial class ToolFieldGuide : MonoBehaviour
    {
        public const int Seconds=6, Rate=30;
        const int W=192, H=108;
        public RenderTexture Picture { get; private set; }
        public double Elapsed { get; private set; }
        public bool Recording { get; set; }
        bool started, paused, magic;
        int VolumeSize => magic?MagicCount:Count;
        public void SelectVolume(bool spells)
        {
            magic=spells;
            Replay(0);
        }
        int chapter=-1;
        readonly WorkArt work = new();
        float t { get => work.t; set => work.t = value; }
        Lesson current;
        Tool tool => current.Tool;
        string counter;

        PeatWorksFigures people;
        PeatWorksFigures.WorkBody workingBody;
        PeatWorksPalette land;
        FlatBlinkAtlas eyes;
        Material paper;
        Tilemap soil, scenery;
        SpriteRenderer player, lids, icon;
        GameObject stage, screen;
        Sheet back, front, hud;
        Camera lens;

        SpriteRenderer SpriteLayer(string label,int order)
        {
            var sr=new GameObject(label,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            sr.transform.SetParent(stage.transform,false);
            sr.sharedMaterial=paper;
            sr.sortingOrder=order;
            return sr;
        }
        Tilemap Map(string label,int order)
        {
            var go=new GameObject(label,typeof(Tilemap),typeof(TilemapRenderer));
            go.transform.SetParent(stage.transform,false);
            var sr=go.GetComponent<TilemapRenderer>();
            sr.sharedMaterial=paper;
            sr.sortingOrder=order;
            return go.GetComponent<Tilemap>();
        }
        static Vector3 At(float x,float y) => new Vector3(Mathf.Round(x),Mathf.Round(y),0)/16;
        void Awake()
        {
            var display=GetComponent<Camera>();
            display.clearFlags=CameraClearFlags.SolidColor;
            display.backgroundColor=Color.black;
            display.cullingMask=0;
            Picture=new RenderTexture(W,H,24) {filterMode=FilterMode.Point,antiAliasing=1,name="Tool field guide"};
            lens=new GameObject("Study camera",typeof(Camera)).GetComponent<Camera>();
            lens.transform.SetParent(transform,false);
            lens.transform.position=At(W/2,H/2)+10*Vector3.back;
            lens.orthographic=true;
            lens.orthographicSize=H/32f;
            lens.targetTexture=Picture;
            lens.depth=display.depth-1;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.black;
            lens.allowHDR=lens.allowMSAA=false;
            screen=new GameObject("Tool display",typeof(Canvas));
            screen.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var output=new GameObject("Picture",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            output.transform.SetParent(screen.transform,false);
            output.texture=Picture;
            output.raycastTarget=false;
            var fit=output.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=(float)W/H;
            paper=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));
            stage=new GameObject("Field work",typeof(Grid));
            stage.GetComponent<Grid>().cellSize=new Vector3(1,1.5f,1);
            land=new PeatWorksPalette();
            people=new PeatWorksFigures();
            eyes=new FlatBlinkAtlas(true);
            soil=Map("Ground",-5);
            scenery=Map("Surroundings",-4);
            back=new Sheet(SpriteLayer("Worksite",-2));
            player=SpriteLayer("Traveler",1);
            lids=SpriteLayer("Blink",2);
            front=new Sheet(SpriteLayer("Action",3));
            work.back=back;
            work.front=front;
            hud=new Sheet(SpriteLayer("Captions",24));
            icon=SpriteLayer("Tool",25);
            icon.transform.position=At(11,99);
            InitAudio();
            Replay(0);
        }

        public void Replay(int index)
        {
            Elapsed=Seconds*((index+VolumeSize)%VolumeSize);
            paused=started=false;
            chapter=-1;
            Perform();
        }

        void Update()
        {
            var keys=Keyboard.current;
            if (!Recording && keys!=null)
            {
                if (keys.rightArrowKey.wasPressedThisFrame) Replay(chapter+1);
                if (keys.leftArrowKey.wasPressedThisFrame) Replay(chapter-1);
                if (keys.rKey.wasPressedThisFrame) Replay(chapter);
                if (keys.homeKey.wasPressedThisFrame) Replay(0);
                if (keys.tabKey.wasPressedThisFrame) SelectVolume(!magic);
                if (keys.spaceKey.wasPressedThisFrame)
                {
                    paused=!paused;
                    foreach(var source in sounds) { if (paused) source.Pause(); else source.UnPause(); }
                }
            }
            if (paused) return;
            if (started) Elapsed+=Time.deltaTime;
            started=true;
            if (Elapsed>=VolumeSize*Seconds && !Recording) Elapsed=0;
            Perform();
        }

        // Each picture is a pure function of the chapter clock. Only sound uses cue crossings.
        void Perform()
        {
            int index=Math.Min(VolumeSize-1,(int)(Elapsed/Seconds));
            t=(float)(Elapsed-index*Seconds);
            if (chapter!=index)
            {
                chapter=index;
                current=magic?Powers[chapter].Lesson:Lessons[chapter];
                work.tool=tool;
                PrepareCasting();
                counter=$"{chapter+1:00}/{VolumeSize:00}";
                if (current.Name.Length>21 || current.Prepare.Length>30 || current.Action.Length>30 || current.Result.Length>30)
                    Debug.LogError("Long guide line for "+tool);
                icon.sprite=InventoryItemIcons.ForBlueprint(tool.ToString());
                if (icon.sprite)
                {
                    var bounds=icon.sprite.bounds;
                    icon.transform.localScale=Vector3.one/Mathf.Max(bounds.size.x,bounds.size.y);
                    icon.transform.position=At(11,tool==Tool.CampBedroll?105:99)-bounds.center*icon.transform.localScale.x;
                }
                Dress();
                Score();
            }
            back.Clear();
            front.Clear();
            hud.Clear();
            Air();
            player.transform.localRotation=Quaternion.identity;
            work.BeginPose(true);
            actorX=77; actorY=44;
            moving=false; crouch=0; strike=false;
            if (magic) CastLesson(); else DrawLesson();
            Pose();
            Caption();
            PlayCues();
            back.Flush();
            front.Flush();
            hud.Flush();
        }

        void OnDestroy()
        {
            if (lens) lens.targetTexture=null;
            if (screen) Destroy(screen);
            if (stage) Destroy(stage);
            Destroy(Picture);
            Destroy(paper);
            effects?.Dispose();
            spellSound?.Dispose();
            workingBody?.Dispose();
            people?.Dispose();
            land?.Dispose();
            eyes?.Dispose();
            front?.Dispose();
            back?.Dispose();
            hud?.Dispose();
        }
    }
}
