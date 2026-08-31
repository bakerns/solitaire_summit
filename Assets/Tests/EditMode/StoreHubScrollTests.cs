using NUnit.Framework;
using SolitaireSummit.UnityView.Prototype;
using UnityEngine;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class StoreHubScrollTests
    {
        [Test]
        public void ClampsContentToTheViewportAndIgnoresTinyDrags()
        {
            var root = new GameObject("Store Scroll");
            var content = new GameObject("Store Content").transform;
            content.SetParent(root.transform, false);
            var scroll = root.AddComponent<StoreHubScroll>();
            scroll.Configure(content, viewportHeight: 10f, contentHeight: 18f);
            scroll.ResetToTop();

            Assert.AreEqual(0f, content.localPosition.y, 0.001f);
            Assert.AreEqual(8f, scroll.MaxOffset, 0.001f);

            scroll.Begin(Vector3.zero);
            scroll.Move(new Vector3(0f, PrototypeVisualMetrics.StoreDragSlop * 0.5f, 0f));
            Assert.AreEqual(0f, content.localPosition.y, 0.001f);
            Assert.IsFalse(scroll.End());

            scroll.Begin(Vector3.zero);
            scroll.Move(new Vector3(0f, 20f, 0f));
            Assert.AreEqual(8f, content.localPosition.y, 0.01f);
            Assert.IsTrue(scroll.End());

            Object.DestroyImmediate(root);
        }
    }
}
