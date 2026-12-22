using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Unitween.Timeline
{
    public enum TweenChannel { LocalPosition, LocalRotation, LocalScale, AnchoredPosition, CanvasAlpha }

    /// <summary>Клип считывает локальное время Timeline. В рантайме он не создаёт параллельный твин.</summary>
    [Serializable]
    public sealed class UnitweenClip : PlayableAsset, ITimelineClipAsset
    {
        public TweenChannel channel;
        public bool fromBinding = true;
        public Vector3 from;
        public Vector3 to = Vector3.one;
        public Ease ease = Ease.InOutQuad;
        public bool useCurve;
        public AnimationCurve curve = AnimationCurve.Linear(0, 0, 1, 1);
        [Min(1)] public int cycles = 1;
        public bool yoyo;

        public ClipCaps clipCaps => ClipCaps.Blending;
        // Длина задаётся на дорожке. У кривой нет конца исходного медиа, после которого нужен HOLD.
        public override double duration => double.PositiveInfinity;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<ClipData>.Create(graph);
            playable.GetBehaviour().Asset = this;
            return playable;
        }

        public float Evaluate(float normalized)
        {
            int count = Mathf.Max(1, cycles);
            float position = Mathf.Clamp01(normalized) * count;
            int index = Mathf.Min(count - 1, Mathf.FloorToInt(position));
            float t = position - index;
            if (yoyo && (index & 1) != 0) t = 1 - t;
            return useCurve && curve != null ? curve.Evaluate(t) : Easing.Evaluate(ease, t);
        }
    }

    internal sealed class ClipData : PlayableBehaviour
    {
        internal UnitweenClip Asset;
    }
}
