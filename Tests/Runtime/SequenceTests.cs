using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Unitween.Tests
{
    public sealed class SequenceTests
    {
        private float _x, _y;
        private Sequence _sequence;
        private Tween X(float end, float seconds = 1) =>
            Tween.To(() => _x, v => _x = v, end, seconds).SetEase(Ease.Linear);

        [SetUp]
        public void SetUp()
        {
            _x = _y = 0;
            _sequence = Tween.Sequence().SetUpdate(TweenUpdate.Manual);
        }

        [TearDown]
        public void TearDown()
        {
            _sequence.Kill();
            Tween.KillAll();
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void LockEditsFromPlayThroughDelayUntilPausedAtZero()
        {
            _sequence.AppendInterval(1f).SetDelay(.5f).Play();
            Assert.Throws<InvalidOperationException>(() => _sequence.AppendInterval(.1f));
            Tween.ManualUpdate(.25f);
            Assert.Throws<InvalidOperationException>(() => _sequence.AppendCallback(() => { }));
            _sequence.Pause();
            Assert.Throws<InvalidOperationException>(() => _sequence.AppendInterval(.1f));
            _sequence.Seek(0f).AppendInterval(.5f);
            Assert.That(_sequence.Duration, Is.EqualTo(2f));
        }

        [Test]
        public void ReverseStartLocksEditsAndRestartRestoresThePoseBeforeTheFirstTick()
        {
            _sequence.Append(X(2)).Reverse().Play();
            Assert.That(_x, Is.EqualTo(2f));
            Assert.Throws<InvalidOperationException>(() => _sequence.AppendInterval(.1f));
            _sequence.Pause();
            Assert.Throws<InvalidOperationException>(() => _sequence.AppendCallback(() => { }));
            _sequence.Restart().AppendInterval(.5f);
            Assert.That(_x, Is.Zero);
            Assert.IsFalse(_sequence.IsPlaying);
            _sequence.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(_x, Is.EqualTo(1f));
        }

        [Test]
        public void JoinAppendAndInsertKeepOneRoot()
        {
            _sequence.Append(X(2)).Join(Tween.Float(0, 4, 2, v => _y = v).SetEase(Ease.Linear))
                .Insert(.75f, Tween.Delay(.125f)).AppendInterval(.5f);
            Assert.That(_sequence.Duration, Is.EqualTo(2.5f));
            _sequence.Play();
            Assert.That(Tween.ActiveCount, Is.EqualTo(1));
            Tween.ManualUpdate(.5f);
            Assert.That(_x, Is.EqualTo(1));
            Assert.That(_y, Is.EqualTo(1));
            _sequence.Complete();
            Assert.That(_x, Is.EqualTo(2));
            Assert.That(_y, Is.EqualTo(4));
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void PrebuiltMovesCaptureTheirOwnStart()
        {
            var obj = new GameObject();
            try
            {
                var t = obj.transform;
                _sequence.Append(t.DoPositionX(1, 1).SetEase(Ease.Linear))
                    .Append(t.DoPositionX(2, 1).SetEase(Ease.Linear));
                _sequence.Play();
                Tween.ManualUpdate(1.5f);
                Assert.That(t.position.x, Is.EqualTo(1.5f));
                _sequence.Seek(.5f);
                Assert.That(t.position.x, Is.EqualTo(.5f));
                _sequence.Seek(1.5f);
                Assert.That(t.position.x, Is.EqualTo(1.5f));
            }
            finally { UnityEngine.Object.DestroyImmediate(obj); }
        }

        [Test]
        public void NestedMarkersAndEndpointsSurviveLargeDelta()
        {
            var order = new List<int>();
            var sub = Tween.Sequence().AppendCallback(() => order.Add(1))
                .Append(X(5)).AppendCallback(() => order.Add(2));
            _sequence.AppendInterval(.2f).Append(sub).Append(X(10)).AppendCallback(() => order.Add(3));
            _sequence.Play();
            Tween.ManualUpdate(4);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, order);
            Assert.That(_x, Is.EqualTo(10));
            Assert.That(sub.IsAlive, Is.False);
        }

        [Test]
        public void SilentSeekAndExplicitCompletion()
        {
            int markers = 0;
            _sequence.Append(X(2)).InsertCallback(.25f, () => markers++).AppendCallback(() => markers++);
            _sequence.Pause().Seek(.5f);
            Assert.That(_x, Is.EqualTo(1f));
            Assert.That(markers, Is.Zero);
            _sequence.Complete(true);
            Assert.That(markers, Is.EqualTo(1));
            Assert.That(_x, Is.EqualTo(2f));
        }

        [Test]
        public void MarkersHaveStableOrderBothWays()
        {
            var order = new List<int>();
            _sequence.AppendInterval(1)
                .InsertCallback(.2f, () => order.Add(1))
                .InsertCallback(.2f, () => order.Add(2))
                .InsertCallback(.8f, () => order.Add(3));
            _sequence.Seek(.2f, true).Seek(.9f, true).Seek(.1f, true);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 3, 2, 1 }, order);
        }

        [Test]
        public void DestructiveCallbackStopsLaterMarkers()
        {
            _sequence.AppendCallback(() => _sequence.Kill())
                .AppendCallback(() => Assert.Fail("This marker was canceled.")).Append(X(10));
            _sequence.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(_sequence.IsAlive, Is.False);
            Assert.That(_x, Is.Zero);
        }

        [Test]
        public void SequenceCanBeEditedAtRest()
        {
            var a = X(2);
            var b = X(3);
            _sequence.Append(a).Append(b).Move(b, 3);
            Assert.That(_sequence.Duration, Is.EqualTo(4));
            _sequence.Remove(a);
            Assert.That(a.IsAlive, Is.False);
            _sequence.Seek(2);
            Assert.That(_x, Is.Zero);
            _sequence.Pause().Seek(0).Move(b, 0).Play();
            Tween.ManualUpdate(.5f);
            Assert.That(_x, Is.EqualTo(1.5f));
        }

        [Test]
        public void PreventCyclesDoubleOwnershipAndNestedInfiniteLoops()
        {
            var nested = Tween.Sequence().Append(X(1));
            _sequence.Append(nested);
            Assert.Throws<InvalidOperationException>(() => nested.Append(_sequence));
            Assert.Throws<InvalidOperationException>(() => _sequence.Join(nested));
            Assert.Throws<InvalidOperationException>(() => _sequence.Join(_sequence));
            var infinite = X(2).SetLoops(-1);
            Assert.Throws<InvalidOperationException>(() => _sequence.Append(infinite));
            Assert.That(Tween.ActiveCount, Is.Zero);
            infinite.Kill();
        }

        [Test]
        public void RepeatCrossesMarkersExactlyOncePerPass()
        {
            int markers = 0;
            _sequence.Append(X(1)).InsertCallback(.5f, () => markers++).SetLoops(3);
            _sequence.Play();
            Tween.ManualUpdate(2.75f);
            Assert.That(markers, Is.EqualTo(3));
            Assert.That(_x, Is.EqualTo(.75f));
            Tween.ManualUpdate(1);
            Assert.That(markers, Is.EqualTo(3));
        }

        [Test]
        public void MarkerCanSetStartForTheNextClip()
        {
            _sequence.AppendCallback(() => _x = 2).Append(X(4));
            _sequence.Play();
            Tween.ManualUpdate(.25f);
            Assert.That(_x, Is.EqualTo(2.5f));
        }

        [Test]
        public void RestartCycleDoesNotLeaveUpcomingValueOnSameProperty()
        {
            _sequence.Append(X(2)).Append(X(4)).SetLoops(2);
            _sequence.Play();
            Tween.ManualUpdate(2.25f);
            Assert.That(_x, Is.EqualTo(.5f));
        }

        [Test]
        public void CallbackObservesItsOwnTimestamp()
        {
            float observed = 0;
            _sequence.Append(X(10)).InsertCallback(.4f, () => observed = _x);
            _sequence.Play();
            Tween.ManualUpdate(.9f);
            Assert.That(observed, Is.EqualTo(4).Within(.0001f));
            Assert.That(_x, Is.EqualTo(9).Within(.0001f));
        }

        [Test]
        public void FreshBackwardStartCapturesAllConnectedLegs()
        {
            _sequence.Append(X(2)).Append(X(4)).Restart(true).Play();
            Assert.That(_x, Is.EqualTo(4));
            Tween.ManualUpdate(.25f);
            Assert.That(_x, Is.EqualTo(3.5f));
            Tween.ManualUpdate(1.5f);
            Assert.That(_x, Is.EqualTo(.5f));
        }

        [Test]
        public void CompletingViaTokenMayExplicitlyIncludeMarkersAndChildCallbacks()
        {
            using var source = new System.Threading.CancellationTokenSource();
            int markers = 0, childEnds = 0;
            _sequence.Append(X(2).OnComplete(() => childEnds++)).AppendCallback(() => markers++);
            var task = _sequence.WaitAsync(CancelMode.CompleteWithCallbacks, source.Token);
            source.Cancel();
            Assert.Throws<OperationCanceledException>(() => task.GetAwaiter().GetResult());
            Assert.That(markers, Is.EqualTo(1));
            Assert.That(childEnds, Is.EqualTo(1));
            Assert.That(_x, Is.EqualTo(2));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RestartRewindsAndEntersEvenWhenExactlyOnBoundary(bool split)
        {
            int markers = 0;
            _sequence.AppendCallback(() => markers++).AppendInterval(.5f).Append(X(1, .5f)).SetLoops(2);
            _sequence.Play();
            if (split) Tween.ManualUpdate(1);
            Tween.ManualUpdate(split ? .25f : 1.25f);
            Assert.That(markers, Is.EqualTo(2));
            Assert.That(_x, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void YoyoDoesNotDuplicateMarkerAtTurnaround(bool split)
        {
            int markers = 0;
            _sequence.AppendInterval(1).AppendCallback(() => markers++).SetLoops(2, LoopMode.Yoyo);
            _sequence.Play();
            if (split) Tween.ManualUpdate(1);
            Tween.ManualUpdate(split ? .25f : 1.25f);
            Assert.That(markers, Is.EqualTo(1));
        }

        [Test]
        public void InfiniteSequenceMustKeepPositiveLength()
        {
            var motion = X(1);
            _sequence.Append(motion).SetLoops(-1);
            Assert.Throws<InvalidOperationException>(() => _sequence.Remove(motion));
            _sequence.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(_x, Is.EqualTo(.5f));
        }

        [Test]
        public void ReverseCallbackReadsStateAtItsOwnTime()
        {
            float seen = 0;
            _sequence.Append(X(10)).InsertCallback(.4f, () => seen = _x).Seek(.9f).Seek(.1f, true);
            Assert.That(seen, Is.EqualTo(4).Within(.0001f));
            Assert.That(_x, Is.EqualTo(1).Within(.0001f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ParallelNestedMarkersHaveOneGlobalOrder(bool split)
        {
            var order = new List<int>();
            _sequence.Append(Tween.Sequence().AppendInterval(.8f).AppendCallback(() => order.Add(8)))
                .Join(Tween.Sequence().AppendInterval(.2f).AppendCallback(() => order.Add(2)));
            if (split) _sequence.Seek(.25f, true);
            _sequence.Complete(true);
            CollectionAssert.AreEqual(new[] { 2, 8 }, order);
        }

        [Test]
        public void NestedMarkersRespectOffsetsDelaysAndYoyoLoops()
        {
            var order = new List<int>();
            _sequence.Append(Tween.Sequence().AppendInterval(1).InsertCallback(.45f, () => order.Add(4))
                .InsertCallback(.82f, () => order.Add(8)))
                .Insert(.1f, Tween.Sequence().AppendInterval(.4f).InsertCallback(.1f, () => order.Add(1))
                    .SetDelay(.1f).SetLoops(2, LoopMode.Yoyo));
            _sequence.Seek(1, true);
            CollectionAssert.AreEqual(new[] { 1, 4, 8, 1 }, order);
            order.Clear();
            _sequence.Seek(0, true);
            CollectionAssert.AreEqual(new[] { 1, 8, 4, 1 }, order);
        }

        [TestCase(.3f, 1)]
        [TestCase(0f, 5)]
        [TestCase(.3f, 7)]
        public void DecimalDelayAndRepeatedDurationsReachExactEndpoints(float delay, int passes)
        {
            int ends = 0, markers = 0;
            _sequence.Append(Tween.Delay(.2f, () => ends++)).AppendCallback(() => markers++)
                .SetDelay(delay).SetLoops(passes);
            _sequence.Complete(true);
            Assert.That(ends, Is.EqualTo(passes));
            Assert.That(markers, Is.EqualTo(passes));
        }

        [Test]
        public void SilentCompletionFromMarkerSkipsRestOfCallbacksAndAppliesEnd()
        {
            int markers = 0;
            _sequence.Append(X(1).OnComplete(() => markers++))
                .InsertCallback(.1f, () => _sequence.Complete())
                .InsertCallback(.2f, () => markers++);
            _sequence.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(markers, Is.Zero);
            Assert.That(_x, Is.EqualTo(1));
            Assert.That(_sequence.IsAlive, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ParallelCallbackSeesExactProgress(bool nested)
        {
            float seen = 0;
            _sequence.Append(X(10));
            if (nested) _sequence.Join(Tween.Sequence().AppendInterval(.5f).AppendCallback(() => seen = _x));
            else _sequence.Join(Tween.Delay(.5f, () => seen = _x));
            _sequence.Complete(true);
            Assert.That(seen, Is.EqualTo(5));
        }

        [Test]
        public void EachExplicitRestartStartsTheRootAndItsFirstChild()
        {
            int roots = 0, children = 0;
            _sequence.Append(X(10).OnStart(() => children++)).OnStart(() => roots++).SetAutoKill(false);
            _sequence.Complete(true);
            _sequence.Restart().Complete(true);
            Assert.That(roots, Is.EqualTo(2));
            Assert.That(children, Is.EqualTo(2));
            _sequence.Restart(true).Play();
            Tween.ManualUpdate(.5f);
            Assert.That(roots, Is.EqualTo(3));
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void NestedCallbackSeesAllParallelValuesInBothDirections(bool markersFirst, bool backwards)
        {
            float seen = -1;
            var nested = Tween.Sequence().AppendInterval(.5f).AppendCallback(() => seen = _x);
            var value = X(10);
            if (markersFirst) _sequence.Append(nested).Join(value);
            else _sequence.Append(value).Join(nested);
            if (backwards) _sequence.Restart(true);
            _sequence.Play();
            Tween.ManualUpdate(1);
            Assert.That(seen, Is.EqualTo(5));
        }

        [Test]
        public void CallbackAtJoinRunsBeforeTheFollowingCapture()
        {
            _sequence.Append(Tween.Delay(.5f, () => _x = 2)).Append(X(4));
            _sequence.Play();
            Tween.ManualUpdate(1);
            Assert.That(_x, Is.EqualTo(3));
        }

        [Test]
        public void ReverseStartMayCrossDelayAndTravelInOneStep()
        {
            int starts = 0;
            var value = X(1, .2f).SetDelay(.3f).OnStart(() => starts++).SetUpdate(TweenUpdate.Manual);
            value.Restart(true).Play();
            Assert.That(_x, Is.EqualTo(1));
            Tween.ManualUpdate(.5f);
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(_x, Is.Zero);
        }

        [Test]
        public void NestedRestartAtZeroPrecedesLaterSibling()
        {
            string log = "";
            var a = Tween.Sequence().AppendCallback(() => log += "A").AppendInterval(.5f).SetLoops(2);
            var b = Tween.Sequence().AppendInterval(1).InsertCallback(.75f, () => log += "B");
            _sequence.Append(b).Join(a).Complete(true);
            Assert.That(log, Is.EqualTo("AAB"));
        }

        [Test]
        public void OffsetCycleBoundaryUsesTheParentClock()
        {
            string log = "";
            _sequence.AppendInterval(.3f).Append(Tween.Sequence().AppendInterval(.2f)
                .InsertCallback(.1f, () => log += "A").SetLoops(2, LoopMode.Yoyo))
                .AppendInterval(.5f).Insert(0, Tween.Sequence().AppendInterval(1f)
                    .InsertCallback(.65f, () => log += "B")).Complete(true);
            Assert.That(log, Is.EqualTo("AAB"));
        }

        [Test]
        public void SilentYoyoSeekResetsInactiveChannels()
        {
            _sequence.AppendInterval(.5f).Append(X(1, .5f)).SetLoops(5, LoopMode.Yoyo);
            _sequence.Seek(2.25f);
            Assert.That(_x, Is.Zero);
            _sequence.Seek(4.9f);
            Assert.That(_x, Is.EqualTo(.8f).Within(.0001f));
            _sequence.Seek(.25f);
            Assert.That(_x, Is.Zero);
        }

        [Test]
        public void NestedZeroMarkerObservesPreviousBoundaryBeforeSiblingMoves()
        {
            var values = new List<float>();
            _sequence.Append(X(2, 2)).Join(Tween.Sequence().AppendCallback(() => values.Add(_x))
                .AppendInterval(.5f).SetLoops(3));
            _sequence.Complete(true);
            CollectionAssert.AreEqual(new[] { 0f, .5f, 1f }, values);
        }

        [TestCase(true, true)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void NestedMarkersAgreeForOneStepAndMany(bool backwards, bool eased)
        {
            _sequence.Kill();
            for (int seed = 1; seed <= 128; seed++)
            {
                var one = Simulate(seed, backwards, eased, false);
                var many = Simulate(seed, backwards, eased, true);
                CollectionAssert.AreEqual(one, many, "Seed " + seed);
            }
        }

        private List<(int, int)> Simulate(int seed, bool backwards, bool eased, bool split)
        {
            _x = 0;
            var random = new System.Random(seed);
            var events = new List<(int, int)>();
            var root = Tween.Sequence().SetUpdate(TweenUpdate.Manual);
            void Mark(int id) => events.Add((id, (int)Math.Round(_x * 1000)));
            if (seed % 2 == 0) root.Insert(0, X(3, 3));
            for (int i = 0; i < 3; i++)
            {
                int id = i * 4;
                float at = random.Next(0, 50) * .01f;
                float duration = random.Next(10, 75) * .01f;
                float delay = random.Next(0, 10) * .01f;
                var sub = Tween.Sequence().AppendInterval(duration)
                    .InsertCallback(0f, () => Mark(id))
                    .InsertCallback(.29f * duration, () => Mark(id + 1))
                    .InsertCallback(.71f * duration, () => Mark(id + 2))
                    .InsertCallback(duration, () => Mark(id + 3))
                    .SetDelay(delay).SetLoops(3, (LoopMode)random.Next(0, 2));
                if (eased) sub.SetEase(Ease.InOutSine);
                root.Insert(at, sub);
            }
            if (seed % 2 != 0) root.Insert(0, X(3, 3));
            if (backwards) root.Restart(true);
            root.Play();
            if (split)
                for (int i = 0; i < 93; i++) Tween.ManualUpdate(.03125f);
            Tween.ManualUpdate(3f);
            Assert.That(root.IsAlive, Is.False);
            return events;
        }

        [Test]
        public void ZeroDurationCompletionPrecedesFirstCapture()
        {
            _sequence.Append(Tween.Delay(0, () => _x = 2)).Append(X(4));
            _sequence.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(_x, Is.EqualTo(3));
        }

        [Test]
        public void ZeroDurationCompletionSeesParallelStart()
        {
            float seen = -1;
            _sequence.Append(X(1)).Join(Tween.Delay(0, () => seen = _x)).Complete(true);
            Assert.That(seen, Is.Zero);
        }

        [Test]
        public void ZeroDurationCallbackOnlySequence()
        {
            int count = 0;
            _sequence.AppendCallback(() => count++);
            _sequence.Play();
            Tween.ManualUpdate(.1f);
            Assert.That(count, Is.EqualTo(1));
            Assert.That(_sequence.IsAlive, Is.False);
        }
    }
}
