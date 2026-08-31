using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class TutorialCatalogBootstrap
    {
        public const string ResourcePath = "Solivere/data/tutorial_script";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || !TutorialScript.TryParse(asset.text, out var script))
            {
                TutorialScript.SetActive(TutorialScript.CreateDefault());
                return;
            }

            TutorialScript.SetActive(script);
        }
    }
}
