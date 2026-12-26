namespace CavesOfOoo.Core
{
    /// <summary>
    /// Has just been knocked back by a heavy stone weapon and stands ready for the next blow, so a heavy weapon buys a
    /// step of room now and then and never keeps anyone away for good (<see cref="MaterialTraits.Shove"/>). It does
    /// nothing against skills, spells, hooks or a grip.
    /// </summary>
    public sealed class FirmFootingEffect : Effect
    {
        public const int Turns = 3;
        public override string DisplayName => "firm-footed";
        public FirmFootingEffect() { Duration = Turns; }
        public override bool OnStack(Effect incoming)
        {
            if (incoming is not FirmFootingEffect) return false;
            Duration = System.Math.Max(Duration, incoming.Duration); return true;
        }
    }
}
