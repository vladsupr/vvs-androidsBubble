using System;
using System.Collections.Generic;
using Game.Core.Drops;
using Game.Core.Evil;

namespace Game.Core
{
    /// <summary>
    /// The whole game's rules in plain C#. No UnityEngine dependency, so it behaves identically
    /// on Android, iOS, the Editor and in unit tests. The Unity layer only feeds it time and taps
    /// and draws <see cref="Targets"/>.
    /// Evil bubbles plug in through <see cref="IEvilContext"/> (implemented here), so their behaviors change score,
    /// lives and bubbles only through the same rules and events as everything else.
    /// </summary>
    public sealed class VSTapGame : IEvilContext, IDropContext
    {
        readonly Predicate<Target> _isRemoved = t => t.IsRemoved; // cached: no allocation per flush

        readonly List<Target> _targets = new List<Target>();
        readonly IRandom _random;
        readonly EvilBubbleRegistry _evilRegistry;
        readonly EvilBubbleSpawner _evilSpawner;
        readonly Queue<Target> _popQueue = new Queue<Target>();
        readonly List<EvilBubbleDefinition> _announced = new List<EvilBubbleDefinition>();
        readonly List<float> _announceTimers = new List<float>();
        float _spawnTimer;
        float _timeScaleLeft;
        int _nextId = 1;
        bool _removalsPending;
        bool _hasLastTap;
        float _lastTapX, _lastTapY;
        EvilBubbleDefinition _boss;
        Target _bossTarget;
        float _bossWarningLeft;
        float _bossCooldownLeft;
        readonly HashSet<string> _bossesMet = new HashSet<string>(); // boss ids that appeared this run
        string _lastBossId;
        readonly IRandom _dropRandom;
        readonly DropRegistry _dropRegistry;
        readonly IDropRule[] _dropRules;
        readonly IDropEffect[] _dropEffects;
        readonly bool[] _dropDue; // a rule fired while a drop of its kind was still on screen
        readonly List<Drop> _drops = new List<Drop>();
        int _nextDropId = 1;

        /// <param name="dropRandom">The drops' own random stream; null = seeded from <see cref="DropSettings.Seed"/>. Separate, so drops never change the bubbles' sequence.</param>
        public VSTapGame(GameConfig config, IRandom random, float width, float height, IRandom dropRandom = null)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            ValidateSpawnPace(config.SpawnPace);
            if (config.LevelStepGrowth < 0 || config.LevelStepBase + config.LevelStepGrowth < 1)
                throw new ArgumentOutOfRangeException(nameof(GameConfig.LevelStepBase), "Every level must need at least one pop");
            if (config.Evil == null) throw new ArgumentNullException(nameof(GameConfig.Evil));

            _evilRegistry = EvilBubbleRegistry.CreateDefault(config.Evil);
            _evilSpawner = new EvilBubbleSpawner(config.Evil, _evilRegistry);

            if (config.Drops == null) throw new ArgumentNullException(nameof(GameConfig.Drops));
            if (config.MaxLives < 1) throw new ArgumentOutOfRangeException(nameof(GameConfig.MaxLives));
            _dropRandom = dropRandom ?? new SystemRandom(config.Drops.Seed);
            _dropRegistry = DropRegistry.CreateDefault(config.Drops);
            int kinds = _dropRegistry.Definitions.Count;
            _dropRules = new IDropRule[kinds];
            _dropEffects = new IDropEffect[kinds];
            _dropDue = new bool[kinds];
            for (int i = 0; i < kinds; i++)
            {
                _dropRules[i] = _dropRegistry.CreateRule(_dropRegistry.Definitions[i]);
                _dropEffects[i] = _dropRegistry.CreateEffect(_dropRegistry.Definitions[i]);
            }

            SetPlayArea(width, height);
            Restart();
        }

        public event Action<Target> TargetSpawned;
        public event Action<Target> TargetPopped;
        public event Action<Target> TargetExpired;
        public event Action GameOver;

        /// <summary>Raised with the new level each time popped bubbles raise it.</summary>
        public event Action<int> LevelUp;

        /// <summary>
        /// Every gameplay happening in one stream, raised right after the matching specific event above.
        /// New kinds of happening must be published here too, so general listeners (accolade rules) see them.
        /// </summary>
        public event Action<GameEvent> Event;

