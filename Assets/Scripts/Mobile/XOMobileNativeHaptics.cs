using System.Runtime.InteropServices;
using UnityEngine;
using XOPlayable.Ads;

namespace XOPlayable.Mobile
{
    /// <summary>
    /// Lightweight native tactile feedback for Android (VibrationEffect API 26+) and iOS (UIImpactFeedbackGenerator).
    /// Replaces Unity's heavy default 400ms Handheld.Vibrate() pulse with crisp short taps.
    /// </summary>
    public sealed class XOMobileNativeHaptics : IXOHapticsProvider
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void XONative_TriggerImpact(int style);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private bool _androidInitialized;
        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _vibrationEffectClass;
        private int _androidSdkInt;
#endif

        public void TriggerImpact(int durationMs)
        {
            int clampedMs = Mathf.Clamp(durationMs, 8, 80);

#if UNITY_IOS && !UNITY_EDITOR
            try
            {
                int style = clampedMs <= 22 ? 0 : (clampedMs <= 35 ? 1 : 2);
                XONative_TriggerImpact(style);
            }
            catch
            {
                // Ignore on simulators or restricted audio/haptic sessions.
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            TriggerAndroidHaptic(clampedMs);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void TriggerAndroidHaptic(int durationMs)
        {
            try
            {
                EnsureAndroidVibrator();
                if (_vibrator == null) return;

                if (_androidSdkInt >= 26 && _vibrationEffectClass != null)
                {
                    int amplitude = durationMs <= 22 ? 70 : (durationMs <= 35 ? 130 : 200);
                    using (AndroidJavaObject effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)durationMs, amplitude))
                    {
                        if (effect != null) _vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", (long)durationMs);
                }
            }
            catch
            {
                // Ignore if device lacks vibrator hardware or permission was stripped.
            }
        }

        private void EnsureAndroidVibrator()
        {
            if (_androidInitialized) return;
            _androidInitialized = true;

            using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                _androidSdkInt = version.GetStatic<int>("SDK_INT");
            }

            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (activity != null)
                {
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }

            if (_androidSdkInt >= 26)
            {
                _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
        }
#endif
    }
}
