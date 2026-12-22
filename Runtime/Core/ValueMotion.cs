using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Unitween
{
    internal abstract class ValueMotion<T> : Motion
    {
        internal T Start, End;
        internal Func<T, T, float, T> Interpolate;
        internal Func<T> LiveStart, LiveEnd;
        internal bool Captured;
        internal int Vibrations;
        internal float Elasticity;

        internal void Capture(T value, bool apply)
        {
            Start = value;
            Captured = true;
            if (apply) Write(value);
        }

        protected abstract T Read();
        protected abstract void Write(T value);

        protected override void Apply(float from, float to, bool events, bool enter)
        {
            if (Captured && Vibrations == 0 && LiveStart == null && LiveEnd == null)
            {
                Write(Interpolate(Start, End, to));
                return;
            }
            if (!Captured)
            {
                if (LiveStart == null) Start = Read();
                Captured = true;
            }
            if (Vibrations > 0)
            {
                // Возвращаемся точно в начало. Обратные полуволны ограничены упругостью.
                if (to <= 0f || to >= 1f) { Write(Start); return; }
                float wave = Mathf.Sin(to * Mathf.PI * Vibrations);
                to = wave * (wave < 0 ? Elasticity : 1f) * (1f - to);
            }

            var a = LiveStart == null ? Start : LiveStart();
            var b = LiveEnd == null ? End : LiveEnd();
            Write(Interpolate(a, b, to));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void Clear()
        {
            Start = End = default;
            Interpolate = null;
            if (LiveStart != null) LiveStart = null;
            if (LiveEnd != null) LiveEnd = null;
            Captured = false;
            Vibrations = 0;
        }
    }

    // Для частого числового канала не нужен дополнительный вызов делегата интерполяции.
    internal sealed class FloatMotion : ValueMotion<float>
    {
        internal Func<float> Getter;
        internal Action<float> Setter;

        protected override float Read() => Getter();
        protected override void Write(float value) => Setter(value);

        protected override void Apply(float from, float to, bool events, bool enter)
        {
            if (!Captured)
            {
                Start = Getter();
                Captured = true;
            }
            Setter(Start + (End - Start) * to);
        }

        protected override void Recycle()
        {
            Getter = null;
            Setter = null;
            Captured = false;
            Pool<FloatMotion>.Return(this);
        }
    }

    internal sealed class DelegateMotion<T> : ValueMotion<T>
    {
        internal Func<T> Getter;
        internal Action<T> Setter;

        protected override T Read() => Getter();
        protected override void Write(T value) => Setter(value);

        protected override void Recycle()
        {
            Clear();
            Getter = null;
            Setter = null;
            Pool<DelegateMotion<T>>.Return(this);
        }
    }

    // Встроенные свойства работают через статические функции без замыканий.
    internal sealed class PropertyMotion<TTarget, T> : ValueMotion<T> where TTarget : class
    {
        internal TTarget Instance;
        internal Func<TTarget, T> Getter;
        internal Action<TTarget, T> Setter;

        protected override T Read() => Getter(Instance);
        protected override void Write(T value) => Setter(Instance, value);

        protected override void Recycle()
        {
            Clear();
            Instance = null;
            Getter = null;
            Setter = null;
            Pool<PropertyMotion<TTarget, T>>.Return(this);
        }
    }

    // MovePosition передаёт координату физике. position изменится только после следующей симуляции.
    internal sealed class BodyMotion<TBody, T> : ValueMotion<T> where TBody : class
    {
        internal TBody Body;
        internal T Requested;
        private Func<TBody, T> _read;
        private Action<TBody, T> _move;

        internal static Tween Create(TBody body, Func<TBody, T> read, Action<TBody, T> move, T end, float duration)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            var motion = Pool<BodyMotion<TBody, T>>.Rent(duration);
            motion.Body = body;
            motion.Target = body;
            motion._read = read;
            motion._move = move;
            motion.Interpolate = Interpolation<T>.Get();
            motion.End = end;
            return new Tween(motion).SetUpdate(TweenUpdate.FixedUpdate);
        }

        protected override T Read() =>
            Parent != null && Delay == 0 && Parent.PreviousMove(this, out T position) ? position : _read(Body);

        protected override void Write(T value)
        {
            Requested = value;
            _move(Body, value);
            Parent?.RememberMove(this);
        }

        protected override void Recycle()
        {
            Clear();
            Body = null;
            Requested = default;
            _read = null;
            _move = null;
            Pool<BodyMotion<TBody, T>>.Return(this);
        }
    }

    internal sealed class TimerMotion : Motion
    {
        protected override void Apply(float from, float to, bool events, bool enter) { }
        protected override void Recycle() => Pool<TimerMotion>.Return(this);
    }
}
