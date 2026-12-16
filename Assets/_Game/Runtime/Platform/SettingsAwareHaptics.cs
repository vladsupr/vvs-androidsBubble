using System;

namespace Game.Runtime.Platform
{
    /// <summary>Decorator that silences any <see cref="IHaptics"/> when the player turned vibration off.</summary>
    public sealed class SettingsAwareHaptics : IHaptics
    {
        readonly IHaptics _inner;
        readonly Func<bool> _isEnabled;

        public SettingsAwareHaptics(IHaptics inner, Func<bool> isEnabled)
        {
            _inner = inner;
            _isEnabled = isEnabled;
        }

        public void Light()
        {
            if (_isEnabled()) _inner.Light();
        }

        public void Heavy()
        {
            if (_isEnabled()) _inner.Heavy();
        }
    }
}
