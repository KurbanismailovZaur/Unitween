using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Unitween
{
    /// <summary>Интерполяция без запуска, владельца и побочных эффектов движка анимаций.</summary>
    public readonly struct TweenCurve<T>
    {
        public readonly T From;
        public readonly T To;
        public readonly Ease Ease;
        private readonly Func<T, T, float, T> _interpolate;

        public TweenCurve(T from, T to, Ease ease = Ease.Linear, Func<T, T, float, T> interpolate = null)
        {
            From = from;
            To = to;
            Ease = ease;
            _interpolate = interpolate ?? Interpolation<T>.Get();
        }

        public T Evaluate(float normalizedTime) => _interpolate(From, To, Easing.Evaluate(Ease, normalizedTime));

        public Tween Create(float duration, Action<T> apply) =>
            Tween.Value(From, To, duration, apply, _interpolate).SetEase(Ease);
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class Interpolation<T>
    {
        private static readonly Func<T, T, float, T> Default = Resolve();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Func<T, T, float, T> Get() => Default ??
            throw new NotSupportedException($"Provide an interpolator for {typeof(T).Name}.");

        // Выбор выполняется один раз для каждого типа. Значения в кадре не упаковываются.
        private static Func<T, T, float, T> Resolve()
        {
            if (typeof(T) == typeof(float)) return Cast<float>(Mathf.LerpUnclamped);
            if (typeof(T) == typeof(Vector2)) return Cast<Vector2>(Vector2.LerpUnclamped);
            if (typeof(T) == typeof(Vector3)) return Cast<Vector3>(Vector3.LerpUnclamped);
            if (typeof(T) == typeof(Vector4)) return Cast<Vector4>(Vector4.LerpUnclamped);
            if (typeof(T) == typeof(Quaternion)) return Cast<Quaternion>(Quaternion.SlerpUnclamped);
            if (typeof(T) == typeof(Color)) return Cast<Color>(Color.LerpUnclamped);
            if (typeof(T) == typeof(Color32)) return Cast<Color32>(Color32.LerpUnclamped);
            if (typeof(T) == typeof(double)) return Cast<double>((a, b, t) => a + (b - a) * t);
            if (typeof(T) == typeof(int)) return Cast<int>((a, b, t) =>
                (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, Math.Round(a + ((double)b - a) * t))));
            if (typeof(T) == typeof(Rect)) return Cast<Rect>((a, b, t) => new Rect(
                Vector2.LerpUnclamped(a.position, b.position, t), Vector2.LerpUnclamped(a.size, b.size, t)));
            return null;
        }

        private static Func<T, T, float, T> Cast<TValue>(Func<TValue, TValue, float, TValue> value) =>
            (Func<T, T, float, T>)(object)value;
    }
}
