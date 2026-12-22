using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unitween.Tests
{
    public sealed class PlaybackTests
    {
        private float _value;
        private GameObject _target;

        [SetUp]
        public void SetUp()
        {
            _value = 0;
            _target = new GameObject("Unitween test", typeof(RectTransform), typeof(CanvasGroup));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1;
            Tween.KillAll();
            UnityEngine.Object.DestroyImmediate(_target);
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        private Tween Linear(float duration = 1f) =>
            Tween.Float(0, 1, duration, v => _value = v).SetEase(Ease.Linear).SetUpdate(TweenUpdate.Manual);

        [Test]
        public void OldHandleCannotStopReusedSlot()
        {
            var first = Linear().Play();
            first.Complete();
            var second = Linear().Play();
            first.Kill();
            Assert.That(first.IsAlive, Is.False);
            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(second.IsPlaying, Is.True);
            Assert.That(Tween.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void SetterCanSpawnAndKillDuringTick()
        {
            Tween self = default, pending = default;
            int calls = 0;
            self = Tween.Float(0, 1, .2f, _ =>
            {
                self.Kill();
                pending.Kill();
                Linear().OnStart(() => calls++).Play();
            }).SetUpdate(TweenUpdate.Manual).Play();
            pending = Linear().OnStart(() => calls++).Play();
            Tween.ManualUpdate(.1f);
            Assert.That(calls, Is.Zero);
            Tween.ManualUpdate(.1f);
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void CancellationIsIndependentForEveryObserver()
        {
            using var source = new CancellationTokenSource();
            var tween = Linear().Play();
            var first = tween.WaitAsync(CancelMode.CancelWait, source.Token);
            var second = tween.WaitAsync();
            source.Cancel();
            Assert.Throws<OperationCanceledException>(() => first.GetAwaiter().GetResult());
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
            tween.Complete();
            second.GetAwaiter().GetResult();
            Assert.That(_value, Is.EqualTo(1));
        }

        [TestCase(CancelMode.Kill, 0f)]
        [TestCase(CancelMode.Complete, 1f)]
        public void TokenStopsPausedAnimation(CancelMode mode, float expected)
        {
            using var source = new CancellationTokenSource();
            var tween = Linear().Play().Pause();
            var wait = tween.WaitAsync(mode, source.Token);
            source.Cancel();
            Assert.That(_value, Is.EqualTo(expected));
            Assert.That(tween.IsAlive, Is.False);
            Assert.Throws<OperationCanceledException>(() => wait.GetAwaiter().GetResult());
        }

        [Test]
        public void AlreadyCanceledTokenNeverRunsSetter()
        {
            var tween = Linear().OnStart(() => Assert.Fail("Unexpected start"));
            var task = tween.WaitAsync(new CancellationToken(true));
            Assert.Throws<OperationCanceledException>(() => task.GetAwaiter().GetResult());
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void KillAndCompletionHaveSeparateMeanings()
        {
            var tween = Linear().Play();
            var stop = tween.WaitForStopAsync();
            var success = tween.WaitAsync();
            tween.Kill();
            stop.GetAwaiter().GetResult();
            Assert.Throws<OperationCanceledException>(() => success.GetAwaiter().GetResult());
        }

        [Test]
        public void CompletionIsTerminalAndNotificationsRunOnce()
        {
            var events = new List<string>();
            var tween = Linear().OnComplete(() => events.Add("complete")).OnKill(() => events.Add("kill")).Play();
            var pending = tween.WaitAsync();
            Tween.ManualUpdate(.2f);
            tween.Complete();
            pending.GetAwaiter().GetResult();
            tween.Complete();
            Tween.ManualUpdate(.1f);
            Assert.That(_value, Is.EqualTo(1));
            CollectionAssert.AreEqual(new[] { "complete", "kill" }, events);
        }

        [Test]
        public void FailureFaultsWaiterAndDoesNotStopClock()
        {
            var bad = Tween.Float(0, 1, 1, _ => throw new InvalidOperationException("test"))
                .SetUpdate(TweenUpdate.Manual).Play();
            var pending = bad.WaitAsync();
            Linear().Play();
            Tween.ManualUpdate(.25f);
            Assert.Throws<InvalidOperationException>(() => pending.GetAwaiter().GetResult());
            Assert.That(bad.IsAlive, Is.False);
            Assert.That(_value, Is.EqualTo(.25f));
        }

        [Test]
        public void DelaySpeedAndUnscaledManualClockCompose()
        {
            var tween = Linear().SetUpdate(TweenUpdate.Manual, true).SetDelay(.25f).SetSpeed(2).Play();
            Tween.ManualUpdate(0, .1f);
            Assert.That(_value, Is.Zero);
            Tween.ManualUpdate(0, .15f);
            Assert.That(_value, Is.EqualTo(.25f).Within(.00001f));
            tween.Pause();
            Tween.ManualUpdate(1);
            Assert.That(_value, Is.EqualTo(.25f).Within(.00001f));
        }

        [Test]
        public void ReusableTweenCanPlayInBothDirections()
        {
            var tween = Linear().SetAutoKill(false).Play();
            Tween.ManualUpdate(1);
            Assert.That(tween.IsComplete, Is.True);
            tween.Reverse().Play();
            Tween.ManualUpdate(.25f);
            Assert.That(_value, Is.EqualTo(.75f));
            tween.Restart(true).Play();
            Tween.ManualUpdate(1);
            Assert.That(_value, Is.Zero);
            tween.Restart().Play();
            Tween.ManualUpdate(.1f);
            Assert.That(_value, Is.EqualTo(.1f));
        }

        [TestCase(LoopMode.Restart, .25f, 1f)]
        [TestCase(LoopMode.Yoyo, .75f, 0f)]
        [TestCase(LoopMode.Incremental, 1.25f, 2f)]
        public void LoopBoundaries(LoopMode mode, float middle, float end)
        {
            var tween = Linear().SetLoops(2, mode).Play();
            Tween.ManualUpdate(1.25f);
            Assert.That(_value, Is.EqualTo(middle));
            tween.Complete();
            Assert.That(_value, Is.EqualTo(end));
        }

        [Test]
        public void DelayedCaptureAndDynamicEndpointsDiffer()
        {
            float goal = 4;
            int reads = 0;
            var tween = Tween.Follow(() => { reads++; return _value; }, x => _value = x, () => goal, 1)
                .SetEase(Ease.Linear).SetUpdate(TweenUpdate.Manual).Play();
            _value = 2;
            Tween.ManualUpdate(.5f);
            Assert.That(_value, Is.EqualTo(3));
            goal = 6;
            Tween.ManualUpdate(.25f);
            Assert.That(_value, Is.EqualTo(5));
            Assert.That(reads, Is.EqualTo(1));
            tween.Complete();
            Assert.That(_value, Is.EqualTo(6));
            float start = 2;
            Tween.Dynamic(() => start, () => goal, 1, v => _value = v)
                .SetEase(Ease.Linear).SetUpdate(TweenUpdate.Manual).Play();
            start = 4;
            Tween.ManualUpdate(.5f);
            Assert.That(_value, Is.EqualTo(5));
        }

        [Test]
        public void PureCurveAndCustomInterpolatorDoNotSchedule()
        {
            var curve = new TweenCurve<int>(0, 10, Ease.Linear, (a, b, t) => t > .5f ? b : a);
            Assert.That(curve.Evaluate(.35f), Is.Zero);
            Assert.That(curve.Evaluate(.65f), Is.EqualTo(10));
            Assert.That(Tween.ActiveCount, Is.Zero);
            curve.Create(1, v => _value = v).Complete();
            Assert.That(_value, Is.EqualTo(10));
        }

        [Test]
        public void EasingEndpointsAndOvershoot()
        {
            foreach (Ease ease in Enum.GetValues(typeof(Ease)))
            {
                Assert.That(Easing.Evaluate(ease, 0), Is.Zero);
                Assert.That(Easing.Evaluate(ease, 1), Is.EqualTo(1));
                for (int i = 0; i <= 100; i++)
                    Assert.That(float.IsNaN(Easing.Evaluate(ease, i * .01f)), Is.False);
            }
            Assert.That(Easing.Evaluate(Ease.OutBack, .75f), Is.GreaterThan(1f));
        }

        [Test]
        public void TargetAndOwnerAreDistinct()
        {
            var target = _target.transform;
            var tween = target.DoPositionX(2, 1).SetLink(_target).SetUpdate(TweenUpdate.Manual).Play();
            Assert.That(_target.KillTweens(), Is.Zero);
            Assert.That(target.KillTweens(true), Is.EqualTo(1));
            Assert.That(target.position.x, Is.EqualTo(2));
            Assert.That(tween.IsAlive, Is.False);
        }

        [Test]
        public void DisableCanPauseOrRelease()
        {
            var paused = Linear().SetLink(_target, LinkMode.PauseOnDisable).Play();
            var stopped = Linear().SetLink(_target, LinkMode.KillOnDisable).Play();
            var wait = stopped.WaitAsync();
            _target.SetActive(false);
            Tween.ManualUpdate(.3f);
            Assert.That(stopped.IsAlive, Is.False);
            Assert.That(paused.Elapsed, Is.Zero);
            Assert.Throws<OperationCanceledException>(() => wait.GetAwaiter().GetResult());
            _target.SetActive(true);
            Tween.ManualUpdate(.3f);
            Assert.That(paused.Elapsed, Is.EqualTo(.3f));
        }

        [Test]
        public void DestroyReleasesEvenWhenPaused()
        {
            var tween = Linear().Play().Pause().SetLink(_target);
            UnityEngine.Object.DestroyImmediate(_target);
            Tween.ManualUpdate(.1f);
            Assert.That(tween.IsAlive, Is.False);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void PhysicsMovesOnConsecutiveStepsReachEachDestination(bool wrapFirst, bool wrapSecond)
        {
            var obj3D = new GameObject("Body3D");
            var obj2D = new GameObject("Body2D");
            var mode = Physics.simulationMode;
            var mode2D = Physics2D.simulationMode;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Physics2D.simulationMode = SimulationMode2D.Script;
                var body = obj3D.AddComponent<Rigidbody>();
                body.isKinematic = true;
                var body2D = obj2D.AddComponent<Rigidbody2D>();
                body2D.bodyType = RigidbodyType2D.Kinematic;
                float dt = Time.fixedDeltaTime;
                Tween Wrap(Tween move, bool wrap) => wrap ? Tween.Sequence().Append(move).Playback : move;
                Tween.Sequence().Append(Wrap(body.DoPosition(Vector3.right * .25f, dt), wrapFirst))
                    .Append(Wrap(body.DoPosition(Vector3.right * .5f, dt), wrapSecond)).SetUpdate(TweenUpdate.Manual).Play();
                Tween.Sequence().Append(Wrap(body2D.DoPosition(Vector2.right * .25f, dt), wrapFirst))
                    .Append(Wrap(body2D.DoPosition(Vector2.right * .5f, dt), wrapSecond)).SetUpdate(TweenUpdate.Manual).Play();
                for (int i = 1; i <= 2; i++)
                {
                    Tween.ManualUpdate(dt);
                    Physics.Simulate(dt);
                    Physics2D.Simulate(dt);
                    Assert.That(body.position.x, Is.EqualTo(i * .25f).Within(.0001f));
                    Assert.That(body2D.position.x, Is.EqualTo(i * .25f).Within(.0001f));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(obj3D);
                UnityEngine.Object.DestroyImmediate(obj2D);
                Physics.simulationMode = mode;
                Physics2D.simulationMode = mode2D;
            }
        }

        [Test]
        public void PunchReturnsToRest()
        {
            var transform = _target.transform;
            var tween = transform.DoPunchLocalScale(Vector3.one, 1, 4).SetUpdate(TweenUpdate.Manual).Play();
            Tween.ManualUpdate(.125f);
            Assert.That(transform.localScale.x, Is.GreaterThan(1f));
            tween.Complete();
            Assert.That(transform.localScale, Is.EqualTo(Vector3.one));
        }

        [Test]
        public void ZeroDurationAndInvalidArguments()
        {
            var tween = Linear(0).Play();
            Tween.ManualUpdate(.02f);
            Assert.That(tween.IsAlive, Is.False);
            Assert.That(_value, Is.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Linear(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Linear(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => Tween.ManualUpdate(-1));
        }

        [UnityTest]
        public IEnumerator UniTaskPlayerLoopContinuesWhileGameIsPaused() => UniTask.ToCoroutine(async () =>
        {
            Time.timeScale = 0;
            var scaled = Tween.Delay(.01f).Play();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await _target.GetComponent<CanvasGroup>().DoAlpha(.3f, .05f).SetUpdate(true).Play().WaitAsync(timeout.Token);
            Assert.That(scaled.Elapsed, Is.Zero);
            Assert.That(_target.GetComponent<CanvasGroup>().alpha, Is.EqualTo(.3f).Within(.0001f));
        });

        [UnityTest]
        public IEnumerator LateAndFixedActuallyTick() => UniTask.ToCoroutine(async () =>
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await Tween.Delay(.02f).SetUpdate(TweenUpdate.FixedUpdate).Play().WaitAsync(timeout.Token);
            await Tween.Delay(.02f).SetUpdate(TweenUpdate.LateUpdate).Play().WaitAsync(timeout.Token);
            Assert.That(Tween.ActiveCount, Is.Zero);
        });
    }
}
