using UnityEngine;

namespace Unitween
{
    /// <summary>Анимации компонентов Unity. Владелец для SetLink и цель для KillTweens независимы.</summary>
    public static class UnityTweens
    {
        public static int KillTweens(this Object target, bool complete = false) => Tween.Kill(target, complete);

        public static Tween MoveTo(this Transform target, Vector3 position, float duration) =>
            Tween.Bind(target, t => t.position, (t, p) => t.position = p, position, duration);

        public static Tween LocalMoveTo(this Transform target, Vector3 position, float duration) =>
            Tween.Bind(target, t => t.localPosition, (t, p) => t.localPosition = p, position, duration);

        public static Tween MoveXTo(this Transform target, float x, float duration) =>
            Tween.Bind(target, t => t.position.x, (t, value) =>
            {
                var point = t.position;
                point.x = value;
                t.position = point;
            }, x, duration);

        public static Tween MoveYTo(this Transform target, float y, float duration) =>
            Tween.Bind(target, t => t.position.y, (t, value) =>
            {
                var point = t.position;
                point.y = value;
                t.position = point;
            }, y, duration);

        public static Tween MoveZTo(this Transform target, float z, float duration) =>
            Tween.Bind(target, t => t.position.z, (t, value) =>
            {
                var point = t.position;
                point.z = value;
                t.position = point;
            }, z, duration);

        public static Tween ScaleTo(this Transform target, float scale, float duration) =>
            ScaleTo(target, Vector3.one * scale, duration);

        public static Tween ScaleTo(this Transform target, Vector3 scale, float duration) =>
            Tween.Bind(target, t => t.localScale, (t, v) => t.localScale = v, scale, duration);

        public static Tween RotateTo(this Transform target, Quaternion rotation, float duration) =>
            Tween.Bind(target, t => t.rotation, (t, v) => t.rotation = v, rotation, duration);

        public static Tween LocalRotateTo(this Transform target, Quaternion rotation, float duration) =>
            Tween.Bind(target, t => t.localRotation, (t, v) => t.localRotation = v, rotation, duration);

        public static Tween LocalRotateTo(this Transform target, Vector3 eulerAngles, float duration) =>
            LocalRotateTo(target, Quaternion.Euler(eulerAngles), duration);

        public static Tween AnchorTo(this RectTransform target, Vector2 position, float duration) =>
            Tween.Bind(target, t => t.anchoredPosition, (t, v) => t.anchoredPosition = v, position, duration);

        public static Tween AnchorXTo(this RectTransform target, float x, float duration) =>
            Tween.Bind(target, t => t.anchoredPosition.x, (t, value) =>
            {
                var point = t.anchoredPosition;
                point.x = value;
                t.anchoredPosition = point;
            }, x, duration);

        public static Tween AnchorYTo(this RectTransform target, float y, float duration) =>
            Tween.Bind(target, t => t.anchoredPosition.y, (t, value) =>
            {
                var point = t.anchoredPosition;
                point.y = value;
                t.anchoredPosition = point;
            }, y, duration);

        public static Tween SizeTo(this RectTransform target, Vector2 size, float duration) =>
            Tween.Bind(target, t => t.sizeDelta, (t, v) => t.sizeDelta = v, size, duration);

        public static Tween FadeTo(this CanvasGroup target, float alpha, float duration) =>
            Tween.Bind(target, t => t.alpha, (t, v) => t.alpha = v, alpha, duration);

        public static Tween FadeTo(this AudioSource target, float volume, float duration) =>
            Tween.Bind(target, t => t.volume, (t, v) => t.volume = v, volume, duration);

        public static Tween ColorTo(this SpriteRenderer target, Color color, float duration) =>
            Tween.Bind(target, t => t.color, (t, v) => t.color = v, color, duration);

        public static Tween FadeTo(this SpriteRenderer target, float alpha, float duration) =>
            Tween.Bind(target, t => t.color.a, (t, v) =>
            {
                var color = t.color;
                color.a = v;
                t.color = color;
            }, alpha, duration);

        public static Tween FieldOfViewTo(this Camera target, float degrees, float duration) =>
            Tween.Bind(target, t => t.fieldOfView, (t, v) => t.fieldOfView = v, degrees, duration);

        public static Tween IntensityTo(this Light target, float intensity, float duration) =>
            Tween.Bind(target, t => t.intensity, (t, v) => t.intensity = v, intensity, duration);

        public static Tween MoveTo(this Rigidbody target, Vector3 position, float duration) =>
            BodyMotion<Rigidbody, Vector3>.Create(target, t => t.position, (t, p) => t.MovePosition(p), position, duration);

        public static Tween MoveTo(this Rigidbody2D target, Vector2 position, float duration) =>
            BodyMotion<Rigidbody2D, Vector2>.Create(target, t => t.position, (t, p) => t.MovePosition(p), position, duration);
    }
}
