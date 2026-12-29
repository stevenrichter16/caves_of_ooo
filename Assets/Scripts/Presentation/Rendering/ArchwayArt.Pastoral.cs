using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // A crown continues the same column one frame higher. Its owning
        // floor cell controls visibility and tint.
        internal readonly Dictionary<(int,int),Tile> Crowns=new();

        // Fit a whole drawing to each connected bank. A column spans a
        // continuous run of walkable cells. Its floor, fog cuts and crown
        // all share one projection, even where the outline changes rows.
        sealed class PastoralForms
        {
            // Same order as pack-forms.cjs.
            enum Form { Flower, Nest, Cap, Grub, Shell, Ribcage, Stump, WideEffigy, Turtle, Skull, Spine, Leaves, Lotus, Straw, Root, Effigy }
            const int Width=512, Height=384, Stride=4*Width;
            readonly NativeArray<Color32> pixels;

            internal struct Column
            {
                public float top, bottom, u;
                public float detailU, detailY, px;
                public Vector2[] profile;
                public int index;
                public bool vertical;
            }

            internal readonly Dictionary<(int,int),Column[]> Strips=new();
            internal int CrownCount { get; private set; }

            internal static PastoralForms Load(Zone zone, string path)
            {
                var atlas=Resources.Load<Texture2D>(path);
                return atlas && atlas.isReadable && atlas.format==TextureFormat.RGBA32 &&
                    atlas.width==Stride && atlas.height==4*Height ? new PastoralForms(zone,atlas) : null;
            }

            static Form Subject(Zone zone)
            {
                if (zone.HasMeadowBank) return Form.Flower;
                if (zone.HasFallowBank) return Form.Nest;
                if (zone.HasSporewalk) return Form.Cap;
                if (zone.HasLoamyard) return Form.Grub;
                if (zone.HasSaltShelf) return Form.Shell;
                if (zone.HasFirebreak) return Form.Ribcage;
                if (zone.HasSkycup) return Form.Stump;
                if (zone.HasSprayfall) return Form.Turtle;
                if (zone.HasCauseway) return Form.Spine;
                return Form.Effigy;
            }

            // Space above the back row for the parts which stand upright.
            static int Rise(Form form) => form switch
            {
                Form.Shell => 93, Form.Ribcage => 72, Form.Stump => 76,
                Form.Effigy => 76, Form.Nest => 44, Form.Flower => 44,
                Form.Cap => 37, Form.Grub => 15, Form.Turtle => 32,
                Form.Spine => 36, Form.Skull => 43, _ => 8
            };

            // Tall banks change width more than depth. Follow their left
            // and right edges instead of stretching a single column down
            // the middle of a petal. Taper before the last row ends.
            static Vector2[] Outline(RectInt box,Dictionary<(int,int),RectInt> bounds)
            {
                var sides=new Vector2[box.height];
                for (int row=0;row<box.height;row++)
                {
                    int left=box.xMax,right=box.xMin;
                    for (int x=box.xMin;x<box.xMax;x++)
                        if (bounds.TryGetValue((x,row+box.yMin),out var b) && b==box)
                        {
                            left=Math.Min(x,left);
                            right=Math.Max(x+1,right);
                        }
                    sides[row]=new Vector2(left,right);
                }
                var result=new Vector2[box.height*48+144];
                for (int j=0;j<result.Length;j++)
                {
                    var edge=sides[0];
                    for (int r=1;r<sides.Length;r++)
                        edge+=(sides[r]-sides[r-1])*Mathf.SmoothStep(0,1,(j-108-r*48+74)/108f);
                    result[j]=edge;
                }
                return result;
            }

            PastoralForms(Zone zone,Texture2D atlas)
            {
                pixels=atlas.GetPixelData<Color32>(0);
                var plan=zone.UpperLayout;
                var bounds=ComponentBounds(plan,true,zone.HasCauseway);
                var subject=Subject(zone);
                var profiles=new Dictionary<RectInt,Vector2[]>();
                var pool=zone.BankPool==null ? null : zone.GetEntityCell(zone.BankPool);
                foreach (var entry in plan.Supports)
                {
                    var (x,y)=entry.Key;
                    bool north=!plan.TrySupport(x,y-1,out _);
                    if (north) CrownCount++;
                    if (Strips.ContainsKey(entry.Key)) continue;
                    var box=bounds[entry.Key];
                    var form=subject;
                    if (entry.Value==UpperSupport.Span && !zone.HasCauseway)
                        form=zone.HasMeadowBank ? Form.Lotus : zone.HasFallowBank ? Form.Straw : Form.Leaves;
                    bool Same(int a,int b) => bounds.TryGetValue((a,b),out var other) && other==box;
                    int back=y, front=y;
                    while (Same(x,back-1)) back--;
                    while (Same(x,front+1)) front++;
                    var strip=new Column[32];
                    for (int row=back;row<=front;row++) Strips[(x,row)]=strip;

                    Vector2[] outline=null;
                    if (form is Form.Effigy or Form.Flower or Form.Cap or Form.Nest)
                    {
                        if (!profiles.TryGetValue(box,out outline))
                            profiles[box]=outline=Outline(box,bounds);
                    }

                    // A Sodden spur is a skull resting on the backbone.
                    // The uninterrupted one-row walk on either side is bone.
                    int first=box.xMin, last=box.xMax;
                    int spineRow=box.yMin;
                    if (form==Form.Spine)
                    {
                        // The stair at the far end pins the backbone regardless
                        // of which bank has the spur.
                        for (int row=box.yMin;row<box.yMax;row++)
                            if (Same(first,row)) { spineRow=row; break; }
                        if (front>back)
                        {
                            form=Form.Skull;
                            first=x; last=x+1;
                            bool Deep(int a) => Same(a,spineRow) &&
                                (Same(a,spineRow-1) || Same(a,spineRow+1));
                            while (Deep(first-1)) first--;
                            while (Deep(last)) last++;
                        }
                    }

                    // A short spur below the main trunk is a separate buttress.
                    int l=x,r=x+1;
                    if (form==Form.Stump)
                    {
                        while (Same(l-1,front)) l--;
                        while (Same(r,front)) r++;
                    }
                    bool root=form==Form.Stump && r-l<=3 && box.width>=5;

                    // Ease the back and front contours over adjacent columns.
                    // Only overlapping runs can share an edge, never a gap.
                    var edges=new List<(int col,int top,int bottom)>();
                    for (int a=Math.Max(first,x-4);a<=Math.Min(last-1,x+4);a++)
                    {
                        int b=back;
                        while (b<=front && !Same(a,b)) b++;
                        if (b>front) continue;
                        int c=b;
                        while (Same(a,b-1)) b--;
                        while (Same(a,c+1)) c++;
                        edges.Add((a,b*48,(c+1)*48));
                    }
                    for (int i=0;i<32;i++)
                    {
                        float px=x+(i+.5f)/32f;
                        float start=0, end=0, total=0, ceiling=float.MinValue, toe=float.MaxValue;
                        foreach (var edge in edges)
                        {
                            float distance=Mathf.Abs(px-edge.col-.5f);
                            float weight=Mathf.Max(0,3.5f-distance);
                            float clearance=48f*Mathf.Max(0,distance-.5f);
                            // Ease into a shorter neighbor before reaching the
                            // seam. No strip can spend the next tile's pixels.
                            toe=Mathf.Min(toe,edge.bottom+36+clearance);
                            ceiling=Mathf.Max(ceiling,edge.top-108-clearance);
                            weight*=weight;
                            start+=edge.top*weight; end+=edge.bottom*weight; total+=weight;
                        }
                        start/=total; end/=total;
                        float u=(px-first)/(last-first);
                        bool vertical=form==Form.Leaves && box.height>box.width;
                        float top=Mathf.Max(ceiling,start-Rise(form));
                        float bottom=Mathf.Min(toe,end+33);
                        if (form==Form.Spine || form==Form.Skull)
                        {
                            bottom=spineRow*48+81;
                            top=spineRow*48-36;
                            if (form==Form.Skull)
                            {
                                top=box.yMin*48-37;
                                bottom=(spineRow==box.yMin ? spineRow+2 : spineRow+1)*48+35;
                            }
                        }
                        if (outline!=null)
                        {
                            top=box.yMin*48-Rise(form);
                            bottom=box.yMax*48+32;
                        }
                        if (form==Form.Stump && front==box.yMax-1)
                        {
                            float t=Mathf.Min(px-first,last-px);
                            bottom=Mathf.Max(bottom,front*48+52*Mathf.Clamp01(t));
                        }
                        if (form==Form.Ribcage)
                            top=Mathf.Max(ceiling,box.yMin*48-46);
                        // Keep the face level across the cut in the bank.
                        // The water still comes from the actual pool entity.
                        if (form==Form.Turtle && pool!=null && box.Contains(new Vector2Int(pool.X,pool.Y)))
                        {
                            float mouth=pool.X+.5f;
                            u=px<mouth ? .5f*(px-first)/(mouth-first) : .5f+.5f*(px-mouth)/(last-mouth);
                            float mix=Mathf.SmoothStep(0,1,(Mathf.Abs(u-.5f)-.18f)/.26f);
                            bottom=Mathf.Lerp(pool.Y*48+60,bottom,mix);
                            top=Mathf.Lerp(box.yMin*48-15,top,mix);
                        }
                        if (form is Form.Leaves or Form.Lotus or Form.Straw)
                        {
                            if (plan.TrySupport(x,front+1,out _)) bottom=(front+1)*48;
                            if (plan.TrySupport(x,back-1,out _)) top=back*48;
                        }
                        strip[i]=new Column {
                            top=top,bottom=bottom,u=u,index=(int)form,vertical=vertical,
                            px=px,profile=outline,
                            detailU=root ? (px-l)/(r-l) : (px-box.xMin)*2/box.width,
                            detailY=form==Form.Stump ? (root ? front*48-15 : -128) : spineRow*48
                        };
                    }
                }
            }

            internal Color32 Pixel(Column col,int y)
            {
                float v=(y+.5f-col.top)/(col.bottom-col.top),u=col.u;
                var form=(Form)col.index;
                if (form is Form.Spine or Form.Skull)
                {
                    if (form==Form.Skull && v>=0 && v<1)
                    {
                        var head=Sample(form,u,v);
                        if (head.a!=0) return head;
                    }
                    float bone=(y+.5f-col.detailY+36)/117f;
                    if (bone<0 || bone>=1) return default;
                    return Sample(Form.Spine,col.detailU-Mathf.Floor(col.detailU),bone);
                }
                if (form==Form.Stump && y>=col.detailY && col.detailY> -128)
                {
                    var buttress=Sample(Form.Root,col.detailU,(y+.5f-col.detailY)/99f);
                    if (buttress.a!=0) return buttress;
                }
                if (v<0 || v>=1) return default;
                if (col.profile!=null)
                {
                    var edge=col.profile[y-(int)col.top+108-Rise(form)];
                    u=(col.px-edge.x)/(edge.y-edge.x);
                    if (u<0 || u>=1) return default;
                }
                if (col.vertical) (u,v)=(v,1-u);
                if (form==Form.Lotus) return Sample(form,.105f+.79f*u,v);
                if (form==Form.Straw) return Sample(form,.072f+.856f*u,v);
                if (form==Form.Effigy) return Sample(form,.055f+.89f*u,v);
                if (form!=Form.Leaves && form!=Form.Turtle)
                {
                    // Preserve the outline but broaden the walkable part.
                    float inset=form==Form.Flower || form==Form.Cap ? .04f : .026f;
                    u+=inset*Mathf.Sin(2*Mathf.PI*u);
                }
                return Sample(form,u,v);
            }

            Color32 Sample(Form form,float u,float v)
            {
                int x=(int)form%4*Width+Mathf.Clamp((int)(u*Width),0,Width-1);
                int row=(int)form/4*Height+Mathf.Clamp((int)(v*Height),0,Height-1);
                var c=pixels[(4*Height-1-row)*Stride+x];
                if (c.a<97) return default;
                c.a=255;
                return c;
            }
        }
    }
}

