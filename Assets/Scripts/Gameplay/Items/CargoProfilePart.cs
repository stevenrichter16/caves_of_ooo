namespace CavesOfOoo.Core
{
    /// <summary>Explicit storage limits on a moveable shell. Fittings add
    /// weight but never create new inventory slots or a second inventory.</summary>
    public sealed class CargoProfilePart : Part
    {
        public override string Name => "CargoProfile";
        public string Profile;
        public int BasePayload, MaxPayload, Entries;

        internal bool Valid => !string.IsNullOrEmpty(Profile) && BasePayload > 0 && BasePayload <= int.MaxValue - 24
            && MaxPayload >= BasePayload && Entries > 0 && ParentEntity?.GetPart<CargoProfilePart>() == this
            && ParentEntity.GetPart<ContainerPart>()?.MaxItems == Entries;
    }
}
