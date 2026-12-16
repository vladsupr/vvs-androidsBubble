#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace Game.Runtime.Platform
{
    /// <summary>Taptic Engine feedback via the native bridge in Assets/Plugins/iOS/GameHaptics.mm.</summary>
    public sealed class IosHaptics : IHaptics
    {
        [DllImport("__Internal")]
        static extern void GameHaptics_Impact(int style);

        public void Light() => GameHaptics_Impact(0); // UIImpactFeedbackStyleLight
        public void Heavy() => GameHaptics_Impact(2); // UIImpactFeedbackStyleHeavy
    }
}
#endif
