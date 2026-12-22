using System;
using System.Runtime.CompilerServices;

namespace Unitween
{
    public readonly partial struct Tween
    {
        /// <summary>Фиксированные начало и конец. Удобно для нормализованного прогресса.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Tween Float(float from, float to, float duration, Action<float> apply)
        {
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            var motion = Pool<FloatMotion>.Rent(duration);
            motion.Setter = apply;
            motion.Start = from;
            motion.End = to;
            motion.Captured = true;
            return new Tween(motion);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Tween To(Func<float> read, Action<float> write, float to, float duration)
        {
            if (read == null) throw new ArgumentNullException(nameof(read));
            if (write == null) throw new ArgumentNullException(nameof(write));
            var motion = Pool<FloatMotion>.Rent(duration);
            motion.Getter = read;
            motion.Setter = write;
            motion.End = to;
            return new Tween(motion);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Tween Value<T>(T from, T to, float duration, Action<T> apply,
            Func<T, T, float, T> interpolate = null)
        {
            var motion = Create(duration, apply, interpolate);
            motion.Capture(from, false);
            motion.End = to;
            return new Tween(motion);
        }

        /// <summary>Начало считывается один раз при первом достижении твина, включая запуск в цепочке.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Tween To<T>(Func<T> read, Action<T> write, T to, float duration,
            Func<T, T, float, T> interpolate = null)
        {
            if (read == null) throw new ArgumentNullException(nameof(read));
            var motion = Create(duration, write, interpolate);
            motion.Getter = read;
            motion.End = to;
            return new Tween(motion);
        }

        /// <summary>Начало фиксируется при старте. Цель вычисляется при каждом обновлении.</summary>
        public static Tween Follow<T>(Func<T> read, Action<T> write, Func<T> destination, float duration,
            Func<T, T, float, T> interpolate = null)
        {
            if (read == null) throw new ArgumentNullException(nameof(read));
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            var motion = Create(duration, write, interpolate);
            motion.Getter = read;
            motion.LiveEnd = destination;
            return new Tween(motion);
        }

        /// <summary>Оба конца пересчитываются на каждом шаге. Для обычного движения используйте To или Follow.</summary>
        public static Tween Dynamic<T>(Func<T> from, Func<T> to, float duration, Action<T> apply,
            Func<T, T, float, T> interpolate = null)
        {
            if (from == null) throw new ArgumentNullException(nameof(from));
            if (to == null) throw new ArgumentNullException(nameof(to));
            var motion = Create(duration, apply, interpolate);
            motion.LiveStart = from;
            motion.LiveEnd = to;
            return new Tween(motion);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static DelegateMotion<T> Create<T>(float duration, Action<T> apply, Func<T, T, float, T> interpolate)
        {
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            interpolate ??= Interpolation<T>.Get();
            var motion = Pool<DelegateMotion<T>>.Rent(duration);
            motion.Setter = apply;
            motion.Interpolate = interpolate;
            return motion;
        }

        /// <summary>Привязка свойства без захвата объекта в замыкание. Объект становится целью Kill.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Tween Bind<TTarget, T>(TTarget target, Func<TTarget, T> read, Action<TTarget, T> write,
            T to, float duration, Func<T, T, float, T> interpolate = null) where TTarget : class
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (read == null) throw new ArgumentNullException(nameof(read));
            if (write == null) throw new ArgumentNullException(nameof(write));
            interpolate ??= Interpolation<T>.Get();
            var motion = Pool<PropertyMotion<TTarget, T>>.Rent(duration);
            motion.Instance = target;
            motion.Target = target;
            motion.Getter = read;
            motion.Setter = write;
            motion.Interpolate = interpolate;
            motion.End = to;
            return new Tween(motion);
        }

        public static Tween Delay(float seconds, Action callback = null, bool unscaled = false)
        {
            var timer = Pool<TimerMotion>.Rent(seconds);
            timer.OnComplete = callback;
            timer.Unscaled = unscaled;
            return new Tween(timer);
        }

        public static Sequence Sequence()
        {
            var motion = Pool<TimelineMotion>.Rent(0);
            motion.Ease = Ease.Linear;
            return new Sequence(new Tween(motion));
        }

        public static int ActiveCount => Scheduler.Count;
        public static void ManualUpdate(float deltaTime) => Scheduler.Manual(deltaTime, deltaTime);
        public static void ManualUpdate(float deltaTime, float unscaledDeltaTime) => Scheduler.Manual(deltaTime, unscaledDeltaTime);

        public static int Kill(object target, bool complete = false) =>
            target == null ? 0 : Scheduler.StopAll(target, complete);

        public static int KillAll(bool complete = false) => Scheduler.StopAll(null, complete);
    }
}
