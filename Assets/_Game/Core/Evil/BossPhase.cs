namespace Game.Core.Evil
{
    /// <summary>Where the run is in a boss sequence (see <see cref="EvilBubbleDefinition.IsBoss"/>).</summary>
    public enum BossPhase
    {
        /// <summary>No boss: regular spawning as usual.</summary>
        None,

        /// <summary>A boss was picked: regular spawning stops until no bubble is left on screen.</summary>
        Clearing,

        /// <summary>The screen is empty and the "BOSS" warning is showing; the boss appears when it ends.</summary>
        Warning,

        /// <summary>The boss is on screen and fought alone (only bubbles it creates itself appear).</summary>
        Fight,
    }
}
