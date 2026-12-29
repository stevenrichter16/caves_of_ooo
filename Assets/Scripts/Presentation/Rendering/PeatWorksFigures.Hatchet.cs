using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksFigures
    {
        // A wider canvas gives the back boot and pack room to move. The pivot
        // stays under the original sole, including while the rear heel lifts.
        internal sealed class HatchetBodies : System.IDisposable
        {
            // hood offset, belt offset, front step, back heel lift, pack lag
            static readonly (int hx,int hy,int hip,int drop,int step,int heel,int pack)[] Keys =
            {
                ( 0, 0, 0,0,0,0, 0), // guard
                (-1,-1,-1,1,0,0,-1), // sit on back leg
                (-2, 0,-1,0,1,0,-1), // shoulder under the handle
                (-1, 0, 0,0,2,0,-2), // plant
                ( 1,-1, 1,1,2,1,-1), // rotate across the belt
                ( 3, 0, 1,1,2,1, 0), // contact
                ( 4,-1, 2,2,2,2, 2), // fold over the brace
                ( 1, 0, 0,1,2,0, 1), // pull free
                ( 0,-1, 0,1,1,0, 1), // catch
                ( 0,-1, 0,1,0,0, 0), // settle
                (-2,-2,-1,2,0,0, 0), // coil on the back leg
                (-2, 1,-1,0,1,0,-2), // stretch under the grip
                ( 0, 1, 1,0,2,0,-2), // plant with elbow high
                ( 2, 0, 1,0,2,1,-1), // lead the edge into contact
                ( 3,-2, 1,2,2,0, 3), // sit down against the buried edge
                ( 2,-1, 0,1,2,0, 3), // hips withdraw before the grip
                ( 0, 1,-1,0,2,0, 2)  // blade comes free
            };

            // The active shoulder travels ahead of the belt, then drops
            // behind it on the pull. The free arm stays close to the ribs.
            static readonly (int near, int far, int y)[] Sockets =
            {
                (-2,2,12), (-3,2,11), (-4,1,12), (-3,2,13), (-1,3,13),
                ( 1,4,13), ( 2,5,12), (-1,3,12), (-2,2,11), (-2,2,12),
                (-4,1,10), (-4,1,13), (-2,3,14), ( 0,4,14), ( 1,4,12),
                ( 0,3,12), (-2,2,13)
            };

            internal static Vector2 Shoulder(int phase, bool far, bool north)
            {
                var socket = Sockets[phase];
                return north ? MeleeBodies.NorthShoulder(Keys[phase].hx, socket.y, far)
                    : new Vector2(far ? socket.far : socket.near, socket.y);
            }

            const int Size = 24, Height = 26;
            readonly Texture2D atlas;
            readonly Sprite[] frames = new Sprite[Keys.Length];

            public HatchetBodies(bool peat, bool north = false)
            {
                int width=Size*Keys.Length;
                var pixels=new Color32[width*Height];
                for(int i=0;i<Keys.Length;i++)
                {
                    if(north) MeleeBodies.PaintNorthChop(pixels,width,Size*i+Size/2,peat,Keys[i]);
                    else DrawBody(pixels,width,i,peat);
                }
                atlas=new Texture2D(width,Height,TextureFormat.RGBA32,false) {
                    name=north ? "North hatchet stance" : "Hatchet stance", filterMode=FilterMode.Point,
                    wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave
                };
                atlas.SetPixels32(pixels);
                atlas.Apply(false,true);
                for(int i=0;i<Keys.Length;i++)
                {
                    var sprite=Sprite.Create(atlas,new Rect(i*Size,0,Size,Height),new Vector2(.5f,0),
                        16,0,SpriteMeshType.FullRect);
                    sprite.hideFlags=HideFlags.HideAndDontSave;
                    sprite.name=(north ? "North hatchet stance " : "Hatchet stance ")+i;
                    frames[i]=sprite;
                }
            }

            public Sprite this[int index] => frames[index];

            static void DrawBody(Color32[] pixels,int width,int index,bool peat)
            {
                var p=Keys[index];
                void Dot(int x,int y,char ink)
                {
                    if(ink=='.' || x < -12 || x>=12 || y<0 || y>=Height)return;
                    pixels[y*width+index*Size+12+x]=peat?Ink(ink):OpeningInk(ink);
                }
                void Row(int x,int y,string s)
                {
                    for(int k=0;k<s.Length;k++)Dot(x+k,y,s[k]);
                }
                // Load the bent front knee over the planted toe. The back
                // boot rolls onto the ball of the foot as the pelvis turns.
                int toe=3+p.step, rear=-3;
                int knee=toe+(p.drop>0?1:0);
                Row(toe-2,1,"#####"); Row(toe-2,2,"#be##"); Row(knee-2,3,"#bk#");
                Row(rear-1+p.heel,1,p.heel==0?"####":"###");
                Row(rear-1+p.heel,2,"#eb#");
                Row(rear-1+p.heel,3,"#kb#");
                for(int y=4;y<=7;y++)
                {
                    Row(rear-1+p.heel+(y-4)*p.hip/3,y,"#bbb#");
                    Row(knee-2-(y-3)/2,y,"#bb#");
                }
                int b=6-p.drop;
                for(int k=0;k<8;k++)
                {
                    int mid=p.hip+(p.hx-p.hip)*k/7;
                    Row(mid-4,b+k,"#eggyeg#");
                    if(k<3)Row(mid-5,b+k,"#egyygeg##");
                    if(!peat) Row(mid-1,b+k,"fff");
                }
                Row(p.hip-4,b+2,"#bbbbbbf#");
                Row(p.hip-1,b+2,"fg");
                // Far arm guards the ribs, then checks the forward motion.
                int brace=p.hx+3;
                Row(brace,11+p.hy,"#gg#");
                Row(brace,10+p.hy,"#eb#");
                Row(brace-1,9+p.hy,"#fb#");
                Row(brace-1,8+p.hy,"###");
                if(peat)
                {
                    int coat=p.pack-7;
                    Row(coat,b-1,"#####"); Row(coat,b,"#eegg#");
                    Row(coat+1,b+1,"#egg#"); Row(coat+1,b+2,"#eg#");
                    Row(coat,9+p.hy,"####"); Row(coat,10+p.hy,"#bb#");
                    Row(coat,11+p.hy,"#fb#"); Row(coat,12+p.hy,"#bb#");
                    Row(coat,13+p.hy,"####");
                    for(int j=0;j<=10;j++)
                        Row(p.hx-8,23-j+p.hy,Hood[j]);
                    Row(p.hx-3,12+p.hy,"grrre");
                    if(p.heel>0) Row(coat-2,12+p.hy,"rroor");
                }
                else
                {
                    for (int y=b+8; y<=13+p.hy; y++) Row(p.hx-3,y,"ggfffgg");
                    for(int j=0;j<OpeningHead.Length;j++)
                        Row(p.hx-4,22-j+p.hy,OpeningHead[j]);
                }
            }

            // Same hood, face slit and six colors as opening-base frame zero.
            static readonly string[] OpeningHead = {
                "..gggg..",".eyyyyg.",".yyyyyy.","gyyyyyyg","gg####gg",
                "gg#ff#y.","gg#ff#y.","ggeeeee.","..bbbbb."
            };
            internal static Color32 OpeningInk(char symbol)
            {
                int c=symbol switch { '#' or 'k'=>0x342e25,'b'=>0x5f4830,'g'=>0xc99538,
                    'e'=>0x9c6b32,'y'=>0xe8b34b,_=>0xe4d0a0 };
                return new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            }
            public void Dispose()
            {
                foreach(var sprite in frames) Release(sprite);
                Release(atlas);
            }
            static void Release(Object o)
            {
                if(Application.isPlaying)Object.Destroy(o);
                else Object.DestroyImmediate(o);
            }
        }
    }
}
