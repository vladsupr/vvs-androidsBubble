using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// Remaining lives as a row of slowly swaying hearts. When a life is lost its heart pulses, cracks in two, and
    /// the halves tumble apart with a few shards and fade away. Driven with scaled time, so it freezes while paused.
    /// Slots are created once (when more lives than ever before are shown); nothing is allocated per frame.
    /// </summary>
    public sealed class LivesHearts
    {
        const float HeartSize = 60f;
        const float Spacing = 72f;
        const float SwayDegrees = 10f;
        const float SwayPeriod = 2.6f;    // seconds per full side-to-side swing
        const float SwayPhaseStep = 0.9f; // radians between neighbours, so they don't move in lockstep
        const float CrackTime = 0.14f;    // pulse and flash before the heart splits
        const float FallTime = 0.8f;      // halves tumble and fade
        const float Gravity = 900f;       // reference pixels / s²
        const int ShardsPerHeart = 5;
        const float ShardSize = 12f;

        static readonly Color HeartColor = new Color(1f, 0.25f, 0.33f);
        static readonly Color FlashColor = new Color(1f, 0.88f, 0.9f);

        sealed class Slot
        {
            public RectTransform Root;
            public Image Whole, Left, Right;
            public readonly Image[] Shards = new Image[ShardsPerHeart];
            public readonly Vector2[] ShardVelocity = new Vector2[ShardsPerHeart];
            public bool Alive;
            public float BreakAge = -1f; // >= 0 while the break animation runs
            public float SplitAngle;
        }

        readonly RectTransform _container;
        readonly List<Slot> _slots = new List<Slot>();
        readonly Sprite _heart, _leftHalf, _rightHalf, _dot, _glow;
        int _shown = -1;
        float _time;

        public LivesHearts(RectTransform container)
        {
            _container = container;
            _heart = ProceduralSprites.CreateHeart();
            _leftHalf = ProceduralSprites.CreateHeart(side: -1);
            _rightHalf = ProceduralSprites.CreateHeart(side: 1);
            _dot = ProceduralSprites.CreateCircle(32);
            _glow = ProceduralSprites.CreateGlow(32);
        }

        /// <summary>Shows <paramref name="lives"/> hearts. Fewer than before breaks the lost ones; more (a new run) resets the row.</summary>
        public void Set(int lives)
        {
            lives = Mathf.Max(0, lives);
            if (lives == _shown) return;

            if (_shown < 0 || lives > _shown)
            {
                EnsureSlots(lives);
                for (int i = 0; i < _slots.Count; i++) ResetSlot(_slots[i], i < lives);
            }
            else
            {
                for (int i = lives; i < _shown && i < _slots.Count; i++) StartBreak(_slots[i]);
            }

            _shown = lives;
        }

        public void Update(float dt)
        {
            _time += dt;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.Alive || slot.BreakAge >= 0f)
                    slot.Whole.rectTransform.localRotation = Quaternion.Euler(0f, 0f, SwayAngle(i));
                if (slot.BreakAge >= 0f) AnimateBreak(slot, dt);
            }
        }

        float SwayAngle(int index) =>
            SwayDegrees * Mathf.Sin(_time * (2f * Mathf.PI / SwayPeriod) + index * SwayPhaseStep);

        void EnsureSlots(int count)
        {
            if (_slots.Count >= count) return;
            while (_slots.Count < count) _slots.Add(CreateSlot(_slots.Count));

            for (int i = 0; i < _slots.Count; i++)
                _slots[i].Root.anchoredPosition = new Vector2((i - (_slots.Count - 1) * 0.5f) * Spacing, 0f);
        }

        Slot CreateSlot(int index)
        {
            var slot = new Slot { Root = UiFactory.CreateRect(_container, "Heart " + index, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f)) };
            slot.Root.sizeDelta = new Vector2(HeartSize, HeartSize);

            slot.Whole = CreateImage(slot.Root, "Whole", _heart, HeartSize, HeartColor);
            var shadow = slot.Whole.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(3f, -3f);
            var shine = CreateImage(slot.Whole.rectTransform, "Shine", _glow, HeartSize * 0.32f, new Color(1f, 1f, 1f, 0.6f));
            shine.rectTransform.anchoredPosition = new Vector2(-HeartSize * 0.22f, HeartSize * 0.18f);

            slot.Left = CreateImage(slot.Root, "Left Half", _leftHalf, HeartSize, HeartColor);
            slot.Right = CreateImage(slot.Root, "Right Half", _rightHalf, HeartSize, HeartColor);
            for (int i = 0; i < ShardsPerHeart; i++)
                slot.Shards[i] = CreateImage(slot.Root, "Shard", _dot, ShardSize, HeartColor);
            return slot;
        }

        static Image CreateImage(RectTransform parent, string name, Sprite sprite, float size, Color color)
        {
            var rect = UiFactory.CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rect.sizeDelta = new Vector2(size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void ResetSlot(Slot slot, bool alive)
        {
            slot.Alive = alive;
            slot.BreakAge = -1f;
            slot.Whole.enabled = alive;
            slot.Whole.color = HeartColor;
            slot.Whole.rectTransform.localScale = Vector3.one;
            slot.Whole.rectTransform.anchoredPosition = Vector2.zero;
            SetPiecesVisible(slot, false);
        }

        static void SetPiecesVisible(Slot slot, bool visible)
        {
            slot.Left.enabled = visible;
            slot.Right.enabled = visible;
            for (int i = 0; i < ShardsPerHeart; i++) slot.Shards[i].enabled = visible;
        }

        static void StartBreak(Slot slot)
        {
            if (!slot.Alive) return;
            slot.Alive = false;
            slot.BreakAge = 0f;
        }

        void AnimateBreak(Slot slot, float dt)
        {
            slot.BreakAge += dt;
            float age = slot.BreakAge;
            var whole = slot.Whole.rectTransform;

            // 1. Pulse, flash pale and tremble: the heart is about to give.
            if (age < CrackTime)
            {
                float k = age / CrackTime;
                whole.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(k * Mathf.PI));
                whole.anchoredPosition = new Vector2(Mathf.Sin(age * 140f) * 4f, 0f);
                slot.Whole.color = Color.Lerp(HeartColor, FlashColor, k);
                return;
            }

            // 2. Crack: swap the whole heart for its two halves and a few shards.
            if (slot.Whole.enabled)
            {
                slot.SplitAngle = whole.localEulerAngles.z;
                slot.Whole.enabled = false;
                SetPiecesVisible(slot, true);
                for (int i = 0; i < ShardsPerHeart; i++)
                    slot.ShardVelocity[i] = Random.insideUnitCircle.normalized * Random.Range(120f, 260f) + new Vector2(0f, 120f);
            }

            // 3. The halves fall apart, spinning outwards, and fade away.
            float t = age - CrackTime;
            if (t >= FallTime)
            {
                slot.BreakAge = -1f;
                SetPiecesVisible(slot, false);
                return;
            }

            float fall = 140f * t - 0.5f * Gravity * t * t;
            float spread = 6f + 110f * t;
            float spin = 170f * t;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, (t - FallTime * 0.35f) / (FallTime * 0.65f));
            var color = new Color(HeartColor.r, HeartColor.g, HeartColor.b, fade);

            PlacePiece(slot.Left, new Vector2(-spread, fall), slot.SplitAngle + spin, color);
            PlacePiece(slot.Right, new Vector2(spread, fall), slot.SplitAngle - spin, color);

            float shardFade = Mathf.Clamp01(1f - t / (FallTime * 0.6f));
            var shardColor = new Color(HeartColor.r, HeartColor.g, HeartColor.b, shardFade);
            for (int i = 0; i < ShardsPerHeart; i++)
            {
                var v = slot.ShardVelocity[i];
                PlacePiece(slot.Shards[i], new Vector2(v.x * t, v.y * t - 0.5f * Gravity * t * t), 0f, shardColor);
                slot.Shards[i].rectTransform.localScale = Vector3.one * (0.4f + 0.6f * shardFade);
            }
        }

        static void PlacePiece(Image piece, Vector2 position, float angle, Color color)
        {
            var rect = piece.rectTransform;
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            piece.color = color;
        }
    }
}
