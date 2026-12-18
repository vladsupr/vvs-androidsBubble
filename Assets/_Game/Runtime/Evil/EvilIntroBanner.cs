using System.Collections.Generic;
using Game.Runtime.Accolades;
using Game.Runtime.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.Evil
{
    /// <summary>
    /// Evil overlays on the UI canvas, none of which block taps:
    /// the one-time intro banner (name and hint of a new evil type, ~2.5 s, queued if several arrive at once),
    /// the warning text while an evil type is announced, the big "BOSS" warning (with the boss's name) before a boss
    /// appears, and a coloured full-screen flash.
    /// Uses scaled time, so everything freezes on the pause screen.
    /// </summary>
    public sealed class EvilIntroBanner
    {
        const float IntroDuration = 2.5f;
        const float IntroFade = 0.25f;
        const int WarningFontSize = 64;
        const int BossFontSize = 170;
        const string BossText = "BOSS";

        readonly struct Intro
        {
            public readonly string Name, Hint;
            public readonly Color Color;
            public Intro(string name, string hint, Color color) { Name = name; Hint = hint; Color = color; }
        }

        readonly RectTransform _intro;
        readonly CanvasGroup _introGroup;
        readonly Text _introName;
        readonly Text _introHint;
        readonly Text _warning;
        readonly TextFx _warningFx;
        readonly Text _bossName;
        readonly Image _flash;
        readonly Queue<Intro> _queue = new Queue<Intro>();

        float _introLeft;
        float _warningLeft;
        float _warningTotal;
        float _flashLeft;
        float _flashTotal;
        Color _flashColor;
        Color _bossNameColor;

        public EvilIntroBanner(RectTransform layer)
        {
            // Flash first, so the texts draw over it.
            _flash = new GameObject("Evil Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _flash.rectTransform.SetParent(layer, false);
            UiFactory.Stretch(_flash.rectTransform, Vector2.zero, Vector2.one);
            _flash.raycastTarget = false;
            _flash.enabled = false;

            // Intro: a dark strip across the upper play area.
            _intro = UiFactory.CreateRect(layer, "Evil Intro", new Vector2(0.04f, 0.7f), new Vector2(0.96f, 0.8f));
            _introGroup = _intro.gameObject.AddComponent<CanvasGroup>();
            _introGroup.blocksRaycasts = false;
            _introGroup.interactable = false;
            var strip = _intro.gameObject.AddComponent<Image>();
            strip.color = new Color(0.06f, 0f, 0.08f, 0.72f);
            strip.raycastTarget = false;

            _introName = UiFactory.CreateText(_intro, "Name", string.Empty, 72, TextAnchor.MiddleCenter, new Vector2(0f, 0.5f), new Vector2(1f, 1f));
            _introName.fontStyle = FontStyle.Bold;
            _introName.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            _introHint = UiFactory.CreateText(_intro, "Hint", string.Empty, 38, TextAnchor.UpperCenter, new Vector2(0.03f, 0f), new Vector2(0.97f, 0.52f));
            _intro.gameObject.SetActive(false);

            // Warning: big red words in the middle of the screen, with a flame gradient.
            _warning = UiFactory.CreateText(layer, "Evil Warning", string.Empty, WarningFontSize, TextAnchor.MiddleCenter, new Vector2(0.03f, 0.45f), new Vector2(0.97f, 0.6f));
            _warning.fontStyle = FontStyle.Bold;
            _warningFx = _warning.gameObject.AddComponent<TextFx>();
            _warningFx.Top = new Color(1f, 0.55f, 0.15f);
            _warningFx.Bottom = new Color(0.85f, 0.05f, 0.05f);
            _warning.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0f, 0f, 0.9f);
            _warning.gameObject.SetActive(false);

            // Boss name: under the "BOSS" warning, in the boss's colour.
            _bossName = UiFactory.CreateText(layer, "Boss Name", string.Empty, 64, TextAnchor.UpperCenter, new Vector2(0.03f, 0.37f), new Vector2(0.97f, 0.45f));
            _bossName.fontStyle = FontStyle.Bold;
            _bossName.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0f, 0f, 0.9f);
            _bossName.gameObject.SetActive(false);
        }

        /// <summary>Queues the intro banner for a type seen for the first time.</summary>
        public void ShowIntro(string name, string hint, Color color)
        {
            _queue.Enqueue(new Intro(name, hint, color));
            if (_introLeft <= 0f) NextIntro();
        }

        public void ShowWarning(string text, float seconds)
        {
            _bossName.gameObject.SetActive(false);
            _warning.fontSize = WarningFontSize;
            _warning.text = text;
            _warningTotal = _warningLeft = Mathf.Max(0.5f, seconds);
            _warning.gameObject.SetActive(true);
        }

        /// <summary>The big "BOSS" warning with the boss's name under it, for <paramref name="seconds"/>.</summary>
        public void ShowBoss(string name, Color color, float seconds)
        {
            _warning.fontSize = BossFontSize;
            _warning.text = BossText;
            _warningTotal = _warningLeft = Mathf.Max(0.5f, seconds);
            _warning.gameObject.SetActive(true);

            _bossName.text = name;
            _bossNameColor = Color.Lerp(color, Color.white, 0.35f);
            _bossName.color = _bossNameColor;
            _bossName.gameObject.SetActive(true);
        }

        public void Flash(Color color, float seconds)
        {
            _flashColor = color;
            _flashTotal = _flashLeft = seconds;
            _flash.enabled = true;
        }

        public void Clear()
        {
            _queue.Clear();
            _introLeft = _warningLeft = _flashLeft = 0f;
            _intro.gameObject.SetActive(false);
            _warning.gameObject.SetActive(false);
            _bossName.gameObject.SetActive(false);
            _flash.enabled = false;
        }

        public void Update(float deltaTime)
        {
            if (_introLeft > 0f)
            {
                _introLeft -= deltaTime;
                if (_introLeft <= 0f) NextIntro();
                else
                {
                    float shown = IntroDuration - _introLeft;
                    _introGroup.alpha = Mathf.Min(1f, Mathf.Min(shown, _introLeft) / IntroFade);
                    float slide = 1f - Mathf.Clamp01(shown / IntroFade);
                    _intro.localScale = Vector3.one * (1f + 0.15f * slide * slide);
                }
            }

            if (_warningLeft > 0f)
            {
                _warningLeft -= deltaTime;
                if (_warningLeft <= 0f)
                {
                    _warning.gameObject.SetActive(false);
                    _bossName.gameObject.SetActive(false);
                }
                else
                {
                    float shown = _warningTotal - _warningLeft;
                    float alpha = Mathf.Min(1f, Mathf.Min(shown, _warningLeft) / 0.3f);
                    _warning.color = new Color(1f, 1f, 1f, alpha);
                    _warning.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(shown * 9f));
                    if (_bossName.gameObject.activeSelf)
                    {
                        var c = _bossNameColor;
                        c.a *= alpha;
                        _bossName.color = c;
                    }
                }
            }

            if (_flashLeft > 0f)
            {
                _flashLeft -= deltaTime;
                if (_flashLeft <= 0f) _flash.enabled = false;
                else
                {
                    var c = _flashColor;
                    c.a *= _flashLeft / _flashTotal;
                    _flash.color = c;
                }
            }
        }

        void NextIntro()
        {
            if (_queue.Count == 0)
            {
                _introLeft = 0f;
                _intro.gameObject.SetActive(false);
                return;
            }

            var intro = _queue.Dequeue();
            _introName.text = intro.Name;
            _introName.color = Color.Lerp(intro.Color, Color.white, 0.3f);
            _introHint.text = intro.Hint;
            _introLeft = IntroDuration;
            _introGroup.alpha = 0f;
            _intro.gameObject.SetActive(true);
        }
    }
}
