using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unitween.Tests
{
    public sealed class ExplicitPlayTests
    {
        private GameObject _owner;

        [SetUp]
        public void SetUp() => _owner = new GameObject("Test", typeof(RectTransform), typeof(CanvasGroup));

        [TearDown]
        public void TearDown()
        {
            Tween.KillAll();
            UnityEngine.Object.DestroyImmediate(_owner);
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void ConstructionAndWaitingLeaveTheClockEmpty()
        {
            int reads = 0, writes = 0, starts = 0;
            var t = Tween.To(() => (float)++reads, x => writes++, 5f, .5f)
                .SetUpdate(TweenUpdate.Manual).OnStart(() => starts++);
            var wait = t.WaitAsync();
            Tween.ManualUpdate(10f);
            Assert.IsTrue(t.IsAlive);
            Assert.IsFalse(t.IsPlaying);
            Assert.That(t.Elapsed, Is.Zero);
            Assert.That(reads + writes + starts + Tween.ActiveCount, Is.Zero);
            Assert.That(wait.Status, Is.EqualTo(UniTaskStatus.Pending));
            t.Play().Play();
            Assert.That(Tween.ActiveCount, Is.EqualTo(1));
            Tween.ManualUpdate(.5f);
            wait.GetAwaiter().GetResult();
            Assert.That((reads, writes, starts), Is.EqualTo((1, 1, 1)));
        }

        [UnityTest]
        public IEnumerator DelayAndSequenceWaitEvenAcrossRealFrames() => UniTask.ToCoroutine(async () =>
        {
            int callbacks = 0;
            var timer = Tween.Delay(0f, () => callbacks++);
            var group = Tween.Sequence().AppendCallback(() => callbacks++);
            await UniTask.NextFrame();
            await UniTask.NextFrame();
            Assert.That(callbacks, Is.Zero);
            Assert.That(Tween.ActiveCount, Is.Zero);
            timer.Play();
            group.Play();
            await UniTask.NextFrame();
            await UniTask.NextFrame();
            Assert.That(callbacks, Is.EqualTo(2));
        });

        [Test]
        public void OnlyTheOutermostSequenceRegisters()
        {
            var tr = _owner.transform;
            var leg = tr.DoPositionX(5, 1).SetEase(Ease.Linear);
            var pair = Tween.Sequence().Append(leg).Append(tr.DoLocalScale(2, 1));
            var root = Tween.Sequence().Append(pair).SetUpdate(TweenUpdate.Manual);
            pair.Play();
            leg.Play();
            Tween.ManualUpdate(1);
            Assert.That(tr.position.x, Is.Zero);
            Assert.That(Tween.ActiveCount, Is.Zero);
            tr.position = Vector3.right;
            root.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(tr.position.x, Is.EqualTo(3f));
            Assert.That(Tween.ActiveCount, Is.EqualTo(1));
            Tween.ManualUpdate(1.5f);
            Assert.That(tr.localScale.x, Is.EqualTo(2f));
            Assert.IsFalse(pair.IsAlive || leg.IsAlive);
        }

        [Test]
        public void AlreadyPlayedChildIsRejectedEvenBeforeFirstTick()
        {
            var child = Tween.Delay(1).Play().Pause();
            using var root = Tween.Sequence();
            Assert.Throws<InvalidOperationException>(() => root.Append(child));
            Assert.IsTrue(child.IsAlive);
            Assert.That(root.Duration, Is.Zero);
        }

        [Test]
        public void RestartAndReverseDoNotStartAnIdleAnimation()
        {
            int writes = 0;
            var t = Tween.Float(0, 1, 1, _ => writes++).SetUpdate(TweenUpdate.Manual).SetAutoKill(false);
            t.Reverse();
            Tween.ManualUpdate(.5f);
            Assert.That(writes + Tween.ActiveCount, Is.Zero);
            t.Play();
            Tween.ManualUpdate(1f);
            Assert.IsTrue(t.IsComplete);
            t.Restart();
            int previous = writes;
            Tween.ManualUpdate(1f);
            Assert.IsFalse(t.IsPlaying);
            Assert.That(writes, Is.EqualTo(previous));
            t.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(t.Elapsed, Is.EqualTo(.5f));
        }

        [Test]
        public void ConfigurationClosesAtPlayEvenBeforeTheFirstTick()
        {
            var t = Tween.Delay(1).Reverse().Play();
            Assert.Throws<InvalidOperationException>(() => t.SetLoops(-1));
            t.Pause();
            Assert.Throws<InvalidOperationException>(() => t.SetDelay(.5f));
            var delayed = Tween.Delay(1).SetDelay(1).Play();
            Assert.Throws<InvalidOperationException>(() => delayed.SetLoops(2));
        }

        [Test]
        public void RestartAfterBackwardsSetupResetsAChildBehindAnInterval()
        {
            float x = 0;
            var s = Tween.Sequence().AppendInterval(1f)
                .Append(Tween.Float(0, 1, 1, v => x = v)).SetUpdate(TweenUpdate.Manual);
            s.Reverse().Play();
            Assert.That(x, Is.EqualTo(1f));
            s.Restart().Play();
            Tween.ManualUpdate(.5f);
            Assert.That(x, Is.Zero);
        }

        [Test]
        public void ReversePreservesPlayBeforeTheFirstUpdate()
        {
            var t = Tween.Delay(1).SetUpdate(TweenUpdate.Manual).Play();
            var wait = t.WaitAsync();
            t.Reverse();
            Assert.IsTrue(t.IsPlaying);
            Assert.That(t.Elapsed, Is.EqualTo(1f));
            Tween.ManualUpdate(1f);
            Assert.That(wait.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            wait.GetAwaiter().GetResult();
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void InfiniteBackwardsStartDoesNotRegister()
        {
            using var t = Tween.Delay(1).Reverse();
            Assert.Throws<InvalidOperationException>(() => t.SetLoops(-1));
            using var overflow = Tween.Delay(float.MaxValue).Reverse().SetLoops(2);
            Assert.Throws<InvalidOperationException>(() => overflow.Play());
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StopSkipsPreparedRootsLaunchedByACallback(bool byTarget)
        {
            object key = new();
            var next = Tween.Delay(1).SetTarget(key).SetUpdate(TweenUpdate.Manual);
            Tween.Delay(1).SetTarget(key).OnKill(() => next.Play()).Play();
            int killed = byTarget ? Tween.Kill(key) : Tween.KillAll();
            Assert.That(killed, Is.EqualTo(1));
            Assert.IsTrue(next.IsPlaying);
            Tween.ManualUpdate(1);
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void ReverseRespectsPauseAndCompletionDuringTheFirstWrite()
        {
            Tween t = default;
            t = Tween.Float(0, 1, 1, _ => t.Pause()).Reverse();
            t.Play();
            Assert.IsFalse(t.IsPlaying);
            t.Kill();
            t = Tween.Float(0, 1, 1, _ => t.Complete()).SetAutoKill(false).Reverse();
            t.Play();
            Assert.IsTrue(t.IsComplete);
            Assert.IsFalse(t.IsPlaying);
        }

        [Test]
        public void ReverseChecksLinkBeforeTouchingTheTarget()
        {
            _owner.SetActive(false);
            float value = 0;
            var t = Tween.Float(0, 1, 1, x => value = x).SetUpdate(TweenUpdate.Manual)
                .SetLink(_owner, LinkMode.KillOnDisable).Reverse().Play();
            Assert.IsFalse(t.IsAlive);
            Assert.That(value, Is.Zero);
            t = Tween.Float(0, 1, 1, x => value = x).SetUpdate(TweenUpdate.Manual).SetEase(Ease.Linear)
                .SetLink(_owner, LinkMode.PauseOnDisable).Reverse().Play();
            Tween.ManualUpdate(.5f);
            Assert.That(value, Is.Zero);
            _owner.SetActive(true);
            Tween.ManualUpdate(.25f);
            Assert.That(value, Is.EqualTo(.75f));
        }

        [Test]
        public void ObserverBeforeReversePlayReceivesSynchronousError()
        {
            var t = Tween.Float(0, 1, 1, _ => throw new InvalidOperationException("Bad setter")).Reverse();
            var task = t.WaitAsync();
            t.Play();
            Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult());
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void FromDoesNotWriteDuringConstructionAndCanBeDiscarded()
        {
            var tr = _owner.transform;
            var tween = tr.DoLocalPositionX(12, 1).From(4f).SetUpdate(TweenUpdate.Manual);
            Assert.That(tr.localPosition.x, Is.Zero);
            Assert.That(tr.KillTweens(), Is.Zero);
            tween.Kill();
            var next = tr.DoLocalPositionX(5, 1);
            tween.Play();
            Assert.IsFalse(next.IsPlaying);
            next.Dispose();
        }

        [Test]
        public void CurveFactoryAndCancellationAreExplicit()
        {
            float value = 0;
            using var token = new CancellationTokenSource();
            var tween = new TweenCurve<float>(2, 3).Create(1f, x => value = x);
            var task = tween.WaitAsync(token.Token);
            token.Cancel();
            Assert.Throws<OperationCanceledException>(() => task.GetAwaiter().GetResult());
            Assert.That(value, Is.Zero);
            Assert.IsFalse(tween.IsAlive);
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void JumpCapturesPositionAtStartAndShakeReturnsToIt()
        {
            var tr = _owner.transform;
            var end = new Vector3(6, 2, 0);
            var s = Tween.Sequence().Append(tr.DoJump(end, 2f, 1))
                .Append(tr.DoShake(Vector3.right, 1, 2)).SetUpdate(TweenUpdate.Manual);
            tr.position = new Vector3(2, 2, 0);
            s.Play();
            Tween.ManualUpdate(.5f);
            Assert.That(tr.position, Is.EqualTo(new Vector3(4,4,0)));
            Tween.ManualUpdate(.625f);
            Assert.That(tr.localPosition.x, Is.GreaterThan(6));
            Tween.ManualUpdate(.875f);
            Assert.That(tr.position, Is.EqualTo(end));
        }

        [Test]
        public void AnglesSupportFullTurnsAndAxesAreIndependent()
        {
            var tr = _owner.transform;
            Tween.Sequence().Append(tr.DoEulerAngles(Vector3.forward * 360, 1).SetEase(Ease.Linear))
                .Join(tr.DoLocalScaleX(4, 1)).Join(tr.DoLocalScaleY(2, 1)).Join(tr.DoLocalPositionZ(2, 1))
                .SetUpdate(TweenUpdate.Manual).Play();
            Tween.ManualUpdate(.25f);
            Assert.That(tr.eulerAngles.z, Is.EqualTo(90).Within(.0001f));
            Tween.ManualUpdate(.75f);
            Assert.That(tr.localScale, Is.EqualTo(new Vector3(4, 2, 1)));
            Assert.That(tr.localPosition.z, Is.EqualTo(2f));
        }

        [Test]
        public void EveryFactoryExtensionStartsWithDo()
        {
            var methods = typeof(Tween).Assembly.GetExportedTypes().SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Where(m => m.IsDefined(typeof(ExtensionAttribute)) && (m.ReturnType == typeof(Tween) || m.ReturnType == typeof(Sequence)))
                .ToArray();
            Assert.IsNotEmpty(methods);
            foreach (var m in methods) Assert.That(m.Name, Does.StartWith("Do"));
        }
    }
}
