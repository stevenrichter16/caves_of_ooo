namespace CavesOfOoo.Core
{
    /// <summary>ER.1 (Docs/ENDING-ROUTES.md): the taproot's exposed face in the Root
    /// chamber. ER.2: it offers the routes' enactments (<see cref="EndingRoutes"/>)
    /// to the player beside it while no ending has been enacted.</summary>
    public sealed class RootFacePart : Part, IDescribeUse
    {
        public override string Name => "RootFace";
        public int Order => 10;

        internal string CurrentDescription()
        {
            var zone = ParentEntity?.SpatialZone;
            var player = CavesOfOoo.Storylets.StoryletPart.LocalPlayer;
            if (zone?.ZoneID != RootSiteBuilder.ChamberZoneID || ParentEntity.ID != RootSiteBuilder.FaceId
                || player?.SpatialZone != zone || zone.GetEntityCell(ParentEntity) == null) return null;
            return EndingRoutes.SettledFaceDescription(EndingSpine.Enacted(player));
        }

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (context.Owner != ParentEntity || !EndingRoutes.TryConsider(ParentEntity, context.Viewer, context.Zone,
                    EndingRoutes.GatherCommand, out _, out _)) return;
            guide.How.Add("From beside the face, you can read either choice and leave the Root quiet. Each ending takes a separate confirmation.");
            guide.Choices.Add(EndingRoutes.GatherMeaning + " " + EndingRoutes.GatherNeeds);
            guide.Choices.Add(EndingRoutes.SealMeaning + " " + EndingRoutes.SealNeeds);
            guide.ReadyText = "You can consider either choice here.";
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
                EndingRoutes.AddActions(e.GetParameter<InventoryActionList>("Actions"),
                    e.GetParameter<Entity>("Actor") ?? CavesOfOoo.Storylets.StoryletPart.LocalPlayer);
            return true;
        }
    }
}
