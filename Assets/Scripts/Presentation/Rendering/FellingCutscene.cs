using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace CavesOfOoo.Rendering
{
    /// <summary>A self-contained performance for the historical clearing.
    /// The cast borrows desktop art directly, without fabricating a live zone,
    /// advancing a turn or giving a present-day entity the role of a First.</summary>
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    public sealed partial class FellingCutscene : MonoBehaviour
    {
        public const float Impact = 28.5f, Duration = 30f;
        const float Close = 3.85f, Wide = Impact-4.6f, Break = Impact-4;
        static readonly float[] Blows = { 5.1f, 8.35f, 11.35f, 15.15f, 18.2f, 21.4f };
        static readonly int[] Gifts = { 0xa4c3cd, 0xacbd92, 0xd9deeb, 0xda9c9d, 0xe0b174, 0xe37e64 };

        Camera lens;
        RawImage output;
        RenderTexture opening, close, wide;
        Material unlit;
        PeatWorksPalette forest;
        PeatWorksFigures people;
        FlatBlinkAtlas eyes;
        FieldReadouts words;
        FellingArt art;
        FellingSound sound;
        double clock;
        bool started;

        public RenderTexture Picture => lens.targetTexture;
        public float Elapsed => (float)clock;
        public static int StrikeCount(float seconds)
        {
            int n=0;
            while (n<Blows.Length && seconds>=Blows[n]) n++;
            return n;
        }

        static float Progress(float t,float from,float to) => Mathf.InverseLerp(from,to,t);
        static float Ease(float u) => u*u*(3-2*u);
        static Vector3 At(float x,float y) => new Vector3(Mathf.Round(x),Mathf.Round(y),0)/16;

        void Awake()
        {
            // A display camera clears the letterbox. The game camera renders
            // only the world, so Play and the recorder see identical pixels.
            var display=GetComponent<Camera>();
            display.clearFlags=CameraClearFlags.SolidColor;
            display.backgroundColor=Color.black;
            display.cullingMask=0;
            var canvas=new GameObject("Picture",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            output=new GameObject("Frame",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            output.transform.SetParent(canvas.transform,false);
            var aspect=output.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio=16f/9;
            output.raycastTarget=false;
            lens=new GameObject("Clearing camera",typeof(Camera)).GetComponent<Camera>();
            lens.transform.SetParent(transform,false);
            lens.depth=display.depth-1;
            lens.orthographic=true;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.black;
            lens.allowHDR=false;
            lens.allowMSAA=false;
            opening=ScreenFor(320);
            close=ScreenFor(240);
            wide=ScreenFor(480);
            unlit=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                ?? Shader.Find("Sprites/Default"));
            forest=new PeatWorksPalette();
            people=new PeatWorksFigures();
            eyes=new FlatBlinkAtlas(true);
            words=new FieldReadouts(1);
            art=new FellingArt();
            sound=new FellingSound(gameObject,Blows,Passes);
            stage=new GameObject("The marked place",typeof(Grid)).GetComponent<Grid>();
            stage.cellSize=new Vector3(1,1.5f,1);
            PlantClearing();
            RaiseTree();
            Gather();
            PrepareEffects();
            Perform(0);
        }

        static RenderTexture ScreenFor(int width) => new RenderTexture(width,width*9/16,24)
        {
            filterMode=FilterMode.Point, antiAliasing=1, name="The Felling "+width
        };

        public void Replay()
        {
            sound.Stop();
            clock=0;
            started=false;
            Perform(0);
        }

        void Update()
        {
            if (Keyboard.current?.rKey.wasPressedThisFrame==true) Replay();
            if (clock>=Duration) return;
            if (started) clock=System.Math.Min(Duration,clock+Time.deltaTime);
            started=true;
            Perform(Elapsed);
            sound.Advance(Elapsed);
        }

        void Perform(float t)
        {
            int n=StrikeCount(t);
            float since=n==0 ? 10 : t-Blows[n-1];
            float fall=Progress(t,Break,Impact);
            // Initial give, a brief catch on the hinge, then accelerating
            // rotation until the lower branches take the load.
            float turn=6*Ease(Progress(fall,0,.37f))+78*Mathf.Pow(fall,4f);
            float after=Mathf.Max(0,t-Impact);
            turn-=4*Mathf.Sin(18*after)*Mathf.Exp(-6*after);
            float kick=Mathf.Exp(-9*since)*Mathf.Sin(28*since);
            PoseTree(t,n,turn,kick);
            for (int i=0;i<actors.Length;i++) PoseActor(i,t);
            PoseAxe(t);
            Effects(t,n,since,turn);

            var image=t<Close ? opening : t<Wide ? close : wide;
            if (Picture!=image)
            {
                lens.targetTexture=image;
                shade.transform.localScale=new Vector3(image.width/240f,image.height/136f,1);
                lens.orthographicSize=image.height/32f;
                output.texture=image;
            }
            float x=0,y=0;
            if (t>=Wide)
            {
                x=50*Ease(Progress(fall,.53f,1));
                y=53-47*Ease(Progress(turn,34,84));
            }
            else if (t>=Close) y=-10;
            float shake=2.4f*kick;
            if (t>=Break) shake+=fall*fall*1.4f;
            if (t>=Impact) shake=10*Mathf.Exp(-4.8f*after);
            // The close camera is 135 pixels tall. Align texel centres on
            // that odd-sized target as well as the two even ones.
            lens.transform.position=At(x+shake*Mathf.Sin(73*t),y+shake*Mathf.Cos(91*t))
                +Vector3.up*((image.height%2)/32f)+Vector3.back*10;
        }

        Grid stage;
        SpriteRenderer Layer(string label,Sprite sprite,int order,float x=0,float y=0,Transform parent=null)
        {
            var s=new GameObject(label,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            s.transform.SetParent(parent ? parent : stage.transform,false);
            s.transform.localPosition=At(x,y);
            s.sprite=sprite;
            s.sortingOrder=order;
            s.sharedMaterial=unlit;
            return s;
        }

        Tilemap Map(string label,int order)
        {
            var layer=new GameObject(label,typeof(Tilemap),typeof(TilemapRenderer));
            layer.transform.SetParent(stage.transform,false);
            var renderer=layer.GetComponent<TilemapRenderer>();
            renderer.sortingOrder=order;
            renderer.sharedMaterial=unlit;
            return layer.GetComponent<Tilemap>();
        }

        void OnDestroy()
        {
            if (lens) lens.targetTexture=null;
            if (output && output.canvas) Destroy(output.canvas.gameObject);
            if (stage) Destroy(stage.gameObject);
            Destroy(opening);
            Destroy(close);
            Destroy(wide);
            Destroy(unlit);
            forest?.Dispose();
            people?.Dispose();
            words?.Dispose();
            eyes?.Dispose();
            art?.Dispose();
        }
    }
}
