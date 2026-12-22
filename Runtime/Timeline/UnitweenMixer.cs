using UnityEngine;
using UnityEngine.Playables;

namespace Unitween.Timeline
{
    internal sealed class UnitweenMixer : PlayableBehaviour
    {
        private Transform _target;
        private RectTransform _rect;
        private CanvasGroup _group;
        private Vector3 _position, _scale;
        private Quaternion _rotation;
        private Vector2 _anchor;
        private float _alpha;
        private int _written;

        private void Bind(Transform target)
        {
            Restore();
            _target = target;
            if (!target) return;
            _position = target.localPosition;
            _scale = target.localScale;
            _rotation = target.localRotation;
            _rect = target as RectTransform;
            if (_rect) _anchor = _rect.anchoredPosition;
            if (target.TryGetComponent(out _group)) _alpha = _group.alpha;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var target = playerData as Transform;
            if (_target != target) Bind(target);
            if (!_target) return;

            Vector3 position = default, scale = default;
            Vector2 anchor = default;
            Quaternion rotation = _rotation;
            float wp = 0, ws = 0, wr = 0, wa = 0, wc = 0, alpha = 0;
            int active = 0;
            for (int i = 0; i < playable.GetInputCount(); i++)
            {
                float weight = playable.GetInputWeight(i);
                if (weight <= 0) continue;
                var input = (ScriptPlayable<ClipData>)playable.GetInput(i);
                var clip = input.GetBehaviour().Asset;
                if (!clip) continue;
                float t = clip.Evaluate((float)(input.GetTime() / input.GetDuration()));
                active |= 1 << (int)clip.channel;
                switch (clip.channel)
                {
                    case TweenChannel.LocalPosition:
                        position += weight * Vector3.LerpUnclamped(clip.fromBinding ? _position : clip.from, clip.to, t);
                        wp += weight;
                        break;
                    case TweenChannel.LocalScale:
                        scale += weight * Vector3.LerpUnclamped(clip.fromBinding ? _scale : clip.from, clip.to, t);
                        ws += weight;
                        break;
                    case TweenChannel.LocalRotation:
                        var value = Quaternion.SlerpUnclamped(clip.fromBinding ? _rotation : Quaternion.Euler(clip.from),
                            Quaternion.Euler(clip.to), t);
                        wr += weight;
                        rotation = Quaternion.Slerp(rotation, value, weight / wr);
                        break;
                    case TweenChannel.AnchoredPosition:
                        anchor += weight * Vector2.LerpUnclamped(clip.fromBinding ? _anchor : (Vector2)clip.from, clip.to, t);
                        wa += weight;
                        break;
                    case TweenChannel.CanvasAlpha:
                        alpha += weight * Mathf.LerpUnclamped(clip.fromBinding ? _alpha : clip.from.x, clip.to.x, t);
                        wc += weight;
                        break;
                }
            }

            // Timeline автоматически делает кроссфейд соседних клипов. Разные каналы смешивать нельзя.
            if ((active & (active - 1)) != 0)
            {
                if (wp > 0) { position /= wp; wp = 1; }
                if (ws > 0) { scale /= ws; ws = 1; }
                if (wr > 0) wr = 1;
                if (wa > 0) { anchor /= wa; wa = 1; }
                if (wc > 0) { alpha /= wc; wc = 1; }
            }

            // При перемотке в пробел возвращаем исходное значение один раз, не трогаем чужие свойства.
            int mask = active | _written;
            if (Has(mask, TweenChannel.LocalPosition)) target.localPosition = Blend(_position, position, wp);
            if (Has(mask, TweenChannel.LocalScale)) target.localScale = Blend(_scale, scale, ws);
            if (Has(mask, TweenChannel.LocalRotation)) target.localRotation = Quaternion.Slerp(_rotation, rotation, wr);
            if (_rect && Has(mask, TweenChannel.AnchoredPosition)) _rect.anchoredPosition = Blend(_anchor, anchor, wa);
            if (_group && Has(mask, TweenChannel.CanvasAlpha))
                _group.alpha = Mathf.Clamp01(wc > 1 ? alpha / wc : alpha + _alpha * (1 - wc));
            _written = active;
        }

        private static Vector3 Blend(Vector3 initial, Vector3 sum, float weight) =>
            weight > 1 ? sum / weight : sum + initial * (1 - weight);

        private static bool Has(int mask, TweenChannel channel) => (mask & (1 << (int)channel)) != 0;

        private void Restore()
        {
            if (_target)
            {
                if (Has(_written, TweenChannel.LocalPosition)) _target.localPosition = _position;
                if (Has(_written, TweenChannel.LocalScale)) _target.localScale = _scale;
                if (Has(_written, TweenChannel.LocalRotation)) _target.localRotation = _rotation;
                if (_rect && Has(_written, TweenChannel.AnchoredPosition)) _rect.anchoredPosition = _anchor;
                if (_group && Has(_written, TweenChannel.CanvasAlpha)) _group.alpha = _alpha;
            }
            _written = 0;
        }

        public override void OnPlayableDestroy(Playable playable) => Restore();
    }
}
