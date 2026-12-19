using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FellingCutscene
    {
        Transform hinge, spread;
        SpriteRenderer scar, rings, veins, heart, fallenShadow;
        Tilemap understory, trees, moss;
        static readonly Vector2[] Tips =
        {
            new(-103,87),new(-73,103),new(-89,123),new(-43,130),new(78,119),
            new(101,104),new(53,136),new(8,149),new(-27,139),new(1,116),
            new(-46,107),new(49,95),new(-18,93),new(24,122),new(0,153),
            new(-114,78),new(111,84),new(-80,80),new(72,77)
        };
        readonly SpriteRenderer[] foliage=new SpriteRenderer[Tips.Length];
        readonly SpriteRenderer[] pods=new SpriteRenderer[8];

        void PlantClearing()
        {
            forest.SetLight(19);
            moss=Map("Moss and earth",-30);
            understory=Map("Bracken",-27);
            trees=Map("Grovelands",-24);
            var random=new System.Random(36);
            int Corner(int x,int y)
            {
                int r=x*x+3*y*y;
                return r<28 || (y<0 && Mathf.Abs(x)<=1) ? 2 : r<57 ? 1 : (x*x+7*y*y+x*y)%5/3;
            }
            for(int y=-7;y<=9;y++)
            for(int x=-18;x<=22;x++)
            {
                int bed=Corner(x,y+1)+3*Corner(x+1,y+1)+9*Corner(x,y)+27*Corner(x+1,y);
                var cell=new Vector3Int(x,y,0);
                moss.SetTile(cell,forest.Get(PeatWorksPalette.MossFrame(bed,random.Next(12))));
                if (bed>36 || random.Next(3)==0) continue;
                int first=random.Next(5)==0?PeatWorksPalette.HealingLeaf:PeatWorksPalette.Fern;
                understory.SetTile(cell,forest.Get(first+random.Next(8)));
            }

            void Tree(int x,int y,int shape)
            {
                int index=PeatWorksPalette.Broadleaf+shape*6;
                for(int j=0;j<2;j++)
                for(int i=0;i<3;i++)
                    trees.SetTile(new Vector3Int(x+i-1,y+1-j,0),forest.Get(index++));
            }
            for(int y=7;y>=-6;y-=2)
            for(int x=-17+random.Next(3);x<22;x+=3+random.Next(2))
            {
                int r=x*x+3*y*y;
                if (r<57 || (y<0 && Mathf.Abs(x)<3) || (x>=0 && x<=13 && y>=-3 && y<3)) continue;
                if(random.Next(6)!=0) Tree(x,y,random.Next(8));
            }
            Tree(-9,-2,1);
            Tree(-7,1,4);
            Tree(8,1,3);
            var apron=Map("Near leaves",90);
            apron.color=new Color(.35f,.48f,.68f);
            for(int i=-16;i<=20;i+=3)
            {
                if (i>=-4 && i<=4) continue;
                int y=i<-5 || i>6?-5:-6;
                int index=PeatWorksPalette.Bower;
                for(int j=0;j<2;j++)
                for(int k=0;k<3;k++)
                    apron.SetTile(new Vector3Int(i+k,y+1-j,0),forest.Get(index++));
            }
        }

        void RaiseTree()
        {
            Layer("Roots",art.Earth,-12);
            Layer("Stump",art.Stump,-9);
            rings=Layer("Heartwood",art.Rings,-8);
            fallenShadow=Layer("Moving shadow",art.Glow,-16);
            fallenShadow.color=new Color(0,.02f,.08f,.96f);
            spread=new GameObject("Crown plane").transform;
            spread.SetParent(stage.transform,false);
            hinge=new GameObject("Hinge").transform;
            hinge.SetParent(spread,false);
            Layer("Bole",art.Trunk,0,0,0,hinge);
            veins=Layer("Sap",art.Grain,1,0,0,hinge);
            scar=Layer("Marked place",art.Wounds[0],2,0,0,hinge);
            heart=Layer("Sap light",art.Glow,4,0,5,hinge);
            for(int i=0;i<Tips.Length;i++)
                foliage[i]=Layer("Spray",art.Sprays[(i*5+1)%8],i<9?-2:6,0,0,hinge);
            (int x,int y,int length)[] seeds=
            {
                (-95,68,21),(-74,54,10),(-65,51,16),(-41,50,11),
                (36,47,13),(57,53,19),(79,54,11),(98,69,22)
            };
            for(int i=0;i<seeds.Length;i++)
            {
                var (x,y,length)=seeds[i];
                pods[i]=Layer("Seed pod",art.Pendant(length),-1,x,y,hinge);
            }
        }

        void PoseTree(float t,int n,float turn,float kick)
        {
            float lean=turn/84;
            float weight=Ease(Progress(lean,.22f,1));
            float shock=n==0?0:Mathf.Exp(-3*(t-Blows[n-1]));
            hinge.localRotation=Quaternion.Euler(0,0,-turn+kick*(n>3?1.2f:.6f)*(n>3?1:-1));
            // As the branches enter the horizontal plane, their projected
            // depth shortens. Keep the break at the exact same world pixel.
            spread.localScale=new Vector3(1,1-.36f*weight,1);
            fallenShadow.transform.localPosition=At(8+109*lean,6+24*Mathf.Sin(lean*Mathf.PI));
            fallenShadow.transform.localScale=new Vector3(4+2*lean,1.8f+3*weight,1);
            scar.sprite=art.Wounds[n];
            rings.enabled=turn>3;
            // Each cut snuffs out a little more of the light in the grove.
            float dusk=(n-shock)/Blows.Length;
            float light=.12f+.041f*n+shock+.045f*Mathf.Sin(t*2);
            if (n==6) light+=.44f*Ease(Progress(t,Blows[5]+1,Break+.2f));
            light=Mathf.Clamp01(light)*(1-Ease(Progress(t,Impact-1.8f,Impact+.15f)));
            veins.color=new Color(1,.86f,.78f,light);
            heart.color=new Color(1,.25f,.13f,.87f*light);
            scar.color=Color.Lerp(new Color(.44f,.31f,.42f),Color.white,.6f+light-weight*.52f);
            for(int i=0;i<pods.Length;i++)
            {
                // Keep gravity vertical. The stalk trails its attachment on
                // the way down and carries forward when the limb stops.
                float swing=Mathf.Sin(t*2.7f+i)*3+kick*16;
                float after=t-Impact;
                swing+=after<0 ? -21*lean*lean : 27*Mathf.Exp(-5*after)*Mathf.Sin(17*after-.9f);
                pods[i].transform.localRotation=Quaternion.Euler(0,0,turn+swing);
                float outAt=Blows[Mathf.Min(i,7-i)+(i>=4?2:0)];
                pods[i].color=Color.Lerp(new Color(1,.82f,.77f),new Color(.24f,.23f,.29f),Ease(Progress(t,outAt,outAt+.54f)));
            }
            for(int i=0;i<foliage.Length;i++)
            {
                var tip=Tips[i];
                float breeze=Mathf.Sin(t*1.85f+i*2)*1.2f;
                float flex=t<Impact ? -weight*(3+i%5) : Mathf.Exp(-5*(t-Impact))*Mathf.Sin((t-Impact)*16-.9f)*(7+i%6);
                var s=foliage[i];
                s.transform.localPosition=At(tip.x+breeze+flex,tip.y+Mathf.Sin(t*2+i)-weight*4);
                float l=(i<9?.68f:1)*(1-.18f*dusk-.18f*weight);
                s.color=new Color(l,l,l+.09f);
            }
            moss.color=Color.Lerp(new Color(.71f,.79f,.98f),new Color(.47f,.57f,.84f),dusk);
            trees.color=understory.color=Color.Lerp(new Color(.57f,.67f,.85f),new Color(.31f,.42f,.69f),dusk);
        }
    }
}
