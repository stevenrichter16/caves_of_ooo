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

        void BindGroveBodies()
        {
            if (!GroveActors || GroveActors.CurrentZone != current) return;
            groveBody = GroveActors.SetGroveBodyLight(true);
            if (!groveBody) return;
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
