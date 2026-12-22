using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Unitween
{
    /// <summary>Закон изменения нормализованного времени. Back и Elastic допускают перелёт.</summary>
    public enum Ease
    {
        Linear,
        InSine, OutSine, InOutSine,
        InQuad, OutQuad, InOutQuad,
        InCubic, OutCubic, InOutCubic,
        InQuart, OutQuart, InOutQuart,
        InQuint, OutQuint, InOutQuint,
        InExpo, OutExpo, InOutExpo,
        InCirc, OutCirc, InOutCirc,
        InBack, OutBack, InOutBack,
        InElastic, OutElastic, InOutElastic,
        InBounce, OutBounce, InOutBounce
    }

    /// <summary>Чистая функция. Подходит для процедурного движения и предпросмотра в редакторе.</summary>
    public static class Easing
    {
        public static float Evaluate(Ease ease, float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            if (ease == Ease.Linear) return t;
            if (ease == Ease.OutQuad) return t * (2f - t);
            if (ease == Ease.InQuad) return t * t;
            if (ease == Ease.InOutSine) return (1f - Cos(PI * t)) * .5f;

            int index = (int)ease - 1;
            int curve = index / 3;
            switch (index % 3)
            {
                case 0: return In(curve, t);
                case 1: return 1f - In(curve, 1f - t);
                default: return t < .5f ? .5f * In(curve, t * 2f) : 1f - .5f * In(curve, 2f - t * 2f);
            }
        }

        private static float In(int curve, float t)
        {
            switch (curve)
            {
                case 0: return 1f - Cos(t * PI * .5f);
                case 1: return t * t;
                case 2: return t * t * t;
                case 3: return t * t * t * t;
                case 4: return t * t * t * t * t;
                case 5: return Pow(2f, 10f * (t - 1f));
                case 6: return 1f - Sqrt(1f - t * t);
                case 7: return t * t * (2.70158f * t - 1.70158f);
                case 8: return Pow(2f, 10f * (t - 1f)) * Cos((1f - t) * (2f * PI / .3f));
                case 9: return 1f - Bounce(1f - t);
                default: throw new ArgumentOutOfRangeException(nameof(curve));
            }
        }

        private static float Bounce(float t)
        {
            const float scale = 2.75f;
            if (t < 1f / scale) return scale * scale * t * t;
            float offset, height;
            if (t < 2f / scale) { offset = 1.5f; height = .75f; }
            else if (t < 2.5f / scale) { offset = 2.25f; height = .9375f; }
            else { offset = 2.625f; height = .984375f; }

            float x = scale * t - offset;
            return height + x * x;
        }
    }
}
