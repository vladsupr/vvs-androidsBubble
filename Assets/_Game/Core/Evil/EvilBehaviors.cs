using System;

namespace Game.Core.Evil
{
    // Built-in evil behaviors. Each one reads its numbers from a BehaviorSpec (so types can reuse it with different
    // parameters) and acts only through IEvilContext. Registered by id in EvilBubbleRegistry.CreateDefault.

    static class EvilMath
    {
        public const float TwoPi = (float)(Math.PI * 2);
        public const float HalfPi = (float)(Math.PI / 2);
        public const float Deg2Rad = (float)(Math.PI / 180);

        public static float Range(IRandom random, float min, float max) => min + (max - min) * random.NextFloat();

        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;

        /// <summary>Gap between the edges of two bubbles (negative when they overlap).</summary>
        public static float EdgeDistance(Target a, Target b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy) - b.CurrentRadius;
        }

        /// <summary>A point near <paramref name="source"/>, kept inside the play area.</summary>
        public static void Near(IEvilContext context, Target source, float distance, out float x, out float y)
        {
            float angle = context.Random.NextFloat() * TwoPi;
            float r = source.CurrentRadius;
            x = Clamp(source.X + (float)Math.Cos(angle) * distance, r, Math.Max(r, context.Width - r));
            y = Clamp(source.Y + (float)Math.Sin(angle) * distance, r, Math.Max(r, context.Height - r));
        }
    }

    // ---- Movement ---------------------------------------------------------------------------------------------

    /// <summary><c>rise</c>: heads straight up and escapes through the top.</summary>
    public sealed class RiseMovement : EvilBehavior, IMovementBehavior
    {
        public RiseMovement(BehaviorSpec spec) { }

        public override void Init(IEvilContext context, Target bubble)
        {
            bubble.Evil.Heading = EvilMath.HalfPi;
            bubble.Evil.TopEdge = TopEdgeRule.Escape;
        }

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY) { }
    }

    /// <summary><c>drift</c>: heads in a random direction and bounces off the edges. <c>bounceTop</c> 0 lets it escape upwards.</summary>
    public sealed class DriftMovement : EvilBehavior, IMovementBehavior
    {
        readonly bool _bounceTop;

        public DriftMovement(BehaviorSpec spec) => _bounceTop = spec.Number("bounceTop", 1f) > 0f;

        public override void Init(IEvilContext context, Target bubble)
        {
            bubble.Evil.Heading = context.Random.NextFloat() * EvilMath.TwoPi;
            bubble.Evil.TopEdge = _bounceTop ? TopEdgeRule.Bounce : TopEdgeRule.Escape;
        }

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY) { }
    }

    /// <summary><c>hover</c>: drifts slowly (<c>driftFactor</c> of its speed) and stays in the play area.</summary>
    public sealed class HoverMovement : EvilBehavior, IMovementBehavior
    {
        readonly float _factor;

        public HoverMovement(BehaviorSpec spec) => _factor = spec.Number("driftFactor");

        public override void Init(IEvilContext context, Target bubble)
        {
            bubble.Evil.Heading = context.Random.NextFloat() * EvilMath.TwoPi;
            bubble.Evil.TopEdge = TopEdgeRule.Bounce;
        }

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY)
        {
            velocityX *= _factor;
            velocityY *= _factor;
        }
    }

    /// <summary><c>jitter</c>: every <c>intervalMin</c>–<c>intervalMax</c> s turns to a random heading within ±<c>maxAngle</c>° of straight up.</summary>
    public sealed class JitterMovement : EvilBehavior, IMovementBehavior
    {
        readonly float _min, _max, _maxAngle;
        float _timer;

        public JitterMovement(BehaviorSpec spec)
        {
            _min = spec.Number("intervalMin");
            _max = spec.Number("intervalMax");
            _maxAngle = spec.Number("maxAngle") * EvilMath.Deg2Rad;
            if (_min <= 0f || _max < _min) throw new ArgumentException("jitter: need 0 < intervalMin <= intervalMax");
        }

        public override void Init(IEvilContext context, Target bubble) => _timer = EvilMath.Range(context.Random, _min, _max);

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY)
        {
            _timer -= deltaTime;
            if (_timer > 0f) return;

            _timer = EvilMath.Range(context.Random, _min, _max);
            bubble.Evil.Heading = EvilMath.HalfPi + EvilMath.Range(context.Random, -_maxAngle, _maxAngle);
            float speed = bubble.Evil.Speed * context.SpeedUnit;
            velocityX = (float)Math.Cos(bubble.Evil.Heading) * speed;
            velocityY = (float)Math.Sin(bubble.Evil.Heading) * speed;
            context.Cue(EvilCue.DirectionChange, bubble);
        }
    }

    /// <summary>
    /// <c>sine</c> / <c>wobble</c>: sways sideways, <c>amplitudeFraction</c> of the play area's width, one swing every
    /// <c>period</c> seconds.
    /// </summary>
    public sealed class SineMovement : EvilBehavior, IMovementBehavior
    {
        readonly float _amplitudeFraction, _period;
        float _time, _phase;

        public SineMovement(BehaviorSpec spec)
        {
            _amplitudeFraction = spec.Number("amplitudeFraction");
            _period = spec.Number("period");
            if (_period <= 0f) throw new ArgumentException("sine: period must be > 0");
        }

        public override void Init(IEvilContext context, Target bubble) => _phase = context.Random.NextFloat() * EvilMath.TwoPi;

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY)
        {
            _time += deltaTime;
            float omega = EvilMath.TwoPi / _period;
            velocityX += _amplitudeFraction * context.Width * omega * (float)Math.Cos(_time * omega + _phase);
        }
    }

    /// <summary><c>avoidPointer</c>: drifts away from the last tap while it is closer than <c>distanceFraction</c> of the width.</summary>
    public sealed class AvoidPointerMovement : EvilBehavior, IMovementBehavior
    {
        readonly float _distanceFraction, _strength;

        public AvoidPointerMovement(BehaviorSpec spec)
        {
            _distanceFraction = spec.Number("distanceFraction");
            _strength = spec.Number("strength", 1.2f);
        }

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY)
        {
            if (!context.HasLastTap) return;
            float keep = _distanceFraction * context.Width;
            float dx = bubble.X - context.LastTapX, dy = bubble.Y - context.LastTapY;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            if (distance >= keep) return;

            if (distance < 1e-3f) { dx = 0f; dy = 1f; distance = 1f; }
            float push = (1f - distance / keep) * _strength * bubble.Evil.Speed * context.SpeedUnit;
            velocityX += dx / distance * push;
            velocityY += dy / distance * push;
        }
    }

    /// <summary>
    /// <c>dash</c>: every <c>interval</c> s, after a <c>warning</c> flash, dashes in a random direction at <c>speed</c>x
    /// for <c>duration</c> s. Below <c>rageBelowHp</c> HP it enters rage: <c>rageInterval</c> and at least
    /// <c>rageBaseSpeed</c>x between dashes.
    /// </summary>
    public sealed class DashMovement : EvilBehavior, IMovementBehavior
    {
        readonly float _interval, _rageInterval, _speed, _duration, _warning, _rageBaseSpeed;
        readonly int _rageBelowHp;
        float _timer, _dashLeft, _dirX, _dirY;
        bool _warned;

        public DashMovement(BehaviorSpec spec)
        {
            _interval = spec.Number("interval");
            _rageInterval = spec.Number("rageInterval");
            _speed = spec.Number("speed");
            _duration = spec.Number("duration");
            _warning = spec.Number("warning");
            _rageBelowHp = (int)spec.Number("rageBelowHp");
            _rageBaseSpeed = spec.Number("rageBaseSpeed");
            if (_interval <= _warning || _rageInterval <= _warning) throw new ArgumentException("dash: intervals must be longer than the warning");
        }

        public override void Init(IEvilContext context, Target bubble) => _timer = _interval;

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY)
        {
            var state = bubble.Evil;
            if (!state.Rage && bubble.HitPoints < _rageBelowHp)
            {
                state.Rage = true;
                if (state.Speed < _rageBaseSpeed) state.Speed = _rageBaseSpeed;
                if (!state.Dashing && _timer > _rageInterval) _timer = _rageInterval;
            }

            if (state.Dashing)
            {
                _dashLeft -= deltaTime;
                if (_dashLeft <= 0f)
                {
                    state.Dashing = false;
                    _timer = state.Rage ? _rageInterval : _interval;
                    return;
                }

                velocityX = _dirX * _speed * context.SpeedUnit;
                velocityY = _dirY * _speed * context.SpeedUnit;
                return;
            }

            _timer -= deltaTime;
            state.DashWarning = _timer <= _warning;
            if (state.DashWarning && !_warned)
            {
                _warned = true;
                context.Cue(EvilCue.DashWarning, bubble);
            }

            if (_timer > 0f) return;

            float angle = context.Random.NextFloat() * EvilMath.TwoPi;
            _dirX = (float)Math.Cos(angle);
            _dirY = (float)Math.Sin(angle);
            _dashLeft = _duration;
            _warned = false;
            state.DashWarning = false;
            state.Dashing = true;
            context.Cue(EvilCue.Dash, bubble);
        }
    }

    /// <summary><c>stopAtTop</c>: stays pressed against the top edge instead of leaving (list it after the base movement).</summary>
    public sealed class StopAtTopMovement : EvilBehavior, IMovementBehavior
    {
        public StopAtTopMovement(BehaviorSpec spec) { }

        public override void Init(IEvilContext context, Target bubble) => bubble.Evil.TopEdge = TopEdgeRule.Stop;

        public void Move(IEvilContext context, Target bubble, float deltaTime, ref float velocityX, ref float velocityY) { }
    }

    // ---- Hit ----------------------------------------------------------------------------------------------------

    /// <summary><c>crack</c>: shows cracks once it has been hit.</summary>
    public sealed class CrackOnHit : EvilBehavior, IOnHitBehavior
    {
        public CrackOnHit(BehaviorSpec spec) { }

        public void OnHit(IEvilContext context, Target bubble)
        {
            bubble.Evil.Cracked = true;
            context.Cue(EvilCue.Crack, bubble);
        }
    }

    /// <summary>
    /// One teleport jump, shared by <see cref="TeleportOnHit"/> and <see cref="TeleportTimed"/>: flashes for
    /// <c>flash</c> s (hidden, not moving, taps absorbed), reappears at least <c>minDistanceFraction</c> of the play
    /// area's height away, and stays invincible for <c>invincible</c> s after that.
    /// </summary>
    sealed class TeleportJump
    {
        const int Attempts = 12;
        readonly float _minDistanceFraction, _flash, _invincible;
        float _flashLeft, _destX, _destY;

        public TeleportJump(BehaviorSpec spec)
        {
            _minDistanceFraction = spec.Number("minDistanceFraction");
            _flash = spec.Number("flash");
            _invincible = spec.Number("invincible");
        }

        public void Start(IEvilContext context, Target bubble)
        {
            float r = bubble.CurrentRadius;
            float minDistance = _minDistanceFraction * context.Height;
            float bestDistance = -1f;
            for (int i = 0; i < Attempts; i++)
            {
                float x = EvilMath.Range(context.Random, r, Math.Max(r, context.Width - r));
                float y = EvilMath.Range(context.Random, r, Math.Max(r, context.Height - r));
                float dx = x - bubble.X, dy = y - bubble.Y;
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance <= bestDistance) continue;
                bestDistance = distance;
                _destX = x;
                _destY = y;
                if (distance >= minDistance) break;
            }

            _flashLeft = _flash;
            bubble.Evil.Teleporting = true;
            bubble.Evil.InvincibleTime = _flash + _invincible;
            context.Cue(EvilCue.TeleportOut, bubble);
        }

        /// <summary>Finishes a jump in progress once its flash is over.</summary>
        public void Update(IEvilContext context, Target bubble, float deltaTime)
        {
            if (!bubble.Evil.Teleporting) return;
            _flashLeft -= deltaTime;
            if (_flashLeft > 0f) return;

            bubble.X = _destX;
            bubble.Y = _destY;
            bubble.Evil.Teleporting = false;
            context.Cue(EvilCue.TeleportIn, bubble);
        }
    }

    /// <summary>
    /// <c>teleport</c>: when hit, jumps far away (see <see cref="TeleportJump"/>: <c>minDistanceFraction</c>,
    /// <c>flash</c>, <c>invincible</c>).
    /// </summary>
    public sealed class TeleportOnHit : EvilBehavior, IOnHitBehavior, ITimedBehavior
    {
        readonly TeleportJump _jump;

        public TeleportOnHit(BehaviorSpec spec) => _jump = new TeleportJump(spec);

        public void OnHit(IEvilContext context, Target bubble) => _jump.Start(context, bubble);

        public void Update(IEvilContext context, Target bubble, float deltaTime) => _jump.Update(context, bubble, deltaTime);
    }

    /// <summary>
    /// <c>teleportEvery</c>: every <c>intervalMin</c>–<c>intervalMax</c> s (random each time) jumps to a different part of
    /// the play area (see <see cref="TeleportJump"/>: <c>minDistanceFraction</c>, <c>flash</c>, <c>invincible</c>).
    /// The timer waits while a jump is in progress.
    /// </summary>
    public sealed class TeleportTimed : EvilBehavior, ITimedBehavior
    {
        readonly TeleportJump _jump;
        readonly float _intervalMin, _intervalMax;
        float _timer;

        public TeleportTimed(BehaviorSpec spec)
        {
            _jump = new TeleportJump(spec);
            _intervalMin = spec.Number("intervalMin");
            _intervalMax = spec.Number("intervalMax");
            if (_intervalMin <= 0f || _intervalMax < _intervalMin)
                throw new ArgumentException("teleportEvery: need 0 < intervalMin <= intervalMax");
        }

        public override void Init(IEvilContext context, Target bubble) => _timer = NextInterval(context);

        public void Update(IEvilContext context, Target bubble, float deltaTime)
        {
            if (bubble.Evil.Teleporting)
            {
                _jump.Update(context, bubble, deltaTime);
                return;
            }

            _timer -= deltaTime;
            if (_timer > 0f) return;
            _timer = NextInterval(context);
            _jump.Start(context, bubble);
        }

        float NextInterval(IEvilContext context) => EvilMath.Range(context.Random, _intervalMin, _intervalMax);
    }

    /// <summary>
    /// <c>fireRing</c>: when hit, burns the bubbles within <c>radiusFactor</c> times its radius (to their edges).
    /// <c>normalOnly</c> 1 spares evil ones; <c>awardPoints</c> 0 gives no points (and counts as neither pop nor miss).
    /// </summary>
    public sealed class FireRingOnHit : EvilBehavior, IOnHitBehavior
    {
        readonly float _radiusFactor;
        readonly bool _normalOnly, _awardPoints;

        public FireRingOnHit(BehaviorSpec spec)
        {
            _radiusFactor = spec.Number("radiusFactor");
            _normalOnly = spec.Number("normalOnly", 1f) > 0f;
            _awardPoints = spec.Number("awardPoints", 0f) > 0f;
        }

        public void OnHit(IEvilContext context, Target bubble)
        {
            context.Cue(EvilCue.FireRing, bubble);
            float reach = _radiusFactor * bubble.CurrentRadius;
            var targets = context.Targets;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == bubble || t.IsRemoved) continue;
                if (t.IsEvil && (_normalOnly || t.Evil.Definition.ImmuneToAreaEffects)) continue;
                if (EvilMath.EdgeDistance(bubble, t) > reach) continue;

                if (_awardPoints) context.PopTarget(t, true);
                else context.DestroyTarget(t);
            }
        }
    }

    /// <summary><c>summonAtHp</c>: when its HP drops to <c>hp1</c> (and <c>hp2</c>, <c>hp3</c> if given), summons <c>count</c> <c>into</c> bubbles nearby.</summary>
    public sealed class SummonAtHpOnHit : EvilBehavior, IOnHitBehavior
    {
        readonly int _hp1, _hp2, _hp3, _count;
        readonly string _into;

        public SummonAtHpOnHit(BehaviorSpec spec)
        {
            _hp1 = (int)spec.Number("hp1");
            _hp2 = (int)spec.Number("hp2", -1f);
            _hp3 = (int)spec.Number("hp3", -1f);
            _count = (int)spec.Number("count");
            _into = spec.Text("into");
        }

        public void OnHit(IEvilContext context, Target bubble)
        {
            int hp = bubble.HitPoints;
            if (hp != _hp1 && hp != _hp2 && hp != _hp3) return;

            context.Cue(EvilCue.Summon, bubble);
            for (int i = 0; i < _count; i++)
            {
                EvilMath.Near(context, bubble, bubble.CurrentRadius * 1.6f, out float x, out float y);
                context.SpawnEvil(_into, x, y);
            }
        }
    }

    // ---- Pop ----------------------------------------------------------------------------------------------------

    /// <summary><c>split</c>: when popped, splits into <c>min</c>–<c>max</c> <c>into</c> bubbles.</summary>
    public sealed class SplitOnPop : EvilBehavior, IOnPopBehavior
    {
        readonly int _min, _max;
        readonly string _into;

        public SplitOnPop(BehaviorSpec spec)
        {
            _min = (int)spec.Number("min");
            _max = (int)spec.Number("max");
            _into = spec.Text("into");
            if (_min < 1 || _max < _min) throw new ArgumentException("split: need 1 <= min <= max");
        }

        public void OnPop(IEvilContext context, Target bubble)
        {
            int count = _min + (int)(context.Random.NextFloat() * (_max - _min + 1));
            if (count > _max) count = _max;

            context.Cue(EvilCue.Split, bubble);
            for (int i = 0; i < count; i++)
            {
                EvilMath.Near(context, bubble, bubble.CurrentRadius * 0.5f, out float x, out float y);
                context.SpawnEvil(_into, x, y);
            }
        }
    }

    /// <summary><c>areaExplosion</c>: when popped, pops every bubble within <c>radiusFactor</c> times its radius (to their edges).</summary>
    public sealed class AreaExplosionOnPop : EvilBehavior, IOnPopBehavior
    {
        readonly float _radiusFactor;
        readonly bool _awardPoints;

        public AreaExplosionOnPop(BehaviorSpec spec)
        {
            _radiusFactor = spec.Number("radiusFactor");
            _awardPoints = spec.Number("awardPoints", 1f) > 0f;
        }

        public void OnPop(IEvilContext context, Target bubble)
        {
            context.Cue(EvilCue.Explosion, bubble);
            float reach = _radiusFactor * bubble.CurrentRadius;
            var targets = context.Targets;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == bubble || t.IsRemoved) continue;
                if (t.IsEvil && t.Evil.Definition.ImmuneToAreaEffects) continue;
                if (EvilMath.EdgeDistance(bubble, t) > reach) continue;
                context.PopTarget(t, _awardPoints);
            }
        }
    }

    /// <summary><c>slowMotion</c>: when popped, every bubble moves and ages at <c>scale</c> for <c>duration</c> s.</summary>
    public sealed class SlowMotionOnPop : EvilBehavior, IOnPopBehavior
    {
        readonly float _duration, _scale;

        public SlowMotionOnPop(BehaviorSpec spec)
        {
            _duration = spec.Number("duration");
            _scale = spec.Number("scale");
        }

        public void OnPop(IEvilContext context, Target bubble)
        {
            context.SetTargetTimeScale(_scale, _duration);
            context.Cue(EvilCue.SlowMotionStart, bubble);
        }
    }

    // ---- Escape -------------------------------------------------------------------------------------------------

    /// <summary><c>stealPoints</c>: on escape, takes <c>amount</c> points.</summary>
    public sealed class StealPointsOnEscape : EvilBehavior, IOnEscapeBehavior, IEscapePenaltySource
    {
        readonly int _amount;

        public StealPointsOnEscape(BehaviorSpec spec) => _amount = (int)spec.Number("amount");

        public EscapePenalty Penalty => EscapePenalty.Points;

        public void OnEscape(IEvilContext context, Target bubble) => context.AddScore(-_amount, bubble);
    }

    /// <summary><c>stealScorePercent</c>: on escape, takes <c>percent</c>% of the current score (rounded down).</summary>
    public sealed class StealScorePercentOnEscape : EvilBehavior, IOnEscapeBehavior, IEscapePenaltySource
    {
        readonly float _percent;

        public StealScorePercentOnEscape(BehaviorSpec spec) => _percent = spec.Number("percent");

        public EscapePenalty Penalty => EscapePenalty.Points;

        public void OnEscape(IEvilContext context, Target bubble) =>
            context.AddScore(-(int)(context.Score * _percent / 100f), bubble);
    }

    /// <summary><c>loseLife</c>: on escape, the player loses <c>count</c> lives; <c>shake</c> 1 blasts the screen.</summary>
    public sealed class LoseLifeOnEscape : EvilBehavior, IOnEscapeBehavior, IEscapePenaltySource
    {
        readonly int _count;
        readonly bool _blast;

        public LoseLifeOnEscape(BehaviorSpec spec)
        {
            _count = (int)spec.Number("count", 1f);
            _blast = spec.Number("shake", 1f) > 0f;
        }

        public EscapePenalty Penalty => _count > 0 ? EscapePenalty.Life : EscapePenalty.None;

        public void OnEscape(IEvilContext context, Target bubble)
        {
            if (_blast) context.Cue(EvilCue.PlayerBlast, bubble);
            for (int i = 0; i < _count; i++) context.LoseLife(bubble);
        }
    }

    // ---- Timed --------------------------------------------------------------------------------------------------

    /// <summary><c>phase</c>: visible for <c>visible</c> s, then phased out for <c>hidden</c> s (taps pass through), repeating.</summary>
    public sealed class PhaseTimed : EvilBehavior, ITimedBehavior
    {
        readonly float _visible, _hidden;
        float _time;

        public PhaseTimed(BehaviorSpec spec)
        {
            _visible = spec.Number("visible");
            _hidden = spec.Number("hidden");
            if (_visible <= 0f || _hidden <= 0f) throw new ArgumentException("phase: durations must be > 0");
        }

        public void Update(IEvilContext context, Target bubble, float deltaTime)
        {
            _time += deltaTime;
            float cycle = _visible + _hidden;
            bool phased = _time % cycle >= _visible;
            if (phased == bubble.Evil.Phased) return;

            bubble.Evil.Phased = phased;
            context.Cue(phased ? EvilCue.PhaseOut : EvilCue.PhaseIn, bubble);
        }
    }

    /// <summary><c>possess</c>: every <c>interval</c> s, turns one random normal bubble into an <c>into</c> bubble.</summary>
    public sealed class PossessTimed : EvilBehavior, ITimedBehavior
    {
        readonly float _interval;
        readonly string _into;
        float _timer;

        public PossessTimed(BehaviorSpec spec)
        {
            _interval = spec.Number("interval");
            _into = spec.Text("into");
            if (_interval <= 0f) throw new ArgumentException("possess: interval must be > 0");
        }

        public override void Init(IEvilContext context, Target bubble) => _timer = _interval;

        public void Update(IEvilContext context, Target bubble, float deltaTime)
        {
            _timer -= deltaTime;
            if (_timer > 0f) return;
            _timer = _interval;

            var targets = context.Targets;
            int candidates = 0;
            for (int i = 0; i < targets.Count; i++)
                if (!targets[i].IsRemoved && !targets[i].IsEvil) candidates++;
            if (candidates == 0) return;

            int pick = (int)(context.Random.NextFloat() * candidates);
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i].IsRemoved || targets[i].IsEvil) continue;
                if (pick-- > 0) continue;

                var possessed = context.ConvertToEvil(targets[i], _into);
                context.Cue(EvilCue.Possess, possessed);
                return;
            }
        }
    }

    // ---- Player miss --------------------------------------------------------------------------------------------

    /// <summary><c>speedUpOnMiss</c>: each tap that hits nothing raises its speed by <c>step</c>x, up to its max speed.</summary>
    public sealed class SpeedUpOnMiss : EvilBehavior, IOnPlayerMissBehavior
    {
        readonly float _step;

        public SpeedUpOnMiss(BehaviorSpec spec) => _step = spec.Number("step");

        public void OnPlayerMiss(IEvilContext context, Target bubble)
        {
            var state = bubble.Evil;
            state.Speed = Math.Min(state.Definition.MaxSpeed, state.Speed + _step);
        }
    }
}
