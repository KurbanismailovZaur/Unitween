using UnityEngine;

namespace Unitween
{
    /// <summary>Затухающие импульсы. После последней полуволны возвращают исходное значение.</summary>
    public static class PunchTweens
    {
        public static Sequence DoPunchLocalScale(this Transform target, Vector3 offset, float duration,
            int vibrations = 8, float elasticity = .5f) =>
            Punch<Vector3>(Tween.Bind(target, t => t.localScale, (t, v) => t.localScale = v,
                offset, duration, (a, b, t) => a + b * t), vibrations, elasticity);

        public static Sequence DoPunchLocalEulerAngles(this Transform target, Vector3 degrees, float duration,
            int vibrations = 8, float elasticity = .5f) =>
            Punch<Vector3>(Tween.Bind(target, t => t.localEulerAngles, (t, v) => t.localEulerAngles = v,
                degrees, duration, (a, b, t) => a + b * t), vibrations, elasticity);

        public static Sequence DoPunchLocalPosition(this Transform target, Vector3 offset, float duration,
            int vibrations = 8, float elasticity = .5f) =>
            Punch<Vector3>(Tween.Bind(target, t => t.localPosition, (t, v) => t.localPosition = v,
                offset, duration, (a, b, t) => a + b * t), vibrations, elasticity);

        public static Sequence DoPunchAnchoredPosition(this RectTransform target, Vector2 offset, float duration,
            int vibrations = 8, float elasticity = .5f) =>
            Punch<Vector2>(Tween.Bind(target, t => t.anchoredPosition, (t, v) => t.anchoredPosition = v,
                offset, duration, (a, b, t) => a + b * t), vibrations, elasticity);

        private static Sequence Punch<T>(Tween tween, int vibrations, float elasticity)
        {
            var node = (ValueMotion<T>)tween.Node;
            node.Vibrations = Mathf.Max(1, vibrations);
            node.Elasticity = Mathf.Clamp01(elasticity);
            return Tween.Sequence().Append(tween.SetEase(Ease.Linear)).SetTarget(node.Target);
        }
    }
}
