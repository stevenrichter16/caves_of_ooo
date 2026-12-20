namespace CavesOfOoo.Core
{
    // Composed work roles start from Creature. Give them the ordinary
    // resident glyph without adding Villager stock, quests or dialogue.
    internal static class TradeAppearance
    {
        internal static void Resident(Entity actor, string role, string color)
        {
            var face = actor.GetPart<RenderPart>();
            face.DisplayName = role;
            face.RenderString = "@";
            face.ColorString = color;
            face.RenderLayer = 10;
        }
    }
}
