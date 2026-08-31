using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class SoliverePrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreatePrototypeIfNeeded()
        {
            if (Object.FindAnyObjectByType<SoliverePrototypeController>() != null)
            {
                return;
            }

            var root = new GameObject("Solivere Prototype");
            root.AddComponent<SoliverePrototypeController>();
        }
    }
}
