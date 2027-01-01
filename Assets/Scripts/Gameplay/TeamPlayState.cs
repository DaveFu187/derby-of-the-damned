namespace DerbyOfTheDamned
{
    /// <summary>Playbook state for one team: one queued play before the whistle, one active play, one cooldown.</summary>
    public sealed class TeamPlayState
    {
        public PlayType Active = PlayType.None;
        public PlayType Queued = PlayType.None;
        public float ActiveTimeLeft;
        public float CooldownLeft;

        public Skater WallA;
        public Skater WallB;

        public Skater WhipBlocker;
        public bool WhipConnected;

        public Skater WaterfallBlocker;
        public bool WaterfallConnected;

        public void ClearActive()
        {
            Active = PlayType.None;
            ActiveTimeLeft = 0f;
            WallA = null;
            WallB = null;
            WhipBlocker = null;
            WhipConnected = false;
            WaterfallBlocker = null;
            WaterfallConnected = false;
        }

        public bool IsBusy
        {
            get { return Active != PlayType.None || CooldownLeft > 0f; }
        }
    }
}
