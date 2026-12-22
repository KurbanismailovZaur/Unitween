using UnityEngine;
using UnityEngine.UI;

namespace Unitween
{
    public static class GraphicTweens
    {
        public static Tween FadeTo(this Graphic target, float alpha, float duration) =>
            Tween.Bind(target, t => t.color.a, (t, v) =>
            {
                var color = t.color;
                color.a = v;
                t.color = color;
            }, alpha, duration);

        public static Tween ColorTo(this Graphic target, Color color, float duration) =>
            Tween.Bind(target, t => t.color, (t, v) => t.color = v, color, duration);

        public static Tween FillTo(this Image target, float amount, float duration) =>
            Tween.Bind(target, t => t.fillAmount, (t, v) => t.fillAmount = v, amount, duration);

        public static Tween ValueTo(this Slider target, float value, float duration) =>
            Tween.Bind(target, t => t.value, (t, v) => t.value = v, value, duration);

        public static Tween ScrollTo(this ScrollRect target, Vector2 position, float duration) =>
            Tween.Bind(target, t => t.normalizedPosition, (t, v) => t.normalizedPosition = v, position, duration);
    }
}
