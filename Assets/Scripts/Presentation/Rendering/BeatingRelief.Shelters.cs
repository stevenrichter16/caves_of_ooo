using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // Named settlements use the real Beating light grade. Load their additional
        // atlas only at the settlement. The base and wild camp pages retain
        // their existing frame numbers and deterministic seeds.
        const int GuestMemory=SpringMemory+16;
        const int ResidentStart=608;
        readonly struct Shelter
        {
            internal readonly int X,Y,W,H,EntryX,EntryY,Job;
            internal Shelter(int x,int y,int width,int height,int dx,int dy,int station)
            {
                X=x;Y=y;W=width;H=height;EntryX=dx;EntryY=dy;Job=station;
            }
        }
        Shelter[] shelters;
        Color32[] shelterPixels;
        Tile[] shelterTiles;
        Sprite[] shelterArt;
        Texture2D shelterSheet;
        string shelterZone;
        int shelterSeed;

        internal static bool HasShelters(Zone z) =>
            z?.ZoneID is WellmeetCompositionPlan.ZoneID or FirstTentCompositionPlan.ZoneID or StillleafSaltVault.ZoneId
                or LastCounterCompositionPlan.ZoneID && SettlementSite(z);

        void PrepareShelters(Zone z)
        {
            // Reuse one town page across an excursion. A change of town
            // or seed replaces it. An unrelated biome cannot read it.
            if(!camp && !vault && !counter)return;
            if(!HasShelters(z))
            {
                DropShelters();
                return;
            }
            int worldSeed=WorldLocationContext.For(z).WorldSeed;
            if(shelterZone!=z.ZoneID || shelterSeed!=worldSeed)DropShelters();
            if(shelterSheet)return;
            if(counter)SetCounter(worldSeed);
            else if(firstTent)SetOath(CourtFor(z));
            else if(!vault)SetWellmeet(worldSeed);
            shelterZone=z.ZoneID;
            shelterSeed=worldSeed;
            int count=(ResidentStart+PeatWorksFigures.ResidentCount+Columns-1)/Columns*Columns;
            int height=count/Columns*H;
            shelterArt=new Sprite[count];
            shelterTiles=new Tile[count];
            shelterPixels=new Color32[Width*height];
            var previous=drawing;
            drawing=shelterPixels;
            try
            {
                if(counter)DrawCounter();
                else if(vault)DrawVault(worldSeed);
                else if(firstTent)DrawOath();else DrawWellmeet();
                for(int j=0;j<PeatWorksFigures.ResidentCount;j++)
                    PeatWorksFigures.Draw(drawing,Width,ResidentStart+j,PeatWorksFigures.Watch+j,0);
            }
            finally { drawing=previous; }
            shelterSheet=new Texture2D(Width,height,TextureFormat.RGBA32,false)
            {
                name=counter?"Last Counter · consignments":vault?"The Salt-Vault · index":firstTent?"First Tent · the oath":"Wellmeet · woven walls",filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave
            };
            shelterSheet.SetPixelData(shelterPixels,0);
            shelterSheet.Apply(false,true);
        }

        void DropShelters()
        {
            if(shelterTiles!=null)foreach(var piece in shelterTiles)if(piece)Release(piece);
            if(shelterArt!=null)foreach(var image in shelterArt)if(image)Release(image);
            Release(shelterSheet);shelterSheet=null;shelterZone=null;
            shelterArt=null;shelterTiles=null;shelterPixels=null;shelters=null;
        }

        void AtLoom(int index,int variation=0)
        {
            ox=index%Columns*W;
            oy=(index/Columns+1)*H-1;
            seed=unchecked((uint)(index+1627+variation*37)*277803737u);
        }

        Sprite ClothPiece(int index)
        {
            if(shelterArt[index])return shelterArt[index];
            var rect=new Rect(index%Columns*W,index/Columns*H,W,H);
            var piece=Sprite.Create(shelterSheet,rect,new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
            piece.name=(counter?"Dispatch ":vault?"Register ":"Felt ")+index;
            piece.hideFlags=HideFlags.HideAndDontSave;
            return shelterArt[index]=piece;
        }

        Tile ShelterPiece(int index)
        {
            if(shelterTiles[index])return shelterTiles[index];
            Tile t;
            int frames=ShelterFrames(index,out float rate);
            if(frames>1)
            {
                var loop=ScriptableObject.CreateInstance<SeasonalStandTile>();
                loop.speed=rate;
                loop.townLoop=true;
                loop.breeze=new Sprite[frames];
                for(int i=0;i<frames;i++)loop.breeze[i]=ClothPiece(index+i);
                t=loop;
            }
            else t=ScriptableObject.CreateInstance<Tile>();
            t.flags=TileFlags.None;
            t.colliderType=Tile.ColliderType.None;
            t.sprite=ClothPiece(index);
            t.name=t.sprite.name;
            t.hideFlags=HideFlags.HideAndDontSave;
            return shelterTiles[index]=t;
        }

        Color32 LastCloth(int frame,int x,int y)
        {
            int n=frame-GuestMemory;
            var c=shelterPixels[(n/Columns*H+y)*Width+n%Columns*W+x];
            return c.a==255?c:pixels[y*Width+x];
        }

        void Thread(int a,int b,int c,int d,int dye)
        {
            int n=Math.Max(1,Math.Max(Math.Abs(c-a),Math.Abs(d-b)));
            for(int i=0;i<=n;i++)
                Dot(a+(int)Math.Round((c-a)*i/(double)n),b+(int)Math.Round((d-b)*i/(double)n),dye);
        }
    }
}
