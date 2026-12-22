using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unitween.Tests
{
    public sealed class StressTests
    {
        [TearDown]
        public void TearDown()
        {
            Tween.KillAll();
            Assert.That(Tween.ActiveCount, Is.Zero);
        }

        [Test]
        public void RepeatedBatchesDoNotRegisterCompletedRoots()
        {
            int complete = 0;
            Action onFinish = () => complete++;
            for (int pass = 0; pass < 100; pass++)
            {
                for (int i = 0; i < 1000; i++)
                    Tween.Float(0, 1, .2f, _ => { }).SetUpdate(TweenUpdate.Manual).OnComplete(onFinish).Play();

                Tween.ManualUpdate(.1f);
                Tween.ManualUpdate(.1f);
                Assert.That(Tween.ActiveCount, Is.Zero);
            }
            Assert.That(complete, Is.EqualTo(100000));
        }

        [Test]
        public void MidTickFailureReleasesOnlyTheFaultingSlot()
        {
            int calls = 0;
            var bad = Tween.Float(0, 1, 1, _ =>
            {
                if (++calls == 2) throw new InvalidOperationException();
            }).SetUpdate(TweenUpdate.Manual).Play();
            var pending = bad.WaitAsync();
            var other = Tween.Delay(1).SetUpdate(TweenUpdate.Manual).Play();
            Tween.ManualUpdate(.1f);
            Tween.ManualUpdate(.1f);
            Assert.Throws<InvalidOperationException>(() => pending.GetAwaiter().GetResult());
            Assert.That(other.Elapsed, Is.EqualTo(.2f));
            Assert.That(Tween.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void CompletingInsideSetterDoesNotReenterIt()
        {
            float value = 0;
            bool setting = false;
            Tween self = default;
            self = Tween.Float(0, 1, 1, v =>
            {
                Assert.That(setting, Is.False);
                setting = true;
                value = v;
                if (v > .1f && v < .9f) self.Complete();
                setting = false;
            }).SetEase(Ease.Linear).SetUpdate(TweenUpdate.Manual).Play();
            Tween.ManualUpdate(.05f);
            Tween.ManualUpdate(.2f);
            Assert.That(self.IsAlive, Is.False);
            Assert.That(value, Is.EqualTo(1));
        }

        [Test]
        public void ContinuationMayImmediatelyReuseReturnedSlot()
        {
            Tween next = default;
            var first = Tween.Delay(.25f).SetUpdate(TweenUpdate.Manual).Play();
            var wait = first.WaitAsync();
            wait.GetAwaiter().OnCompleted(() =>
            {
                wait.GetAwaiter().GetResult();
                next = Tween.Delay(.25f).SetUpdate(TweenUpdate.Manual).Play();
            });

            Tween.ManualUpdate(.5f);
            Assert.That(first.IsAlive, Is.False);
            Assert.That(next.IsPlaying, Is.True);
            Assert.That(next.Elapsed, Is.Zero);
            Tween.ManualUpdate(.25f);
            Assert.That(next.IsAlive, Is.False);
        }

        [Test]
        public void ThrowingContinuationCannotCorruptPoolOrBlockOtherObservers()
        {
            var first = Tween.Delay(.1f).SetUpdate(TweenUpdate.Manual).Play();
            var other = first.WaitAsync();
            var throwing = first.WaitAsync();
            Tween next = default;
            throwing.GetAwaiter().OnCompleted(() =>
            {
                throwing.GetAwaiter().GetResult();
                next = Tween.Delay(1).Play();
                throw new InvalidOperationException("observer failed");
            });
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("InvalidOperationException: observer failed"));
            Tween.ManualUpdate(1);
            Assert.That(other.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            other.GetAwaiter().GetResult();
            var later = Tween.Delay(1).Play();
            Assert.That(next.IsPlaying && later.IsPlaying, Is.True);
            Assert.That(Tween.ActiveCount, Is.EqualTo(2));
        }

        [Test]
        public void WaiterRetainsTokenAndRejectsStaleOrPrematureReads()
        {
            using var source = new CancellationTokenSource();
            var owner = Tween.Delay(1).Play();
            var wait = owner.WaitAsync(source.Token);
            Assert.Throws<InvalidOperationException>(() => wait.GetAwaiter().GetResult());
            source.Cancel();
            Assert.That(wait.Status, Is.EqualTo(UniTaskStatus.Canceled));
            var error = Assert.Throws<OperationCanceledException>(() => wait.GetAwaiter().GetResult());
            Assert.That(error.CancellationToken, Is.EqualTo(source.Token));
            var next = Tween.Delay(2).Play();
            var current = next.WaitForStopAsync();
            Assert.Throws<InvalidOperationException>(() => wait.GetAwaiter().GetResult());
            Assert.That(current.Status, Is.EqualTo(UniTaskStatus.Pending));
            next.Kill();
            current.GetAwaiter().GetResult();
        }

        [Test]
        public void KillByTargetLeavesNewlySpawnedRootsAlone()
        {
            object key = new();
            Tween replacement = default;
            for (int i = 0; i < 300; i++) Tween.Delay(2).SetTarget(key).Play();
            Tween.Delay(1).SetTarget(key).OnKill(() => replacement = Tween.Delay(1)
                .SetUpdate(TweenUpdate.Manual).SetTarget(key).Play()).Play();
            Assert.That(Tween.Kill(key), Is.EqualTo(301));
            Assert.That(replacement.IsAlive, Is.True);
            Assert.That(Tween.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void MixingReusableSequenceAndStaleHandlesIsSafe()
        {
            int kills = 0;
            var nested = Tween.Sequence().Append(Tween.Delay(.1f)).OnKill(() => kills++);
            var parent = Tween.Sequence().Append(nested).SetUpdate(TweenUpdate.Manual).SetAutoKill(false);
            for (int i = 0; i < 50; i++)
            {
                parent.Restart().Play();
                Tween.ManualUpdate(.2f);
                Assert.That(parent.IsComplete, Is.True);
            }
            Assert.That(kills, Is.Zero);
            parent.Kill();
            Assert.That(kills, Is.EqualTo(1));
            var newRoot = Tween.Sequence();
            parent.Kill();
            nested.Kill();
            Assert.That(newRoot.IsAlive, Is.True);
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        [UnityTest]
        public IEnumerator WorkerTokenReturnsControlToMainThread() => UniTask.ToCoroutine(async () =>
        {
            using var source = new CancellationTokenSource();
            var tween = Tween.Delay(5).Play().Pause();
            var pending = tween.WaitAsync(source.Token);
            int thread = Thread.CurrentThread.ManagedThreadId;
            await UniTask.RunOnThreadPool(source.Cancel);
            Assert.That(await pending.SuppressCancellationThrow(), Is.True);
            Assert.That(Thread.CurrentThread.ManagedThreadId, Is.EqualTo(thread));
            Assert.That(tween.IsAlive, Is.False);
        });
#endif
    }
}
