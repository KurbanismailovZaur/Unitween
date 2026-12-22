using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Unitween
{
    /// <summary>Общая шкала времени. Редактируется до старта или на паузе в нулевой позиции.</summary>
    public readonly struct Sequence : IDisposable
    {
        public Tween Playback { get; }
        internal Sequence(Tween tween) => Playback = tween;
        public static implicit operator Tween(Sequence sequence) => sequence.Playback;

        public bool IsAlive => Playback.IsAlive;
        public bool IsPlaying => Playback.IsPlaying;
        public bool IsComplete => Playback.IsComplete;
        public float Duration => Playback.Duration;
        public float Elapsed => Playback.Elapsed;
        public float Speed => Playback.Speed;

        private TimelineMotion Edit()
        {
            if (Playback.Root is not TimelineMotion node || node.Busy ||
                node.Started && (node.Playing || node.Elapsed != 0f))
                throw new InvalidOperationException("Edit before playback or pause and seek to zero first.");
            return node;
        }

        public Sequence Append(Tween child)
        {
            var node = Edit();
            node.Insert(node.Length, child);
            return this;
        }

        public Sequence Join(Tween child)
        {
            var node = Edit();
            node.Insert(node.LastStart, child);
            return this;
        }

        public Sequence Insert(float seconds, Tween child) { Edit().Insert(seconds, child); return this; }

        public Sequence AppendInterval(float duration)
        {
            var node = Edit();
            node.Add(node.Length, duration, null, null);
            return this;
        }

        public Sequence AppendCallback(Action callback) => InsertCallback(Edit().Length, callback);

        public Sequence InsertCallback(float seconds, Action callback)
        {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            Edit().Add(seconds, 0, null, callback);
            return this;
        }

        /// <summary>Меняет положение одного элемента, сохраняя абсолютное время остальных.</summary>
        public Sequence Move(Tween child, float seconds) { Edit().Edit(child, seconds); return this; }
        public Sequence Remove(Tween child) { Edit().Edit(child, null); return this; }

        public Sequence SetEase(Ease ease) { Playback.SetEase(ease); return this; }
        public Sequence SetEase(Func<float, float> ease) { Playback.SetEase(ease); return this; }
        public Sequence SetDelay(float seconds) { Playback.SetDelay(seconds); return this; }
        public Sequence SetLoops(int count, LoopMode mode = LoopMode.Restart) { Playback.SetLoops(count, mode); return this; }
        public Sequence SetSpeed(float speed) { Playback.SetSpeed(speed); return this; }
        public Sequence SetTarget(object target) { Playback.SetTarget(target); return this; }
        public Sequence SetLink(GameObject owner, LinkMode mode = LinkMode.KillOnDestroy) { Playback.SetLink(owner, mode); return this; }
        public Sequence SetUpdate(TweenUpdate update, bool unscaled = false) { Playback.SetUpdate(update, unscaled); return this; }
        public Sequence SetUpdate(bool unscaled) { Playback.SetUpdate(unscaled); return this; }
        public Sequence SetAutoKill(bool enabled) { Playback.SetAutoKill(enabled); return this; }
        public Sequence OnStart(Action action) { Playback.OnStart(action); return this; }
        public Sequence OnComplete(Action action) { Playback.OnComplete(action); return this; }
        public Sequence OnKill(Action action) { Playback.OnKill(action); return this; }
        public Sequence Pause() { Playback.Pause(); return this; }
        public Sequence Play() { Playback.Play(); return this; }
        public Sequence Reverse() { Playback.Reverse(); return this; }
        public Sequence Restart(bool backwards = false) { Playback.Restart(backwards); return this; }
        public Sequence Seek(float seconds, bool invokeCallbacks = false) { Playback.Seek(seconds, invokeCallbacks); return this; }
        public void Complete(bool invokeCallbacks = false) => Playback.Complete(invokeCallbacks);
        public void Kill(bool complete = false) => Playback.Kill(complete);
        public void Dispose() => Kill();
        public UniTask PlayAsync(CancellationToken cancellationToken = default) => Playback.PlayAsync(cancellationToken);
        public UniTask WaitAsync(CancellationToken cancellationToken = default) => Playback.WaitAsync(cancellationToken);
        public UniTask WaitAsync(CancelMode mode, CancellationToken cancellationToken = default) =>
            Playback.WaitAsync(mode, cancellationToken);
        public UniTask WaitForStopAsync(CancellationToken cancellationToken = default) => Playback.WaitForStopAsync(cancellationToken);
        public UniTask WaitForStopAsync(CancelMode mode, CancellationToken cancellationToken = default) =>
            Playback.WaitForStopAsync(mode, cancellationToken);
    }
}
