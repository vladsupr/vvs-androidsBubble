namespace Game.Runtime.Platform
{
    /// <summary>
    /// Example of the platform-abstraction pattern: game code depends on this interface only,
    /// and <see cref="HapticsFactory"/> picks the native implementation at compile time.
    /// </summary>
    public interface IHaptics
    {
        void Light();
        void Heavy();
    }

    public sealed class NullHaptics : IHaptics
    {
        public void Light() { }
        public void Heavy() { }
    }

    public static class HapticsFactory
    {
        public static IHaptics Create()
        {
#if UNITY_EDITOR
            return new NullHaptics();
#elif UNITY_ANDROID
            return new AndroidHaptics();
#elif UNITY_IOS
            return new IosHaptics();
#else
            return new NullHaptics();
#endif
        }
    }
}