        public GameConfig Config { get; }
        public IReadOnlyList<Target> Targets => _targets;
        public float Width { get; private set; }
        public float Height { get; private set; }
        public int Score { get; private set; }
        public int Lives { get; private set; }
        public bool IsGameOver { get; private set; }

        /// <summary>Lives can be gained up to this many (<see cref="GameConfig.MaxLives"/>).</summary>
        public int MaxLives => Config.MaxLives;

        /// <summary>Drops warned about or falling.</summary>
        public IReadOnlyList<Drop> Drops => _drops;

        public DropRegistry DropTypes => _dropRegistry;
        public float ElapsedTime { get; private set; }

        /// <summary>Current level, starting at 1 and raised only by popped bubbles. No maximum.</summary>
        public int Level { get; private set; }

        /// <summary>Bubbles popped in this run (counts towards the next level).</summary>
        public int PopsThisRun { get; private set; }

        /// <summary>Speed of every bubble's movement and ageing (1 = normal; below 1 during "Hell Freezes Over").</summary>
        public float TargetTimeScale { get; private set; } = 1f;

        public EvilBubbleRegistry EvilTypes => _evilRegistry;
        public EvilBubbleSpawner EvilSpawner => _evilSpawner;

        /// <summary>Evil types announced and about to appear.</summary>
        public IReadOnlyList<EvilBubbleDefinition> AnnouncedEvil => _announced;

        /// <summary>Where the run is in a boss sequence; regular spawning is stopped unless this is <c>None</c>.</summary>
        public BossPhase BossPhase { get; private set; }

        /// <summary>The boss being waited for, warned about or fought, or null.</summary>
        public EvilBubbleDefinition PendingBoss => _boss;

        /// <summary>The boss on screen during the <c>Fight</c> phase, or null.</summary>
        public Target BossTarget => _bossTarget;

        /// <summary>Seconds of play left before another boss can be picked.</summary>
        public float BossCooldownLeft => _bossCooldownLeft;

        /// <summary>Boss types whose sequence started in this run (picked or forced), for boss variety.</summary>
        public IReadOnlyCollection<string> BossesMet => _bossesMet;

        bool BossesAllowed => BossPhase == BossPhase.None && _bossCooldownLeft <= 0f;

        /// <summary>Total pops in a run needed to reach <paramref name="level"/> (0 for level 1).</summary>
        public int PopsForLevel(int level)
        {
            int steps = Math.Max(0, level - 1);
            // Sum of (base + growth * n) for n = 1 .. steps.
            return Config.LevelStepBase * steps + Config.LevelStepGrowth * steps * (steps + 1) / 2;
        }

        /// <summary>
        /// Targets per second at the current <see cref="Level"/>: linear between the surrounding
        /// <see cref="GameConfig.SpawnPace"/> checkpoints, the first pace before the first one, the last pace after the last one.
        /// </summary>
        public float CurrentSpawnRate
        {
            get
            {
                var pace = Config.SpawnPace;
                if (Level <= pace[0].Level) return pace[0].PerSecond;

                for (int i = 1; i < pace.Length; i++)
                {
                    if (Level > pace[i].Level) continue;
                    var from = pace[i - 1];
                    var to = pace[i];
                    float t = (Level - from.Level) / (float)(to.Level - from.Level);
                    return from.PerSecond + (to.PerSecond - from.PerSecond) * t;
                }

                return pace[pace.Length - 1].PerSecond;
            }
        }

        /// <summary>Seconds until the next spawn at the current pace.</summary>
        public float CurrentSpawnInterval => 1f / CurrentSpawnRate;

        static void ValidateSpawnPace(SpawnPaceCheckpoint[] pace)
        {
            if (pace == null || pace.Length == 0)
                throw new ArgumentOutOfRangeException(nameof(GameConfig.SpawnPace), "At least one checkpoint is required");

            for (int i = 0; i < pace.Length; i++)
            {
                if (!(pace[i].PerSecond > 0f)) // also rejects NaN
                    throw new ArgumentOutOfRangeException(nameof(GameConfig.SpawnPace), $"Checkpoint {i}: PerSecond must be > 0");
                if (i > 0 && pace[i].Level <= pace[i - 1].Level)
                    throw new ArgumentOutOfRangeException(nameof(GameConfig.SpawnPace), $"Checkpoint {i}: levels must strictly increase");
            }
        }

