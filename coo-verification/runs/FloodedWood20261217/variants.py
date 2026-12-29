from pathlib import Path
d=Path(__file__).parent
s=(d/"diamond.cs").read_text()
s=s.replace("        readonly Vector2Int[] positions=new Vector2Int[Width*Width];",'''        readonly EnvironmentSpriteRenderer scenery;
        readonly AnimatedEntityRenderer motion;
        Material edge;
        MaterialPropertyBlock block;
        public static int Style=0;
        Sprite ring;Texture2D ripple;''')
s=s.replace('Tilemap tilemap,int layer)','Tilemap tilemap,int layer, EnvironmentSpriteRenderer scenery=null,AnimatedEntityRenderer motion=null)').replace('            map=tilemap;', '''            map=tilemap;
            this.scenery=scenery;
            this.motion=motion;''')
s=s.replace('Entity player)\n        {','Entity player,out Entity owner)\n        {\n            owner=null;').replace('var owner=World','owner=World').replace('!HasTarget(zone,cell,player)','!HasTarget(zone,cell,player,out var owner)').replace('Place(next++,x,y);','Place(next++,x,y,zone,owner);')
a=s.index('            // A single')
b=s.index('            pixels.SetPixels32',a)
s=s[:a]+'''            var border=new Color32(4,15,24,174);
            var mint=new Color32(179,249,223,161);
            for(int x=3;x<=12;x++)
            {
                colors[x+21*16]=border;
                colors[x+22*16]=(x==3||x==12)?border:mint;
                colors[x+23*16]=border;
            }
'''+s[b:]
s=s.replace('        void Place(int index,int x,int y)','''        void Place(int index,int x,int y,Zone zone,Entity owner)''').replace('            var point=new Vector2Int(x,y);','')
s=s.replace('            else if (cue.enabled && positions[index]==point) return;\n            positions[index]=point;','')
s=s.replace('            cue.transform.position=centre;', '''            cue.transform.SetPositionAndRotation(centre,Quaternion.identity);
            cue.transform.localScale=Vector3.one;
            cue.sortingOrder=7;
            cue.sprite=mark;
            cue.sharedMaterial=shared;
            if(Style==1)
            {
                if(!ring)
                {
                    ripple=new Texture2D(20,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                    var c=new Color32[480];
                    for(int a=0;a<20;a++) for(int b=0;b<8;b++)
                    {
                        float u=(a-9.5f)/9f,v=(b-3.5f)/3f;
                        float k=u*u+v*v;
                        if(k>=.68f && k<1.31f) c[a+b*20]=new Color32(167,247,215,144);
                        else if(k>=.46f && k<1.6f) c[a+b*20]=new Color32(6,22,26,83);
                    }
                    ripple.SetPixels32(c);ripple.Apply();
                    ring=Sprite.Create(ripple,new Rect(0,0,20,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
                }
                cue.sprite=ring;
                cue.sortingOrder=2;
            }
            else if(Style==0 && scenery && zone.GetEntityCell(owner)==zone.GetCell(x,y) && !zone.GetCell(x,y).Objects.Exists(e=>e.HasTag("Player")))
            {
                var actor=motion?motion.CueBody(zone,owner):null;
                var body=actor?actor.sprite:scenery.CueSprite(tile);
                if(body && body.pixelsPerUnit==16)
                {
                    if(!edge) edge=new Material(Resources.Load<Shader>("NearbyOutline"));
                    block??=new MaterialPropertyBlock();
                    var rect=body.rect;
                    block.SetVector("_Box",new Vector4(rect.x,rect.y,rect.width,rect.height));
                    block.SetVector("_Flip",new Vector4(actor&&actor.flipX?-1:1,1,0,0));
                    cue.sprite=body;cue.sharedMaterial=edge;
                    cue.SetPropertyBlock(block);
                    if(actor)
                    {
                       var tr=actor.transform;
                       cue.transform.SetPositionAndRotation(tr.position,tr.rotation);
                       cue.transform.localScale=tr.localScale;
                    }
                }
            }''')
s=s.replace('!zone.GetCell(x,y).Objects.Exists(e=>e.HasTag("Player"))','zone.GetCell(x,y).GetTopVisibleObject()==owner')
s=s.replace("            Release(mark);","            Release(ring);Release(ripple);Release(edge);Release(mark);")
s+='''
namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        internal SpriteRenderer CueBody(Zone zone,Entity owner)
            => zone==_zone && _views.TryGetValue(owner,out var v) && v.Flat && ValidFlatView(v)
               && v.Body && v.Body.enabled && v.Body.gameObject.activeInHierarchy?v.Body:null;
    }
}
'''
(d/'near.cs').write_text(s)
s=(d/'driver-base.cs').read_text().replace('else if(p[0]=="glints")','''else if(p[0]=="style"){NearbyInteractionCues.Style=int.Parse(p[1]);}
                else if(p[0]=="glints")''')
(d/'PlayHarnessKeyDriver.cs').write_text(s)
