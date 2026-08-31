using System;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class SummitPlatformAuthHost : MonoBehaviour
    {
        public const string ObjectName = "SummitPlatformAuth";

        public static SummitPlatformAuthHost Ensure()
        {
            var existing = FindAnyObjectByType<SummitPlatformAuthHost>();
            if (existing != null)
            {
                return existing;
            }

            var root = new GameObject(ObjectName);
            DontDestroyOnLoad(root);
            return root.AddComponent<SummitPlatformAuthHost>();
        }

        public Action<string> TokenHandler;
        public Action<string> ErrorHandler;

        public void OnAppleIdToken(string token)
        {
            TokenHandler?.Invoke(token ?? "");
        }

        public void OnAppleError(string error)
        {
            ErrorHandler?.Invoke(string.IsNullOrEmpty(error) ? "canceled" : error);
        }
    }

    public static class SummitPlatformAuth
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void SummitAppleAuth_SignIn();
#endif

        public static void SignInWithApple(Action<string> onToken, Action<string> onError)
        {
#if UNITY_IOS && !UNITY_EDITOR
            var host = SummitPlatformAuthHost.Ensure();
            host.TokenHandler = onToken;
            host.ErrorHandler = onError;
            SummitAppleAuth_SignIn();
#else
            onError?.Invoke("Sign in with Apple is available on iPhone.");
#endif
        }

        public static void SignInWithGoogle(Action<string> onToken, Action<string> onError)
        {
            _ = onToken;
            onError?.Invoke("Google Sign-In needs Google’s SDK.");
        }
    }
}
