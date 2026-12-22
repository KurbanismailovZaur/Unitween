using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Unitween.Tests
{
    public sealed class GraphicTests
    {
        [Test]
        public void GlitchAndAlphaUseOnlyTheRootClock()
        {
            var obj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            try
            {
                var image = obj.GetComponent<Image>();
                image.color = new Color(.8f, .9f, .6f, .5f);
                var rect = image.rectTransform;
                rect.anchoredPosition = new Vector2(30, 40);
                var root = Tween.Sequence().Append(image.DoGlitch(10, 1))
                    .Append(image.DoAlpha(.75f, .5f)).SetUpdate(TweenUpdate.Manual);
                Tween.ManualUpdate(.1f);
                Assert.That(rect.anchoredPosition.x, Is.EqualTo(30));
                Assert.That(Tween.ActiveCount, Is.Zero);
                root.Play();
                Tween.ManualUpdate(.1f);
                Assert.That(rect.anchoredPosition.x, Is.EqualTo(40));
                Assert.That(image.color.a, Is.LessThan(.5f));
                Tween.ManualUpdate(.9f);
                Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(30, 40)));
                Assert.That(image.color.a, Is.EqualTo(.5f));
                Tween.ManualUpdate(.5f);
                Assert.That(image.color.a, Is.EqualTo(.75f));
            }
            finally
            {
                Tween.KillAll();
                Object.DestroyImmediate(obj);
            }
        }

        [Test]
        public void EveryUiFactoryStartsWithDo()
        {
            foreach (var method in typeof(GraphicTweens).GetMethods(BindingFlags.Static | BindingFlags.Public))
                if (method.IsDefined(typeof(ExtensionAttribute))) Assert.That(method.Name, Does.StartWith("Do"));
        }
    }
}
