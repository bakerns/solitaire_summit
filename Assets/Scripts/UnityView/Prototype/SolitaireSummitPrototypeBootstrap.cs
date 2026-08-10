using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class SolitaireSummitPrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreatePrototypeIfNeeded()
        {
            if (Object.FindAnyObjectByType<SolitaireSummitPrototypeController>() != null)
            {
                return;
            }

            var root = new GameObject("SolitaireSummit Prototype");
            root.AddComponent<SolitaireSummitPrototypeController>();
        }
    }
}
