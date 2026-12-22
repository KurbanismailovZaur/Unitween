using UnityEngine;

namespace Unitween
{
    /// <summary>Анимации компонентов Unity. Владелец для SetLink и цель для KillTweens независимы.</summary>
    public static class UnityTweens
    {
        public static int KillTweens(this Object target, bool complete = false) => Tween.Kill(target, complete);

        public static Tween DoPosition(this Transform target, Vector3 position, float duration) =>
            Tween.Bind(target, t => t.position, (t, p) => t.position = p, position, duration);

        public static Tween DoLocalPosition(this Transform target, Vector3 position, float duration) =>
            Tween.Bind(target, t => t.localPosition, (t, p) => t.localPosition = p, position, duration);

        public static Tween DoPositionX(this Transform target, float x, float duration) =>
            Tween.Bind(target, t => t.position.x, (t, value) =>
            {
                var point = t.position;
                point.x = value;
                t.position = point;
            }, x, duration);

        public static Tween DoPositionY(this Transform target, float y, float duration) =>
            Tween.Bind(target, t => t.position.y, (t, value) =>
            {
                var point = t.position;
                point.y = value;
                t.position = point;
            }, y, duration);

        public static Tween DoPositionZ(this Transform target, float z, float duration) =>
            Tween.Bind(target, t => t.position.z, (t, value) =>
            {
                var point = t.position;
                point.z = value;
                t.position = point;
            }, z, duration);

        public static Tween DoLocalPositionX(this Transform target, float x, float duration) =>
            Tween.Bind(target, t => t.localPosition.x, (t, value) =>
            {
                var point = t.localPosition;
                point.x = value;
                t.localPosition = point;
            }, x, duration);

        public static Tween DoLocalPositionY(this Transform target, float y, float duration) =>
            Tween.Bind(target, t => t.localPosition.y, (t, value) =>
            {
                var point = t.localPosition;
                point.y = value;
                t.localPosition = point;
            }, y, duration);

        public static Tween DoLocalPositionZ(this Transform target, float z, float duration) =>
            Tween.Bind(target, t => t.localPosition.z, (t, value) =>
            {
                var point = t.localPosition;
                point.z = value;
                t.localPosition = point;
            }, z, duration);

        public static Tween DoLocalScaleX(this Transform target, float x, float duration) =>
            Tween.Bind(target, t => t.localScale.x, (t, value) =>
            {
                var point = t.localScale;
                point.x = value;
                t.localScale = point;
            }, x, duration);

        public static Tween DoLocalScaleY(this Transform target, float y, float duration) =>
            Tween.Bind(target, t => t.localScale.y, (t, value) =>
            {
                var point = t.localScale;
                point.y = value;
                t.localScale = point;
            }, y, duration);

        public static Tween DoLocalScaleZ(this Transform target, float z, float duration) =>
            Tween.Bind(target, t => t.localScale.z, (t, value) =>
            {
                var point = t.localScale;
                point.z = value;
                t.localScale = point;
            }, z, duration);

        public static Tween DoLocalScale(this Transform target, float scale, float duration) =>
            DoLocalScale(target, Vector3.one * scale, duration);

        public static Tween DoLocalScale(this Transform target, Vector3 scale, float duration) =>
            Tween.Bind(target, t => t.localScale, (t, v) => t.localScale = v, scale, duration);

        public static Tween DoRotation(this Transform target, Quaternion rotation, float duration) =>
            Tween.Bind(target, t => t.rotation, (t, v) => t.rotation = v, rotation, duration);

        public static Tween DoLocalRotation(this Transform target, Quaternion rotation, float duration) =>
            Tween.Bind(target, t => t.localRotation, (t, v) => t.localRotation = v, rotation, duration);

        // Углы интерполируются как числа. Для кратчайшего поворота используйте DoRotation.
        public static Tween DoEulerAngles(this Transform target, Vector3 eulerAngles, float duration) =>
            Tween.Bind(target, t => t.eulerAngles, (t, v) => t.eulerAngles = v, eulerAngles, duration);

        public static Tween DoLocalEulerAngles(this Transform target, Vector3 eulerAngles, float duration) =>
            Tween.Bind(target, t => t.localEulerAngles, (t, v) => t.localEulerAngles = v, eulerAngles, duration);

        public static Tween DoAnchoredPosition(this RectTransform target, Vector2 position, float duration) =>
            Tween.Bind(target, t => t.anchoredPosition, (t, v) => t.anchoredPosition = v, position, duration);

        public static Tween DoAnchoredPositionX(this RectTransform target, float x, float duration) =>
            Tween.Bind(target, t => t.anchoredPosition.x, (t, value) =>
            {
                var point = t.anchoredPosition;
                point.x = value;
                t.anchoredPosition = point;
            }, x, duration);

        public static Tween DoAnchoredPositionY(this RectTransform target, float y, float duration) =>
            Tween.Bind(target, t => t.anchoredPosition.y, (t, value) =>
            {
                var point = t.anchoredPosition;
                point.y = value;
                t.anchoredPosition = point;
            }, y, duration);

        public static Tween DoSizeDelta(this RectTransform target, Vector2 size, float duration) =>
            Tween.Bind(target, t => t.sizeDelta, (t, v) => t.sizeDelta = v, size, duration);

        public static Tween DoAlpha(this CanvasGroup target, float alpha, float duration) =>
            Tween.Bind(target, t => t.alpha, (t, v) => t.alpha = v, alpha, duration);

        public static Tween DoVolume(this AudioSource target, float volume, float duration) =>
            Tween.Bind(target, t => t.volume, (t, v) => t.volume = v, volume, duration);

        public static Tween DoColor(this SpriteRenderer target, Color color, float duration) =>
            Tween.Bind(target, t => t.color, (t, v) => t.color = v, color, duration);

        public static Tween DoAlpha(this SpriteRenderer target, float alpha, float duration) =>
            Tween.Bind(target, t => t.color.a, (t, v) =>
            {
                var color = t.color;
                color.a = v;
                t.color = color;
            }, alpha, duration);

        public static Tween DoFieldOfView(this Camera target, float degrees, float duration) =>
            Tween.Bind(target, t => t.fieldOfView, (t, v) => t.fieldOfView = v, degrees, duration);

        public static Tween DoIntensity(this Light target, float intensity, float duration) =>
            Tween.Bind(target, t => t.intensity, (t, v) => t.intensity = v, intensity, duration);

        public static Tween DoPosition(this Rigidbody target, Vector3 position, float duration) =>
            BodyMotion<Rigidbody, Vector3>.Create(target, t => t.position, (t, p) => t.MovePosition(p), position, duration);

        public static Tween DoPosition(this Rigidbody2D target, Vector2 position, float duration) =>
            BodyMotion<Rigidbody2D, Vector2>.Create(target, t => t.position, (t, p) => t.MovePosition(p), position, duration);
    }
}
