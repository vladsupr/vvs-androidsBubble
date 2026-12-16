namespace Game.Core
{
    /// <summary>Everything that can happen in a run. Add new kinds here; every subscriber sees them automatically.</summary>
    public enum GameEventKind
    {
        RunStarted,
        TargetSpawned,
        TargetPopped,
        TargetExpired,
        GameOver,

        /// <summary>Popped bubbles raised the level; read the new value from <see cref="TapPopGame.Level"/>.</summary>
        LevelUp,
    }

    /// <summary>
    /// One gameplay happening, published on <see cref="TapPopGame.Event"/>. This single stream feeds systems
    /// that react to gameplay in general (such as accolade rules), so new events reach them without extra wiring.
    /// </summary>
    public readonly struct GameEvent
    {
        public GameEvent(GameEventKind kind, float time, Target target = null)
        {
            Kind = kind;
            Time = time;
            Target = target;
        }

        public GameEventKind Kind { get; }

        /// <summary>Play time of the run (seconds) when it happened.</summary>
        public float Time { get; }

        /// <summary>The target involved, or null for run-level events.</summary>
        public Target Target { get; }

        public override string ToString() => Target == null ? $"{Kind} @{Time:0.00}" : $"{Kind} #{Target.Id} @{Time:0.00}";
    }
}
