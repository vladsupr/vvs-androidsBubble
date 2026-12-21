using System.Collections.Generic;

namespace Game.Core.Evil
{
    /// <summary>Presentation hints an evil bubble gives while it acts (sounds, flashes, texts). Carried by <see cref="GameEvent.Cue"/>.</summary>
    public enum EvilCue
    {
        None,
        DirectionChange, // Imp giggle
        PhaseOut,        // Wraith whisper, fades
        PhaseIn,
        TeleportOut,     // Watcher Eye flash before it jumps
        TeleportIn,
        Crack,
        FireRing,        // Lucifer's Hellfire Ring
        Explosion,       // Hellbomb popped in time
        PlayerBlast,     // an escape hurt the player (strong shake)
        Summon,
        Possess,
        Split,
        DashWarning,
        Dash,
        SlowMotionStart, // "Hell Freezes Over"
        SlowMotionEnd,
    }

    /// <summary>How an evil bubble treats the top edge of the play area.</summary>
    public enum TopEdgeRule
    {
        /// <summary>Leaves through the top and escapes (risers).</summary>
        Escape,

        /// <summary>Bounces back down (drifters, hoverers).</summary>
        Bounce,

        /// <summary>Stays pressed against it (Hellbomb waits for its countdown).</summary>
        Stop,
    }

    /// <summary>
    /// Base of every evil behavior. A behavior also implements one or more hook interfaces below; one instance is
    /// created per bubble (it may keep per-bubble state such as timers). Register new behaviors in
    /// <see cref="EvilBubbleRegistry.CreateDefault"/>.
    /// </summary>
    public abstract class EvilBehavior
    {
        /// <summary>Called once when the bubble appears, before its first update.</summary>
        public virtual void Init(IEvilContext context, Target bubble) { }
    }

    /// <summary>
    /// Adjusts the bubble's velocity (play-area units per second) each tick. The base velocity is its heading times its
    /// current speed; behaviors run in definition order and may change the heading or the velocity.
    /// </summary>
    public interface IMovementBehavior
    {
        void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY);
    }

    /// <summary>Tapped but still alive (HP already reduced).</summary>
    public interface IOnHitBehavior
    {
        void OnHit(IEvilContext context, Target bubble);
    }

    /// <summary>HP reached 0 (or popped by an area effect).</summary>
    public interface IOnPopBehavior
    {
        void OnPop(IEvilContext context, Target bubble);
    }

    /// <summary>Left the play area or ran out of time.</summary>
    public interface IOnEscapeBehavior
    {
        void OnEscape(IEvilContext context, Target bubble);
    }

    /// <summary>What letting an evil bubble escape costs the player, worst first. Drives how the escape is presented.</summary>
    public enum EscapePenalty
    {
        /// <summary>Nothing: popping it is optional (the escape "poofs").</summary>
        None,

        /// <summary>Points only (the bubble wears a coin badge).</summary>
        Points,

        /// <summary>A life (a heart flies to the lives row).</summary>
        Life,
    }

    /// <summary>
    /// Implemented by escape behaviors that cost the player something, so the bubble's <see cref="EscapePenalty"/>
    /// follows from its behavior list and new types need no extra wiring.
    /// </summary>
    public interface IEscapePenaltySource
    {
        EscapePenalty Penalty { get; }
    }

    /// <summary>Periodic effects, every tick while on screen.</summary>
    public interface ITimedBehavior
    {
        void Update(IEvilContext context, Target bubble, float deltaTime);
    }

    /// <summary>The player tapped and hit nothing at all.</summary>
    public interface IOnPlayerMissBehavior
    {
        void OnPlayerMiss(IEvilContext context, Target bubble);
    }

    /// <summary>
    /// Everything a behavior may do to the game. The game implements it and turns every call into gameplay events,
    /// so evil bubbles never touch scoring, lives or UI directly.
    /// </summary>
    public interface IEvilContext
    {
        IRandom Random { get; }
        float Width { get; }
        float Height { get; }

        /// <summary>Play-area units per second for speed 1.0x.</summary>
        float SpeedUnit { get; }

        int Score { get; }
        bool HasLastTap { get; }
        float LastTapX { get; }
        float LastTapY { get; }

        /// <summary>Bubbles currently in play (skip <see cref="Target.IsRemoved"/> ones).</summary>
        IReadOnlyList<Target> Targets { get; }

        /// <summary>Adds (or, negative, takes) points; the score never drops below 0.</summary>
        void AddScore(int delta, Target source);

        void LoseLife(Target source);

        /// <summary>Pops another bubble (with or without its points); counts as a pop for level and streak.</summary>
        void PopTarget(Target target, bool awardPoints);

        /// <summary>Removes a bubble with no points; neither a pop nor a miss.</summary>
        void DestroyTarget(Target target);

        /// <summary>Creates an evil bubble at once, ignoring unlocks and limits (splits, summons).</summary>
        Target SpawnEvil(string typeId, float x, float y);

        /// <summary>Replaces a normal bubble with an evil one in the same spot (possession).</summary>
        Target ConvertToEvil(Target target, string typeId);

        /// <summary>Slows (or speeds up) every bubble's movement and ageing for some seconds of play.</summary>
        void SetTargetTimeScale(float scale, float seconds);

        void Cue(EvilCue cue, Target source);
    }
}
