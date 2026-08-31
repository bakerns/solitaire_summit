using System.Collections;
using System.IO;
using NUnit.Framework;
using SolitaireSummit.UnityView.Prototype;
using UnityEngine;
using UnityEngine.TestTools;

namespace SolitaireSummit.Tests.PlayMode
{
    public sealed class VisualQaCaptureTests
    {
        private const int CaptureWidth = 430;
        private const int CaptureHeight = 932;
        private SoliverePrototypeController _controller;
        private string _captureDirectory;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (var controller in Object.FindObjectsByType<SoliverePrototypeController>(FindObjectsInactive.Include))
            {
                Object.Destroy(controller.gameObject);
            }

            var root = new GameObject("Visual QA Prototype Root");
            _controller = root.AddComponent<SoliverePrototypeController>();

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            _captureDirectory = Path.Combine(projectRoot, "Docs", "VisualQA");
            Directory.CreateDirectory(_captureDirectory);
            foreach (var file in Directory.GetFiles(_captureDirectory, "prototype-*.png"))
            {
                File.Delete(file);
            }

            Screen.SetResolution(CaptureWidth, CaptureHeight, false);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_controller != null)
            {
                Object.Destroy(_controller.gameObject);
            }

            yield return null;
        }

        [Explicit("Manual visual QA capture. Run by name when screenshots are needed.")]
        [UnityTest]
        public IEnumerator CapturesCorePrototypeScreens()
        {
            yield return Capture("01-home");

            Click("Home Level Button");
            Click("Home Play Button");
            yield return new WaitForSeconds(0.85f);
            yield return Capture("02-gameplay");

            Click("Settings Button");
            yield return new WaitForSeconds(0.25f);
            yield return Capture("03-settings");

            Click("Settings Close Button");
            yield return null;
            Click("End Button");
            yield return new WaitForSeconds(0.15f);
            yield return Capture("04-end-confirm");

            Click("End Yes Button");
            yield return new WaitUntil(() =>
            {
                foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                {
                    if (transform.name == "Clear Celebration Skip")
                    {
                        var collider = transform.GetComponent<BoxCollider2D>();
                        return collider != null && collider.enabled;
                    }
                }

                return false;
            });
            Click("Clear Celebration Skip");
            yield return new WaitForSeconds(1.2f);
            yield return Capture("05-results");
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();

            var camera = Camera.main;
            Assert.IsNotNull(camera, "Visual QA capture needs a MainCamera.");

            var path = Path.Combine(_captureDirectory, "prototype-" + name + ".png");
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var texture = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGBA32, false);
            var renderTexture = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32);

            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                texture.ReadPixels(new Rect(0, 0, CaptureWidth, CaptureHeight), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                Object.Destroy(texture);
                renderTexture.Release();
                Object.Destroy(renderTexture);
            }
        }

        private static void Click(string objectName)
        {
            var target = FindTransform(objectName).GetComponent<PrototypeClickTarget>();
            Assert.IsNotNull(target, objectName + " needs a PrototypeClickTarget.");
            target.InvokeClick();
        }

        private static Transform FindTransform(string objectName)
        {
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (transform.name == objectName)
                {
                    return transform;
                }
            }

            Assert.Fail("Could not find transform named " + objectName + ".");
            return null;
        }
    }
}
