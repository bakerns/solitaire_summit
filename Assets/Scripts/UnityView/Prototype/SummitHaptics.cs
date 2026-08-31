using System.Runtime.InteropServices;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public enum SummitHapticKind
    {
        Light,
        Medium,
        Heavy,
        Warning,
        Success
    }

    public static class SummitHaptics
    {
        public static void Play(SummitHapticKind kind, bool enabled)
        {
            if (!enabled)
            {
                return;
            }

#if UNITY_IOS && !UNITY_EDITOR
            switch (kind)
            {
                case SummitHapticKind.Light:
                    SummitHaptics_Impact(0);
                    break;
                case SummitHapticKind.Medium:
                    SummitHaptics_Impact(1);
                    break;
                case SummitHapticKind.Heavy:
                    SummitHaptics_Impact(2);
                    break;
                case SummitHapticKind.Warning:
                    SummitHaptics_Notification(2);
                    break;
                case SummitHapticKind.Success:
                    SummitHaptics_Notification(0);
                    break;
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            VibrateAndroid(DurationMs(kind));
#endif
        }

        private static int DurationMs(SummitHapticKind kind)
        {
            switch (kind)
            {
                case SummitHapticKind.Light:
                    return 12;
                case SummitHapticKind.Medium:
                    return 18;
                case SummitHapticKind.Heavy:
                    return 28;
                case SummitHapticKind.Success:
                    return 24;
                default:
                    return 16;
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void VibrateAndroid(int milliseconds)
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    vibrator.Call("vibrate", (long)milliseconds);
                }
            }
            catch (System.Exception)
            {
            }
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void SummitHaptics_Impact(int style);

        [DllImport("__Internal")]
        private static extern void SummitHaptics_Notification(int type);
#endif
    }
}
