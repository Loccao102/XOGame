using UnityEngine;
using XOPlayable.Ads;

namespace XOPlayable.Mobile
{
    /// <summary>
    /// Native mobile runtime bootstrap executed before scene load on Android and iOS.
    /// Configures 60 FPS frame pacing, phone-portrait / tablet-autorotate orientation rules, and native haptics.
    /// </summary>
    public static class XOMobileBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeMobileRuntime()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            ConfigureSmartOrientation();
            XOMobileServices.Haptics = new XOMobileNativeHaptics();
#if XO_ADMOB
            XOAdMobService.Create();
#endif
#endif
        }

        private static void ConfigureSmartOrientation()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;

            if (IsTabletDevice())
            {
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
            else
            {
                Screen.autorotateToLandscapeLeft = false;
                Screen.autorotateToLandscapeRight = false;
                Screen.orientation = ScreenOrientation.Portrait;
            }
        }

        private static bool IsTabletDevice()
        {
            string model = SystemInfo.deviceModel;
            if (!string.IsNullOrEmpty(model) && model.StartsWith("iPad", System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            float dpi = Screen.dpi;
            if (dpi <= 0f) return false;

            float widthInches = Screen.width / dpi;
            float heightInches = Screen.height / dpi;
            float shortEdgeInches = Mathf.Min(widthInches, heightInches);
            float diagonalInches = Mathf.Sqrt(widthInches * widthInches + heightInches * heightInches);
            return shortEdgeInches >= 5.5f || diagonalInches >= 7.2f;
        }
    }
}