        public void SetPlayArea(float width, float height)
        {
            if (width <= 0f) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0f) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
        }

        public void Restart()
        {
            _targets.Clear();
            _popQueue.Clear();
            _announced.Clear();
            _announceTimers.Clear();
            _removalsPending = false;
            _hasLastTap = false;
            ResetBoss();
            _bossesMet.Clear();
            _lastBossId = null;
            _drops.Clear();
            TargetTimeScale = 1f;
            _timeScaleLeft = 0f;
            Score = 0;
            Lives = Config.StartLives;
            IsGameOver = false;
            ElapsedTime = 0f;
            Level = 1;
            PopsThisRun = 0;
            _spawnTimer = 0f; // first target appears on the first tick
            foreach (var rule in _dropRules) rule.Reset(this);
            Array.Clear(_dropDue, 0, _dropDue.Length);
            Publish(GameEventKind.RunStarted);
        }

        public void Tick(float deltaTime)
        {
            if (IsGameOver || deltaTime <= 0f) return;

            ElapsedTime += deltaTime;
            UpdateTimeScale(deltaTime);
            float targetDelta = deltaTime * TargetTimeScale;

            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                var target = _targets[i];
                if (target.IsRemoved) continue;
                target.Age += targetDelta;
                if (target.IsEvil || target.Age < target.Lifetime) continue;

                _targets.RemoveAt(i);
                Lives--;
                TargetExpired?.Invoke(target);
                Publish(GameEventKind.TargetExpired, target);
                if (Lives <= 0)
                {
                    EndGame();
                    return;
                }
            }

            UpdateEvil(targetDelta);
            if (IsGameOver) return;
            UpdateAnnouncements(deltaTime);
            FlushRemovals();
            if (IsGameOver) return;
            UpdateDrops(deltaTime, targetDelta);
            UpdateBoss(deltaTime);

            _spawnTimer -= deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = CurrentSpawnInterval;
                // No regular spawns while a boss is waited for, announced or fought.
                if (BossPhase == BossPhase.None && _targets.Count < Config.MaxTargets) Spawn();
            }
        }

        /// <summary>
        /// Tap at play-area coordinates. Returns true if a bubble was hit (popped, or damaged for evil ones).
        /// Phased evil bubbles let taps through; invincible ones absorb them. A tap that hits nothing is a missed tap.
        /// </summary>
        public bool TryTap(float x, float y)
        {
            if (IsGameOver) return false;

            _hasLastTap = true;
            _lastTapX = x;
            _lastTapY = y;

            // Drops first: small, fast and rare, so a tap on one is meant for it. Newest on top.
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                var drop = _drops[i];
                if (drop.State != DropState.Falling || !drop.Contains(x, y)) continue;
                CollectDrop(i);
                return true;
            }

            // The bubble drawn on top takes the tap: the one whose escape costs the most, the newest among equals.
            Target hit = null;
            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                var candidate = _targets[i];
                if (candidate.IsRemoved || !candidate.Contains(x, y)) continue;
                if (candidate.IsEvil && candidate.Evil.Phased) continue; // passes through
                if (hit == null || candidate.EscapePenalty > hit.EscapePenalty) hit = candidate;
            }

            if (hit != null)
            {
                var target = hit;
                if (target.IsEvil)
                {
                    if (target.Evil.IsInvincible) return false; // absorbed: not a hit, not a miss
                    Hit(target);
                }
                else
                {
                    PopTarget(target, true);
                }

                ProcessPopQueue();
                FlushRemovals();
                return true;
            }

            Publish(GameEventKind.TapMissed);
            for (int i = 0; i < _targets.Count && !IsGameOver; i++)
            {
                var target = _targets[i];
                if (target.IsRemoved || !target.IsEvil) continue;
                foreach (var behavior in target.Evil.OnPlayerMiss) behavior.OnPlayerMiss(this, target);
            }
            FlushRemovals();
            return false;
        }

        /// <summary>
        /// Spawns an evil type now (announced first if it has an announcement), ignoring unlocks, share and limits. A boss
        /// skips the wait for an empty screen: its warning starts at once (ignored while a boss sequence is running).
        /// For debugging and tests.
        /// </summary>
        public void ForceSpawnEvil(string typeId)
        {
            if (IsGameOver) return;
            var definition = _evilRegistry.Get(typeId);
            if (definition.IsBoss)
            {
                if (BossPhase != BossPhase.None) return;
                _boss = definition;
                RememberBoss(definition);
                StartBossWarning();
            }
            else if (definition.AnnounceSeconds > 0f) Announce(definition);
            else SpawnEvilInZone(definition);
        }

        void Hit(Target target)
        {
            target.HitPoints--;
            if (target.HitPoints <= 0)
            {
                PopTarget(target, true);
                return;
            }

            Publish(GameEventKind.TargetHit, target, target.HitPoints);
            foreach (var behavior in target.Evil.OnHit)
            {
                behavior.OnHit(this, target);
                if (IsGameOver) return;
            }
        }

        void Spawn()
        {
            var evil = _evilSpawner.Choose(Level, _targets, _announced, _random, BossesAllowed);
            if (evil != null)
            {
                if (evil.IsBoss) QueueBoss(_evilSpawner.VaryBoss(evil, Level, _bossesMet, _lastBossId, _targets, _announced, _random));
                else if (evil.AnnounceSeconds > 0f) Announce(evil);
                else SpawnEvilInZone(evil);
                return;
            }

            float r = Config.TargetRadius;
            var target = new Target(
                _nextId++,
                RandomRange(r, Width - r),
                RandomRange(r, Height - r),
                r,
                Config.TargetLifetime,
                Config.MinRadiusFactor);

            _targets.Add(target);
            TargetSpawned?.Invoke(target);
            Publish(GameEventKind.TargetSpawned, target);
        }

        float RandomRange(float min, float max) =>
            max <= min ? (min + max) * 0.5f : min + (max - min) * _random.NextFloat();

        void EndGame()
        {
            IsGameOver = true;
            _targets.Clear();
            _popQueue.Clear();
            _announced.Clear();
            _announceTimers.Clear();
            _removalsPending = false;
            ResetBoss();
            _drops.Clear();
            GameOver?.Invoke();
            Publish(GameEventKind.GameOver);
        }

        void Publish(GameEventKind kind, Target target = null, int value = 0, EvilCue cue = EvilCue.None, string tag = null, Drop drop = null) =>
            Event?.Invoke(new GameEvent(kind, ElapsedTime, target, value, cue, tag, drop));

        // ---- Evil bubbles ---------------------------------------------------------------------------------------

        void UpdateTimeScale(float deltaTime)
        {
            if (_timeScaleLeft <= 0f) return;
            _timeScaleLeft -= deltaTime;
            if (_timeScaleLeft > 0f) return;

            TargetTimeScale = 1f;
            Publish(GameEventKind.EvilCue, cue: EvilCue.SlowMotionEnd);
        }

        void UpdateEvil(float deltaTime)
        {
            int count = _targets.Count; // bubbles created during the update start moving next tick
            for (int i = 0; i < count; i++)
            {
                var target = _targets[i];
                if (target.IsRemoved || !target.IsEvil) continue;
                var evil = target.Evil;

                if (evil.InvincibleTime > 0f) evil.InvincibleTime = Math.Max(0f, evil.InvincibleTime - deltaTime);

                foreach (var behavior in evil.Timed)
                {
                    behavior.Update(this, target, deltaTime);
                    if (IsGameOver) return;
                }
                if (target.IsRemoved) continue;

                if (!evil.Teleporting) Move(target, evil, deltaTime);
                if (IsGameOver) return;

                if (Escaped(target, evil) || target.Age >= target.Lifetime)
                {
                    Escape(target);
                    if (IsGameOver) return;
                }
            }

            ProcessPopQueue();
        }

        void Move(Target target, EvilBubbleState evil, float deltaTime)
        {
            float speed = evil.Speed * ((IEvilContext)this).SpeedUnit;
            float velocityX = (float)Math.Cos(evil.Heading) * speed;
            float velocityY = (float)Math.Sin(evil.Heading) * speed;
            foreach (var behavior in evil.Movement) behavior.Move(this, target, deltaTime, ref velocityX, ref velocityY);

            target.X += velocityX * deltaTime;
            target.Y += velocityY * deltaTime;
        }

        /// <summary>Bounces off the sides and bottom; the top depends on <see cref="EvilBubbleState.TopEdge"/>. True when it left through the top.</summary>
        bool Escaped(Target target, EvilBubbleState evil)
        {
            float r = target.CurrentRadius;
            float cos = (float)Math.Cos(evil.Heading), sin = (float)Math.Sin(evil.Heading);

            if (target.X < r) { target.X = r; if (cos < 0f) evil.Heading = (float)Math.PI - evil.Heading; }
            else if (target.X > Width - r) { target.X = Math.Max(r, Width - r); if (cos > 0f) evil.Heading = (float)Math.PI - evil.Heading; }

            if (target.Y < r) { target.Y = r; if (sin < 0f) evil.Heading = -evil.Heading; }

            switch (evil.TopEdge)
            {
                case TopEdgeRule.Escape:
                    return target.Y - r > Height;
                case TopEdgeRule.Bounce:
                    if (target.Y > Height - r) { target.Y = Math.Max(r, Height - r); if (sin > 0f) evil.Heading = -evil.Heading; }
                    return false;
                default: // Stop
                    if (target.Y > Height - r) target.Y = Math.Max(r, Height - r);
                    return false;
            }
        }

        void Escape(Target target)
        {
            target.IsRemoved = true;
            _removalsPending = true;
            Publish(GameEventKind.EvilEscaped, target);
            if (target == _bossTarget) EndBossFight(false);
            foreach (var behavior in target.Evil.OnEscape)
            {
                behavior.OnEscape(this, target);
                if (IsGameOver) return;
            }
        }

        void Announce(EvilBubbleDefinition definition)
        {
            _announced.Add(definition);
            _announceTimers.Add(definition.AnnounceSeconds);
            Publish(GameEventKind.EvilAnnounced, tag: definition.Id);
        }

        void UpdateAnnouncements(float deltaTime)
        {
            for (int i = _announced.Count - 1; i >= 0; i--)
            {
                _announceTimers[i] -= deltaTime;
                if (_announceTimers[i] > 0f) continue;

                var definition = _announced[i];
                _announced.RemoveAt(i);
                _announceTimers.RemoveAt(i);
                SpawnEvilInZone(definition);
            }
        }

        Target SpawnEvilInZone(EvilBubbleDefinition definition)
        {
            var settings = Config.Evil;
            float r = Config.TargetRadius * definition.Size;
            float x = RandomRange(r, Width - r);
            float y;
            switch (definition.Zone)
            {
                case SpawnZone.Bottom:
                    y = RandomRange(r, Math.Max(r, Height * settings.BottomZoneTop));
                    break;
                case SpawnZone.Middle:
                    y = RandomRange(Math.Max(r, Height * settings.MiddleZoneBottom), Math.Min(Height - r, Height * settings.MiddleZoneTop));
                    break;
                default:
                    y = RandomRange(r, Height - r);
                    break;
            }

            return CreateEvil(definition, x, y);
        }

        Target CreateEvil(EvilBubbleDefinition definition, float x, float y)
        {
            float r = Config.TargetRadius * definition.Size;
            var target = new Target(
                _nextId++,
                Math.Min(Math.Max(x, r), Math.Max(r, Width - r)),
                Math.Min(Math.Max(y, r), Math.Max(r, Height - r)),
                r,
                definition.Lifetime,
                1f) // evil bubbles keep their size
            {
                HitPoints = definition.HitPoints,
            };

            var behaviors = _evilRegistry.CreateBehaviors(definition);
            target.Evil = new EvilBubbleState(definition, behaviors);
            foreach (var behavior in behaviors) behavior.Init(this, target);

            _targets.Add(target);
            TargetSpawned?.Invoke(target);
            Publish(GameEventKind.TargetSpawned, target, tag: definition.Id);
            return target;
        }

        // ---- Drops ----------------------------------------------------------------------------------------------

        /// <summary>Starts a drop of this kind now (its warning first), ignoring its rule. For debugging and tests.</summary>
        public void ForceDrop(string kindId)
        {
            if (IsGameOver) return;
            var definition = _dropRegistry.Get(kindId);
            StartDrop(_dropRegistry.IndexOf(definition));
        }

        void UpdateDrops(float deltaTime, float targetDelta)
        {
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                var drop = _drops[i];
                if (drop.State == DropState.Warning)
                {
                    drop.WarningLeft -= deltaTime;
                    if (drop.WarningLeft > 0f) continue;
                    drop.WarningLeft = 0f;
                    drop.State = DropState.Falling;
                    Publish(GameEventKind.DropSpawned, tag: drop.Definition.Id, drop: drop);
                    continue;
                }

                drop.Y -= drop.Definition.FallSpeed * Height * targetDelta;
                if (drop.Y >= -drop.Radius) continue;

                _drops.RemoveAt(i);
                Publish(GameEventKind.DropMissed, tag: drop.Definition.Id, drop: drop);
            }

            if (!Config.Drops.Enabled) return;
            for (int k = 0; k < _dropRules.Length; k++)
            {
                // The rule keeps its pace even while a drop of its kind is on screen; a due drop then waits for it
                // (at most one per kind), so the average spacing stays what the rule says.
                if (_dropRules[k].Update(this, deltaTime)) _dropDue[k] = true;
                if (!_dropDue[k] || HasDropOfKind(k)) continue;
                _dropDue[k] = false;
                StartDrop(k);
            }
        }

        bool HasDropOfKind(int kind)
        {
            for (int i = 0; i < _drops.Count; i++)
                if (_drops[i].KindIndex == kind) return true;
            return false;
        }

        void StartDrop(int kind)
        {
            var definition = _dropRegistry.Definitions[kind];
            var settings = Config.Drops;
            float r = Config.TargetRadius * definition.Size;
            float hitRadius = Math.Max(r * settings.HitRadiusFactor, Config.TargetRadius * settings.MinHitRadiusFraction);
            float x = Width <= 2f * r ? Width * 0.5f : r + (Width - 2f * r) * _dropRandom.NextFloat();
            var drop = new Drop(_nextDropId++, definition, kind, x, Math.Max(r, Height - r), r, hitRadius)
            {
                State = DropState.Warning,
                WarningLeft = definition.WarningSeconds,
            };

            _drops.Add(drop);
            Publish(GameEventKind.DropIncoming, tag: definition.Id, drop: drop);
            if (definition.WarningSeconds > 0f) return;

            drop.State = DropState.Falling;
            Publish(GameEventKind.DropSpawned, tag: definition.Id, drop: drop);
        }

        void CollectDrop(int index)
        {
            var drop = _drops[index];
            _drops.RemoveAt(index);
            Publish(GameEventKind.DropCollected, tag: drop.Definition.Id, drop: drop);
            _dropEffects[drop.KindIndex].Apply(this, drop);
        }

        // ---- Boss sequence --------------------------------------------------------------------------------------

        void QueueBoss(EvilBubbleDefinition boss)
        {
            _boss = boss;
            RememberBoss(boss);
            BossPhase = BossPhase.Clearing;
            Publish(GameEventKind.BossQueued, tag: boss.Id);
        }

        void RememberBoss(EvilBubbleDefinition boss)
        {
            _bossesMet.Add(boss.Id);
            _lastBossId = boss.Id;
        }

        void StartBossWarning()
        {
            BossPhase = BossPhase.Warning;
            _bossWarningLeft = Config.Evil.BossWarningSeconds;
            Publish(GameEventKind.BossIncoming, tag: _boss.Id);
        }

        void UpdateBoss(float deltaTime)
        {
            switch (BossPhase)
            {
                case BossPhase.None:
                    if (_bossCooldownLeft > 0f) _bossCooldownLeft = Math.Max(0f, _bossCooldownLeft - deltaTime);
                    break;
                case BossPhase.Clearing:
                    if (_targets.Count == 0 && _announced.Count == 0) StartBossWarning();
                    break;
                case BossPhase.Warning:
                    _bossWarningLeft -= deltaTime;
                    if (_bossWarningLeft > 0f) break;
                    BossPhase = BossPhase.Fight;
                    _bossTarget = SpawnEvilInZone(_boss);
                    break;
            }
        }

        void EndBossFight(bool popped)
        {
            var boss = _bossTarget;
            string id = _boss.Id;
            _bossTarget = null;
            _boss = null;
            BossPhase = BossPhase.None;
            _bossCooldownLeft = Config.Evil.BossCooldownSeconds;
            _spawnTimer = CurrentSpawnInterval;
            Publish(GameEventKind.BossEnded, boss, popped ? 1 : 0, tag: id);
        }

        void ResetBoss()
        {
            _boss = null;
            _bossTarget = null;
            _bossWarningLeft = 0f;
            _bossCooldownLeft = 0f;
            BossPhase = BossPhase.None;
        }

        void CountPop()
        {
            PopsThisRun++;
            while (PopsThisRun >= PopsForLevel(Level + 1))
            {
                Level++;
                LevelUp?.Invoke(Level);
                Publish(GameEventKind.LevelUp);
            }
        }

        void ProcessPopQueue()
        {
            while (_popQueue.Count > 0 && !IsGameOver)
            {
                var target = _popQueue.Dequeue();
                foreach (var behavior in target.Evil.OnPop)
                {
                    behavior.OnPop(this, target);
                    if (IsGameOver) return;
                }
            }
        }

        void FlushRemovals()
        {
            if (!_removalsPending) return;
            _removalsPending = false;
            _targets.RemoveAll(_isRemoved);
        }

        void PopTarget(Target target, bool awardPoints)
        {
            if (target.IsRemoved || IsGameOver) return;
            target.IsRemoved = true;
            _removalsPending = true;

            int points = awardPoints ? (target.IsEvil ? target.Evil.Definition.Points : Config.PointsPerPop) : 0;
            Score += points;
            TargetPopped?.Invoke(target);
            Publish(GameEventKind.TargetPopped, target, points);
            CountPop();
            if (target == _bossTarget) EndBossFight(true);

            if (target.IsEvil && target.Evil.OnPop.Length > 0) _popQueue.Enqueue(target);
        }

        // ---- IDropContext (what drop rules and effects may do) ----------------------------------------------------

        IRandom IDropContext.Random => _dropRandom;

        void IDropContext.GainLife(int count)
        {
            for (int i = 0; i < count && !IsGameOver && Lives < Config.MaxLives; i++)
            {
                Lives++;
                Publish(GameEventKind.LifeGained, value: Lives);
            }
        }

        // ---- IEvilContext (what evil behaviors may do) ----------------------------------------------------------

        IRandom IEvilContext.Random => _random;
        float IEvilContext.SpeedUnit => Height * Config.Evil.SpeedUnitFraction;
        bool IEvilContext.HasLastTap => _hasLastTap;
        float IEvilContext.LastTapX => _lastTapX;
        float IEvilContext.LastTapY => _lastTapY;

        /// <summary>Last tap position (play-area units), if any this run; evil eyes and Lucifer react to it.</summary>
        public bool HasLastTap => _hasLastTap;
        public float LastTapX => _lastTapX;
        public float LastTapY => _lastTapY;

        void IEvilContext.AddScore(int delta, Target source)
        {
            int before = Score;
            Score = Math.Max(0, Score + delta);
            if (Score != before) Publish(GameEventKind.ScoreChanged, source, Score - before);
        }

        void IEvilContext.LoseLife(Target source)
        {
            if (IsGameOver) return;
            Lives--;
            Publish(GameEventKind.LifeLost, source, Lives);
            if (Lives <= 0) EndGame();
        }

        void IEvilContext.PopTarget(Target target, bool awardPoints) => PopTarget(target, awardPoints);

        void IEvilContext.DestroyTarget(Target target)
        {
            if (target.IsRemoved || IsGameOver) return;
            target.IsRemoved = true;
            _removalsPending = true;
            Publish(GameEventKind.TargetDestroyed, target);
            if (target == _bossTarget) EndBossFight(false);
        }

        Target IEvilContext.SpawnEvil(string typeId, float x, float y) =>
            IsGameOver ? null : CreateEvil(_evilRegistry.Get(typeId), x, y);

        Target IEvilContext.ConvertToEvil(Target target, string typeId)
        {
            ((IEvilContext)this).DestroyTarget(target);
            return ((IEvilContext)this).SpawnEvil(typeId, target.X, target.Y);
        }

        void IEvilContext.SetTargetTimeScale(float scale, float seconds)
        {
            TargetTimeScale = Math.Max(0f, scale);
            _timeScaleLeft = seconds;
            if (seconds <= 0f) TargetTimeScale = 1f;
        }

        void IEvilContext.Cue(EvilCue cue, Target source) => Publish(GameEventKind.EvilCue, source, cue: cue);
    }
}
