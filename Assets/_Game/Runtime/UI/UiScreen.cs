using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>A full-safe-area panel that can be shown, hidden and locked against input.</summary>
    public abstract class UiScreen
    {
        readonly CanvasGroup _group;

        protected UiScreen(Transform parent, string name)
        {
            Root = UiFactory.CreateRect(parent, name, Vector2.zero, Vector2.one);
            _group = Root.gameObject.AddComponent<CanvasGroup>();
            Hide();
        }

        protected RectTransform Root { get; }

        public bool IsVisible => Root.gameObject.activeSelf;

        public bool Interactable
        {
            get => _group.interactable;
            set => _group.interactable = value;
        }

        public void Hide() => Root.gameObject.SetActive(false);

        protected void ShowRoot()
        {
            Interactable = true;
            Root.gameObject.SetActive(true);
        }
    }
}
