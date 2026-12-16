#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

namespace Game.Runtime.Platform
{
    /// <summary>Short vibrations through android.os.Vibrator via JNI (no Java plugin needed).</summary>
    public sealed class AndroidHaptics : IHaptics
    {
        const int DefaultAmplitude = -1; // VibrationEffect.DEFAULT_AMPLITUDE

        readonly AndroidJavaObject _vibrator;
        readonly bool _supportsEffects;

        public AndroidHaptics()
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    _supportsEffects = version.GetStatic<int>("SDK_INT") >= 26;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Haptics] Vibrator unavailable: {e.Message}");
            }
        }

        public void Light() => Vibrate(15);
        public void Heavy() => Vibrate(60);

        void Vibrate(long milliseconds)
        {
            if (_vibrator == null)
            {
                // Also makes Unity add the VIBRATE permission to the Android manifest automatically.
                Handheld.Vibrate();
                return;
            }

            try
            {
                if (_supportsEffects)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, DefaultAmplitude))
                    {
                        _vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", milliseconds);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Haptics] Vibrate failed: {e.Message}");
            }
        }
    }
}
#endif
