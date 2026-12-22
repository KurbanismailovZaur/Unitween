using NUnit.Framework;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unitween.Timeline;

namespace Unitween.Tests
{
    public sealed class TimelineTests
    {
        private GameObject _obj;
        private PlayableDirector _director;
        private TimelineAsset _timeline;
        private UnitweenTrack _track;

        [SetUp]
        public void SetUp()
        {
            _obj = new GameObject("Preview", typeof(RectTransform), typeof(CanvasGroup), typeof(PlayableDirector));
            _director = _obj.GetComponent<PlayableDirector>();
            _director.timeUpdateMode = DirectorUpdateMode.Manual;
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _track = _timeline.CreateTrack<UnitweenTrack>();
            _director.playableAsset = _timeline;
            _director.SetGenericBinding(_track, _obj.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_obj);
            _timeline.DeleteTrack(_track);
            Object.DestroyImmediate(_timeline);
        }

        private UnitweenClip Add(TweenChannel property, Vector3 to, double start = 0, double duration = 2)
        {
            var clip = _track.CreateClip<UnitweenClip>();
            clip.start = start;
            clip.duration = duration;
            var asset = (UnitweenClip)clip.asset;
            asset.channel = property;
            asset.to = to;
            asset.ease = Ease.Linear;
            return asset;
        }

        private void Seek(double time)
        {
            _director.time = time;
            _director.Evaluate();
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator BidirectionalPreviewDoesNotSpawnTweens()
        {
            Add(TweenChannel.LocalPosition, Vector3.right * 4);
            Seek(1.5);
            Assert.That(_obj.transform.localPosition.x, Is.EqualTo(3).Within(.001f));
            Seek(.5);
            Assert.That(_obj.transform.localPosition.x, Is.EqualTo(1).Within(.001f));
            Assert.That(Tween.ActiveCount, Is.Zero);
            _director.Stop();
            // Unity уничтожает граф после выхода из текущего обновления редактора.
            yield return null;
            Assert.That(_obj.transform.localPosition, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void StretchingAClipScalesTheWholeCurveWithoutAHoldRegion()
        {
            var clip = _track.CreateClip<UnitweenClip>();
            var asset = (UnitweenClip)clip.asset;
            Assert.That(clip.duration, Is.EqualTo(1d));
            Assert.IsTrue(double.IsPositiveInfinity(asset.duration));
            clip.duration = 4;
            asset.channel = TweenChannel.LocalPosition;
            asset.to = Vector3.right * 8;
            asset.ease = Ease.Linear;
            Seek(3);
            Assert.That(_obj.transform.localPosition.x, Is.EqualTo(6).Within(.001f));
            Seek(.5);
            Assert.That(_obj.transform.localPosition.x, Is.EqualTo(1).Within(.001f));
        }

        [Test]
        public void AlphaRotationAndScaleCanOverlap()
        {
            Add(TweenChannel.CanvasAlpha, Vector3.zero);
            Add(TweenChannel.LocalRotation, Vector3.forward * 90);
            Add(TweenChannel.LocalScale, Vector3.one * 3);
            Seek(1);
            Assert.That(_obj.GetComponent<CanvasGroup>().alpha, Is.EqualTo(.5f).Within(.001f));
            Assert.That(_obj.transform.localEulerAngles.z, Is.EqualTo(45).Within(.01f));
            Assert.That(_obj.transform.localScale.x, Is.EqualTo(2).Within(.001f));
        }

        [Test]
        public void ScrubbingIntoGapRestoresBinding()
        {
            var rect = (RectTransform)_obj.transform;
            rect.anchoredPosition = new Vector2(3, 5);
            Add(TweenChannel.AnchoredPosition, new Vector3(103, 105, 0), 1);
            Seek(2);
            Assert.That(rect.anchoredPosition.x, Is.EqualTo(53).Within(.001f));
            Seek(.25);
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(3, 5)));
        }

        [Test]
        public void CurvesAndYoyoUseLocalTime()
        {
            var asset = Add(TweenChannel.LocalScale, Vector3.one * 4);
            asset.fromBinding = false;
            asset.from = Vector3.zero;
            asset.cycles = 2;
            asset.yoyo = true;
            asset.useCurve = true;
            asset.curve = AnimationCurve.Linear(0, 0, 1, 1);
            Seek(.25);
            Assert.That(_obj.transform.localScale.x, Is.EqualTo(1).Within(.001f));
            Seek(1.75);
            Assert.That(_obj.transform.localScale.x, Is.EqualTo(1).Within(.001f));
        }

        [Test]
        public void OverlappingClipsBlendOnSameChannel()
        {
            var a = Add(TweenChannel.LocalPosition, Vector3.right * 2);
            var b = Add(TweenChannel.LocalPosition, Vector3.right * 6, 1);
            a.fromBinding = b.fromBinding = false;
            a.from = a.to;
            b.from = b.to;
            Seek(1.5);
            Assert.That(_obj.transform.localPosition.x, Is.EqualTo(4).Within(.01f));
        }

        [Test]
        public void MissingBindingIsSafe()
        {
            Add(TweenChannel.LocalScale, Vector3.zero);
            _director.ClearGenericBinding(_track);
            Seek(.5f);
            Assert.That(_obj.transform.localScale, Is.EqualTo(Vector3.one));
        }
    }
}
