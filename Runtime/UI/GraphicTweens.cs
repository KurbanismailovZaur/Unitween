using UnityEngine;
using UnityEngine.UI;

namespace Unitween
{
    public static class GraphicTweens
    {
        public static Tween DoAlpha(this Graphic target, float alpha, float duration) =>
            Tween.Bind(target, t => t.color.a, (t, v) =>
            {
                var color = t.color;
                color.a = v;
                t.color = color;
            }, alpha, duration);

        public static Tween DoColor(this Graphic target, Color color, float duration) =>
            Tween.Bind(target, t => t.color, (t, v) => t.color = v, color, duration);

        public static Tween DoFillAmount(this Image target, float amount, float duration) =>
            Tween.Bind(target, t => t.fillAmount, (t, v) => t.fillAmount = v, amount, duration);

        public static Tween DoValue(this Slider target, float value, float duration) =>
            Tween.Bind(target, t => t.value, (t, v) => t.value = v, value, duration);

        public static Tween DoNormalizedPosition(this ScrollRect target, Vector2 position, float duration) =>
            Tween.Bind(target, t => t.normalizedPosition, (t, v) => t.normalizedPosition = v, position, duration);

        /// <summary>Короткие горизонтальные смещения с мерцанием. Исходная прозрачность сохраняется.</summary>
        public static Sequence DoGlitch(this Graphic target, float distance, float duration)
        {
            var shift = Tween.Bind(target.rectTransform, t => t.anchoredPosition, (t, v) => t.anchoredPosition = v,
                Vector2.right * distance, duration, (origin, delta, t) => origin + delta * Distortion(t)).SetEase(Ease.Linear);
            var flicker = Tween.Bind(target, t => t.color.a, (t, v) =>
            {
                var color = t.color;
                color.a = v;
                t.color = color;
            }, 0f, duration, (alpha, _, t) => alpha * (1f - .6f * Mathf.Abs(Distortion(t)))).SetEase(Ease.Linear);
            return Tween.Sequence().Append(shift).Join(flicker).SetTarget(target);
        }

        private static float Distortion(float time)
        {
            if (time <= 0f || time >= 1f) return 0f;
            return Mathf.FloorToInt(time * 16f) switch
            {
                1 or 9 => 1f,
                2 or 5 or 12 => -.75f,
                3 or 8 or 13 => .4f,
                6 or 10 => -.25f,
                _ => 0f
            };
        }
    }
}
