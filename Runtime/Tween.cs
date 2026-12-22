using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Unitween
{
    /// <summary>Дескриптор одного запуска. Старые копии не управляют новым пользователем того же места в пуле.</summary>
    public readonly partial struct Tween : IEquatable<Tween>, IDisposable
    {
        private readonly Motion _motion;
        internal readonly ulong Id;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Tween(Motion motion)
        {
            _motion = motion;
            Id = motion.Id;
        }

        internal Motion Node => IsAlive ? _motion : null;
        internal Motion Root
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Id != 0 && _motion.Id == Id && _motion.Parent == null ? _motion : null;
        }

        public bool IsAlive => Id != 0 && _motion.Id == Id;
        public bool IsPlaying => Root is { Playing: true };
        public bool IsComplete => Node is { Ended: true };
        public float Duration => Node?.Duration ?? 0f;
        public float Elapsed => Node?.Elapsed ?? 0f;
        public float Speed => Node?.Speed ?? 0f;

        public bool Equals(Tween other) => Id == other.Id;
        public override bool Equals(object obj) => obj is Tween other && Equals(other);
        public override int GetHashCode() => Id.GetHashCode();
        public static bool operator ==(Tween a, Tween b) => a.Equals(b);
        public static bool operator !=(Tween a, Tween b) => !a.Equals(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Motion Configure()
        {
            var node = Root ?? throw new InvalidOperationException("Expected a live, independent tween.");
            if (node.Busy || node.Started || node.Playing || node.Elapsed != 0f)
                throw new InvalidOperationException("Configure the tween before it starts.");
            return node;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Tween SetEase(Ease ease, float overshoot = 1.70158f)
        {
            var node = Configure();
            node.Ease = ease;
            node.Overshoot = overshoot;
            node.CustomEase = null;
            return this;
        }

        public Tween SetEase(Func<float, float> ease)
        {
            Configure().CustomEase = ease ?? throw new ArgumentNullException(nameof(ease));
            return this;
        }

        public Tween SetEase(AnimationCurve curve) => SetEase(curve.Evaluate);

        /// <summary>Начальное значение. Только явный applyImmediately записывает его при настройке.</summary>
        public Tween From<T>(T from, bool applyImmediately = false)
        {
            if (Configure() is not ValueMotion<T> node) throw new InvalidOperationException("Wrong start value type.");
            node.LiveStart = null;
            try { node.Capture(from, applyImmediately); }
            catch { Kill(); throw; }
            return this;
        }

        public Tween SetDelay(float seconds)
        {
            Motion.CheckSeconds(seconds, nameof(seconds));
            Configure().Delay = seconds;
            return this;
        }

        public Tween SetLoops(int count, LoopMode mode = LoopMode.Restart)
        {
            var node = Configure();
            if (count < -1 || count == 0 || count == -1 && node.Length == 0f)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (mode == LoopMode.Incremental && node is TimelineMotion)
                throw new ArgumentException("Incremental loops require a value tween.", nameof(mode));
            if (node.PrimeEnd && count == -1)
                throw new InvalidOperationException("An infinite tween has no end.");
            node.Loops = count;
            node.LoopMode = mode;
            return this;
        }

        public Tween SetUpdate(bool unscaled) => SetUpdate(TweenUpdate.Update, unscaled);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Tween SetUpdate(TweenUpdate update, bool unscaled = false)
        {
            if (Root is { } node)
            {
                Scheduler.Schedule(node, update);
                node.Unscaled = unscaled;
            }
            return this;
        }

        public Tween SetSpeed(float speed)
        {
            Motion.CheckSeconds(speed, nameof(speed));
            if (Root is { } node) node.Speed = speed;
            return this;
        }

        public Tween SetAutoKill(bool enabled)
        {
            if (Root is { } node) node.AutoKill = enabled;
            return this;
        }

        public Tween SetTarget(object target)
        {
            if (Root is { } node) node.Target = target;
            return this;
        }

        public Tween SetLink(GameObject owner, LinkMode mode = LinkMode.KillOnDestroy)
        {
            if (!owner) throw new ArgumentNullException(nameof(owner));
            if (Root is { } node)
            {
                node.Link = owner;
                node.LinkMode = mode;
            }
            return this;
        }

        public Tween OnStart(Action action) { Configure().OnStart += action; return this; }
        public Tween OnComplete(Action action) { Configure().OnComplete += action; return this; }
        public Tween OnKill(Action action) { Configure().OnKill += action; return this; }

        public Tween Pause() { if (Root is { } node) node.Playing = false; return this; }

        /// <summary>Запускает или возобновляет корень. Повторный вызов не дублирует регистрацию.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Tween Play()
        {
            var node = Root;
            if (node == null || node.Ended || node.Playing) return this;
            if (node.PrimeEnd && float.IsInfinity(node.Duration))
                throw new InvalidOperationException("Backwards playback requires a finite duration.");
            if (node.Clock == null) Scheduler.Register(node);
            node.Playing = true;
            if (node.PrimeEnd && (ReferenceEquals(node.Link, null) || node.CanTick()))
                node.PrimeBackwards();
            return this;
        }

        public Tween Reverse()
        {
            if (Root is { } node)
            {
                if (!node.Started && node.Elapsed == 0f && !node.Busy)
                {
                    bool playing = node.Playing;
                    node.Restart(!node.Backward);
                    if (playing) Play();
                }
                else
                {
                    node.Backward = !node.Backward;
                    node.Ended = false;
                }
            }
            return this;
        }

        /// <summary>Подготовить повтор. Для запуска вызовите Play().</summary>
        public Tween Restart(bool backwards = false) { Root?.Restart(backwards); return this; }
        public Tween Seek(float seconds, bool invokeCallbacks = false) { Root?.Seek(seconds, invokeCallbacks); return this; }
        public void Complete(bool invokeCallbacks = false) => Root?.Complete(invokeCallbacks);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Kill(bool complete = false) => Root?.Kill(complete);
        public void Dispose() => Kill();

        public UniTask WaitAsync(CancellationToken cancellationToken = default) => WaitAsync(CancelMode.Kill, cancellationToken);

        /// <summary>При Kill ожидающий получает отмену. У каждого наблюдателя отдельный UniTask.</summary>
        public UniTask WaitAsync(CancelMode mode, CancellationToken cancellationToken = default) =>
            Observe(false, mode, cancellationToken);

        /// <summary>Продолжить и при внешнем Kill. Отмена собственного токена по-прежнему отменяет ожидание.</summary>
        public UniTask WaitForStopAsync(CancellationToken cancellationToken = default) =>
            Observe(true, CancelMode.Kill, cancellationToken);

        public UniTask WaitForStopAsync(CancelMode mode, CancellationToken cancellationToken = default) =>
            Observe(true, mode, cancellationToken);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private UniTask Observe(bool acceptKill, CancelMode mode, CancellationToken token)
        {
            var node = Node;
            if (node == null || node.Ended) return token.IsCancellationRequested ? UniTask.FromCanceled(token) : UniTask.CompletedTask;
            if (node.Parent != null) throw new InvalidOperationException("Await the root sequence.");
            return Waiter.Add(node, acceptKill, mode, token);
        }
    }
}
