using Game.Core.Drops;
using Game.Core.Evil;

namespace Game.Core
{
    /// <summary>Everything that can happen in a run. Add new kinds here; every subscriber sees them automatically.</summary>
    public enum GameEventKind
    {
        RunStarted,
        TargetSpawned,

        /// <summary>A bubble was popped; <see cref="GameEvent.Value"/> = points awarded (0 if none).</summary>
        TargetPopped,

        /// <summary>A normal bubble ran out of time: a miss that cost a life.</summary>
        TargetExpired,

        GameOver,

        /// <summary>Popped bubbles raised the level; read the new value from <see cref="TapPopGame.Level"/>.</summary>
        LevelUp,

        /// <summary>An evil bubble was hit but survived; <see cref="GameEvent.Value"/> = HP left.</summary>
        TargetHit,

        /// <summary>An evil bubble left the play area or ran out of time; only its own penalties apply.</summary>
        EvilEscaped,

        /// <summary>A bubble was removed by an ability with no points: neither a pop nor a miss.</summary>
        TargetDestroyed,

        /// <summary>Points added or taken outside a pop; <see cref="GameEvent.Value"/> = the actual change.</summary>
        ScoreChanged,

        /// <summary>An evil bubble cost a life; <see cref="GameEvent.Value"/> = lives left.</summary>
        LifeLost,

        /// <summary>A tap hit nothing at all.</summary>
        TapMissed,

        /// <summary>An evil type will appear shortly; <see cref="GameEvent.Tag"/> = its id.</summary>
        EvilAnnounced,

        /// <summary>A presentation hint from an evil bubble (<see cref="GameEvent.Cue"/>).</summary>
        EvilCue,

        /// <summary>A boss was picked: regular spawning stops until the screen is empty; <see cref="GameEvent.Tag"/> = its id.</summary>
        BossQueued,

        /// <summary>The screen is empty: the boss warning starts and the boss follows; <see cref="GameEvent.Tag"/> = its id.</summary>
        BossIncoming,

        /// <summary>The boss fight is over; <see cref="GameEvent.Value"/> = 1 if the boss was popped, 0 if it got away.</summary>
        BossEnded,

        /// <summary>A drop will fall soon: its column at the top is marked; <see cref="GameEvent.Drop"/> = the drop, <see cref="GameEvent.Tag"/> = its kind.</summary>
        DropIncoming,

        /// <summary>A drop starts to fall from the top; <see cref="GameEvent.Drop"/> = the drop.</summary>
        DropSpawned,

        /// <summary>The player tapped a falling drop; its effect follows. Neither a pop nor a miss.</summary>
        DropCollected,

        /// <summary>A drop reached the bottom uncollected; no penalty.</summary>
        DropMissed,

        /// <summary>A life was gained (any source); <see cref="GameEvent.Value"/> = lives now.</summary>
        LifeGained,
    }

    /// <summary>
    /// One gameplay happening, published on <see cref="TapPopGame.Event"/>. This single stream feeds systems
    /// that react to gameplay in general (such as accolade rules), so new events reach them without extra wiring.
    /// A value type with no allocations.
    /// </summary>
    public readonly struct GameEvent
    {
        public GameEvent(GameEventKind kind, float time, Target target = null, int value = 0,
            EvilCue cue = EvilCue.None, string tag = null, Drop drop = null)
        {
            Kind = kind;
            Time = time;
            Target = target;
            Value = value;
            Cue = cue;
            Tag = tag;
            Drop = drop;
        }

        public GameEventKind Kind { get; }

        /// <summary>Play time of the run (seconds) when it happened.</summary>
        public float Time { get; }

        /// <summary>The target involved, or null for run-level events.</summary>
        public Target Target { get; }

        /// <summary>Kind-specific number (points, HP, lives...).</summary>
        public int Value { get; }

        public EvilCue Cue { get; }

        /// <summary>Kind-specific id (such as an evil type id), or null.</summary>
        public string Tag { get; }

        /// <summary>The drop involved (drop events), or null.</summary>
        public Drop Drop { get; }

        public override string ToString() => Target == null ? $"{Kind} @{Time:0.00}" : $"{Kind} #{Target.Id} @{Time:0.00}";
    }
}
