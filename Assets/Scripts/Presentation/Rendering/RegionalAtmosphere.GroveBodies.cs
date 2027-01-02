using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // Share the same visibility, column light and tree fields as the air.
        // The renderer owns this one material for all pooled character bodies.
        internal AnimatedEntityRenderer GroveActors { private get; set; }
        Material groveBody;
        static readonly int GroveDrift = Shader.PropertyToID("_GroveDrift");

        static readonly int GroveRoof = Shader.PropertyToID("_GroveRoof");
        static readonly int GroveRoom = Shader.PropertyToID("_GroveRoom");

        private static int VillageLight(string zoneId)
            => zoneId switch
            {
                TineCompositionPlan.ZoneID=>2,
                CinderholdCompositionPlan.ZoneID=>3,
                "Overworld.5.9.0"=>4,
                MarrowstyeCompositionPlan.ZoneID=>5,
                QuillholdCompositionPlan.ZoneID=>6,
                TallyCompositionPlan.ZoneID=>7,
                SumpholdCompositionPlan.ZoneID=>8,
                SlipEastLighting.ZoneId=>9,
                GantryCompositionPlan.ZoneID=>1,
                _=>0
            };

        static readonly int WritingLight=Shader.PropertyToID("_WritingLight");
        Vector4 writingLight;

        // Pixel coordinates in map space. The last-seen desk and an
        // undescribed neighbour must never cast a live pool through fog.
        internal static Vector4 CopyLampPositions(Zone zone)
        {
            static Vector2 Wick(Cell cell) => cell is { IsVisible:true, Explored:true, IsInterior:true }
                ? new Vector2(cell.X*16+13,cell.Y*24+4) : new Vector2(-128,-128);
            var lamps=QuillholdDeskLighting.Sources(zone);
            var left=Wick(lamps.Left);
            var right=Wick(lamps.Right);
            return new Vector4(left.x,left.y,right.x,right.y);
        }

        void BindRoof(Material receiver)
        {
            if(townLight && current.ZoneID is QuillholdCompositionPlan.ZoneID or TallyCompositionPlan.ZoneID)
                receiver.SetVector(WritingLight, writingLight);
            var floor = vegetation ? vegetation.GroveFloor : null;
            receiver.SetTexture(GroveRoof, floor?.Roof);
            receiver.SetVector(GroveRoom, townLight ? new Vector4(648,300,6,VillageLight(current.ZoneID))
                : vegetation && vegetation.HasMarket(current)
                ? new Vector4(656,300,5,0) : floor?.Clearing ?? Vector4.zero);
        }

        void BindGroveBodies()
        {
            if (!GroveActors || GroveActors.CurrentZone != current) return;
            groveBody = GroveActors.SetGroveBodyLight(true);
            if (!groveBody) return;
            BindRoof(groveBody);
            groveBody.SetTexture("_Exposure", mask);
            groveBody.SetTexture("_Grain", noise);
            groveBody.SetTexture("_GroveDepth", groveDepth);
            groveBody.SetMatrix("_WorldToMap", grid.worldToLocalMatrix);
            groveBody.SetFloat("_Seed", salt & 2047);
        }

        void UnbindGroveBodies()
        {
            if (groveBody && GroveActors) GroveActors.SetGroveBodyLight(false);
            groveBody = null;
        }
    }
}
