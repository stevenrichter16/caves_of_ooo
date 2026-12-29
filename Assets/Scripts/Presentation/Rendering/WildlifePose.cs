using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Pose the actual visible frame. Measure the neck, feet and back again
    // for replacement art, including packed sheets and double-density sprites.
    internal sealed class WildlifePose : System.IDisposable
    {
        readonly BodySample body = new();
        readonly Dictionary<(Sprite,WildlifeGesture,int,int),(Tile Tile,uint Revision)> cache = new();

        static int Phase(WildlifeGesture kind, float t) => kind switch
        {
            WildlifeGesture.Graze => t < .08f ? 1 : t < .17f ? 2 : t < .32f ? 3 :
                t < .41f ? 2 : t < .5f ? 3 : t < .61f ? 2 : t < .70f ? 1 : 0,
            WildlifeGesture.Tear => t < .06f ? 1 : t < .15f ? 2 : t < .29f ? 3 :
                t < .37f ? 4 : t < .48f ? 5 : t < .58f ? 4 : t < .67f ? 1 : 0,
            WildlifeGesture.Listen => t < .08f ? 1 : t < .17f ? 2 : t < .37f ? 3 :
                t < .49f ? 2 : t < .61f ? 3 : t < .69f ? 1 : 0,
            WildlifeGesture.Bristle => t < .08f ? 1 : t < .16f ? 2 : t < .43f ? 3 :
                t < .54f ? 2 : t < .62f ? 1 : 0,
            WildlifeGesture.Flare => t < .07f ? 1 : t < .14f ? 2 : t < .24f ? 3 :
                t < .32f ? 1 : t < .4f ? 3 : t < .52f ? 2 : t < .62f ? 1 : 0,
            WildlifeGesture.Emerge => t < .08f ? 1 : t < .15f ? 2 : t < .24f ? 3 :
                t < .32f ? 2 : t < .42f ? 1 : 0,
            _ => 0
        };

        internal Tile Frame(Sprite sprite, WildlifeGesture kind, int side, float age)
        {
            int phase = Phase(kind,age);
            if (phase == 0 || !sprite || !sprite.texture) return null;
            var key = (sprite,kind,side,phase);
            uint revision = sprite.texture.updateCount;
            if (cache.TryGetValue(key,out var old) && old.Revision == revision) return old.Tile;
            if (!body.Read(sprite)) return null;
            const int pad = 4;
            int w = body.Width+pad*2, h = body.Height+pad*2;
            int span = body.Crown-body.Foot, width = body.Right-body.Left+1;
            var pixels = new Color32[w*h];
            void Dot(int x,int y,Color32 c)
            {
                x+=pad; y+=pad;
                if ((uint)x < w && (uint)y < h) pixels[y*w+x]=c;
            }

            // Both feeding sprites face right in the atlas. Turn towards
            // the meal and draw the muzzle down while the legs stay planted.
            bool feeding = kind is WildlifeGesture.Graze or WildlifeGesture.Tear;
            bool turn = feeding && side < 0;
            int bend = phase <= 3 ? phase : 3-phase;
            int mid = (body.Left+body.Right)/2;
            int top = body.Foot;
            int jawX = 0, jawY = body.Crown;
            // Adjacent columns can separate when the muzzle or wings extend.
            // Bridge only consecutive opaque samples from the same source row.
            System.Span<int> previousX = stackalloc int[span+1];
            previousX.Fill(int.MinValue);
            for (int x=body.Left; x<=body.Right; x++)
            {
                float across = 2f*(x-body.Left)/Mathf.Max(1,width-1)-1;
                float neck = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.18f,.83f,across));
                int priorY = -1;
                for (int y=body.Foot; y<=body.Crown; y++)
                {
                    Color32 c = body.Pixel(x,y);
                    ref int lastX = ref previousX[y-body.Foot];
                    if (c.a == 0) { priorY=-1; lastX=int.MinValue; continue; }
                    float rise = (y-body.Foot)/(float)span;
                    float torso = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,body.Shoulder,rise));
                    int px=x, py=y;
                    if (feeding)
                    {
                        float dip = Mathf.Min(2,span*.13f)*bend*(.20f+.80f*neck);
                        py -= Mathf.RoundToInt(dip*torso);
                        px += Mathf.RoundToInt(torso*(bend<0 ? bend : neck*bend*.92f));
                        if (turn) px = body.Left+body.Right-px;
                        if (across > .8f && c.a>=128 && py<=jawY) { jawX=px; jawY=py; }
                    }
                    else if (kind == WildlifeGesture.Listen)
                    {
                        py += Mathf.RoundToInt((phase==1 ? -1 : 2)*torso);
                        px += Mathf.RoundToInt((phase==3 ? 2 : 1)*side*torso);
                    }
                    else if (kind == WildlifeGesture.Flare)
                    {
                        float wing = Mathf.Clamp01((Mathf.Abs(across)-.22f)*1.35f)*torso;
                        py += Mathf.RoundToInt(wing*(phase*2-3));
                        px += Mathf.RoundToInt(across*wing*phase*.75f);
                    }
                    else if (kind == WildlifeGesture.Emerge)
                        py += phase==1 ? -Mathf.RoundToInt(rise*span*.22f) : phase==2 ? 1 : 3;
                    else if (kind == WildlifeGesture.Bristle)
                        py -= Mathf.RoundToInt(torso*(phase==1 ? 2 : 1));
                    if (lastX!=int.MinValue && Mathf.Abs(px-lastX)>1) Dot((px+lastX)/2,py,c);
                    lastX=px;
                    if (priorY>=0 && priorY < py-1) Dot(px,py-1,c);
                    Dot(px,py,c);
                    priorY=py;
                    if (c.a>=128) top = Mathf.Max(top,py);
                }
            }
            if (feeding && phase>=3 && jawY<body.Crown)
            {
                int forward = turn ? -1 : 1;
                if (kind == WildlifeGesture.Graze)
                {
                    Dot(jawX+forward,jawY,new Color32(166,126,36,255));
                    Dot(jawX+2*forward,jawY+1,new Color32(247,198,68,255));
                    Dot(jawX+3*forward,jawY+2,new Color32(255,221,117,255));
                }
                else
                {
                    Dot(jawX,jawY,new Color32(130,35,27,255));
                    Dot(jawX+forward,jawY-1,new Color32(201,67,42,255));
                    if (phase==4) Dot(jawX+forward,jawY-2,new Color32(122,31,26,255));
                }
            }
            if (kind==WildlifeGesture.Bristle)
            {
                for (int i=-2;i<=2;i++)
                {
                    int x=mid+Mathf.RoundToInt(width*.135f*i);
                    int back=top;
                    while (back>body.Foot && pixels[(back+pad)*w+x+pad].a<128) back--;
                    if (back==body.Foot) continue;
                    int n=phase-(i%2==0 ? 0 : 1);
                    for(int j=1;j<=n;j++) Dot(x-j/2,back+j,
                        j==n ? new Color32(255,207,75,255) : new Color32(175,84,28,255));
                }
            }

            Tile tile = old.Tile;
            if (!tile)
            {
                var sheet = new Texture2D(w,h,TextureFormat.RGBA32,false)
                {
                    filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                    name="Wildlife pose", hideFlags=HideFlags.HideAndDontSave
                };
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.hideFlags = HideFlags.HideAndDontSave;
                tile.flags = TileFlags.None;
                tile.colliderType = Tile.ColliderType.None;
                tile.sprite=Sprite.Create(sheet,new Rect(0,0,w,h),(body.Pivot+Vector2.one*pad)/new Vector2(w,h),
                    16,0,SpriteMeshType.FullRect);
                tile.sprite.hideFlags=HideFlags.HideAndDontSave;
            }
            tile.sprite.texture.SetPixels32(pixels);
            tile.sprite.texture.Apply(false,false);
            cache[key]=(tile,revision);
            return tile;
        }

        public void Dispose()
        {
            body.Dispose();
            foreach (var entry in cache.Values)
            {
                var t=entry.Tile;
                if (Application.isPlaying)
                {
                    Object.Destroy(t.sprite.texture);
                    Object.Destroy(t.sprite);
                    Object.Destroy(t);
                }
                else
                {
                    Object.DestroyImmediate(t.sprite.texture);
                    Object.DestroyImmediate(t.sprite);
                    Object.DestroyImmediate(t);
                }
            }
            cache.Clear();
        }
    }
}
