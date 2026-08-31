using SolitaireSummit.Core;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public static class EconomyCatalogBootstrap
    {
        public const string ResourcePath = "Solivere/data/economy_catalog";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || !EconomyCatalog.TryParse(asset.text, out var catalog))
            {
                EconomyCatalog.SetActive(EconomyCatalog.CreateDefault());
                return;
            }

            EconomyCatalog.SetActive(catalog);
        }
    }
}
