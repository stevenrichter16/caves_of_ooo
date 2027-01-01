using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // Share the same visibility, column light and tree fields as the air.
        // The renderer owns this one material for all pooled character bodies.
        internal AnimatedEntityRenderer GroveActors { private get; set; }
        Material groveBody, groveDeck;
        const string GroveDeckKeyword = "COO_GROVE_DECK";
        static readonly int SkyWind = Shader.PropertyToID("_SkyWind");
        static readonly int DeckOrigin = Shader.PropertyToID("_DeckOrigin");
        static readonly int GroveDrift = Shader.PropertyToID("_GroveDrift");

        static readonly int GroveRoof = Shader.PropertyToID("_GroveRoof");
        static readonly int GroveRoom = Shader.PropertyToID("_GroveRoom");

        void BindRoof(Material receiver)
        {
            var floor = vegetation ? vegetation.GroveFloor : null;
            receiver.SetTexture(GroveRoof, floor?.Roof);
            receiver.SetVector(GroveRoom, floor?.Clearing ?? Vector4.zero);
        }

        void BindGroveBodies()
        {
            if (!GroveActors || GroveActors.CurrentZone != current) return;
            groveBody = GroveActors.SetGroveBodyLight(true);
            if (!groveBody) return;
            BindCanopy(groveBody);
            groveBody.SetMatrix("_WorldToMap", grid.worldToLocalMatrix);
        }

        void BindCanopy(Material receiver)
        {
            BindRoof(receiver);
            receiver.SetTexture("_Exposure", mask);
            receiver.SetTexture("_Grain", noise);
            receiver.SetTexture("_GroveDepth", groveDepth);
            receiver.SetFloat("_Seed", salt & 2047);
        }

        // Ground tiles are already under the sky. A static occupant of the
        // upper floor sits above it, on the same layer as unshaded goods.
        void BindGroveDeck(Material deck)
        {
            if (deck != groveDeck)
            {
                if (groveDeck) groveDeck.DisableKeyword(GroveDeckKeyword);
                groveDeck = deck;
                if (deck)
                {
                    deck.EnableKeyword(GroveDeckKeyword);
                    deck.SetVector(DeckOrigin, new Vector4(ArchwayArt.FootInset, ArchwayArt.Lift));
                }
            }
            if (deck) BindCanopy(deck);
        }

        void UnbindGroveBodies()
        {
            BindGroveDeck(null);
            if (groveBody && GroveActors) GroveActors.SetGroveBodyLight(false);
            groveBody = null;
        }
    }
}
