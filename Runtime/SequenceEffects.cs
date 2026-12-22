using System;
using UnityEngine;

namespace Unitween
{
    /// <summary>Эффекты, которые можно запускать отдельно и вкладывать в другие последовательности.</summary>
    public static class SequenceEffects
    {
        /// <summary>Прыжок по параболе в мировых координатах. Высота отсчитывается от линии между концами.</summary>
        public static Sequence DoJump(this Transform target, Vector3 destination, float height, float duration)
        {
            // Четвёртый компонент хранит высоту. Интерполятору не требуется захватывать её в замыкание.
            var end = new Vector4(destination.x, destination.y, destination.z, height);
            var jump = Tween.Bind(target, t => (Vector4)t.position, (t, v) => t.position = v, end, duration,
                (a, b, t) =>
                {
                    var p = Vector4.LerpUnclamped(a, b, t);
                    p.y += 4f * b.w * t * (1f - t);
                    return p;
                });
            return Tween.Sequence().Append(jump.SetEase(Ease.Linear)).SetTarget(target);
        }

        /// <summary>Затухающее смещение в локальных координатах. Не меняет состояние UnityEngine.Random.</summary>
        public static Sequence DoShake(this Transform target, Vector3 strength, float duration, int vibrations = 8)
        {
            if (vibrations < 1) throw new ArgumentOutOfRangeException(nameof(vibrations));
            var amplitude = new Vector4(strength.x, strength.y, strength.z, vibrations);
            var shake = Tween.Bind(target, t => (Vector4)t.localPosition, (t, v) => t.localPosition = v,
                amplitude, duration, (origin, amount, t) =>
                {
                    if (t <= 0f || t >= 1f) return origin;
                    float a = t * amount.w * (2f * Mathf.PI);
                    float k = 1f - t;
                    return origin + new Vector4(
                        amount.x * Mathf.Sin(a),
                        amount.y * Mathf.Sin(a * 1.37f),
                        amount.z * Mathf.Sin(a * 1.71f), 0f) * k;
                });
            return Tween.Sequence().Append(shake.SetEase(Ease.Linear)).SetTarget(target);
        }
    }
}
