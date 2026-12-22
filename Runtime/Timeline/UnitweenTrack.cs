using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Unitween.Timeline
{
    [TrackColor(.09f, .68f, .61f)]
    [TrackBindingType(typeof(Transform))]
    [TrackClipType(typeof(UnitweenClip))]
    public sealed class UnitweenTrack : TrackAsset
    {
        protected override void OnCreateClip(TimelineClip clip) => clip.duration = 1.0;

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount) =>
            ScriptPlayable<UnitweenMixer>.Create(graph, inputCount);

#if UNITY_EDITOR
        // Регистрируем только свойства, которыми управляет текущая дорожка.
        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (director.GetGenericBinding(this) is Transform target && target)
            {
                var go = target.gameObject;
                foreach (var clip in GetClips())
                {
                    if (clip.asset is not UnitweenClip asset) continue;
                    switch (asset.channel)
                    {
                        case TweenChannel.LocalPosition: AddVector<Transform>(go, driver, "m_LocalPosition"); break;
                        case TweenChannel.LocalScale: AddVector<Transform>(go, driver, "m_LocalScale"); break;
                        case TweenChannel.LocalRotation:
                            AddVector<Transform>(go, driver, "m_LocalRotation");
                            driver.AddFromName<Transform>(go, "m_LocalRotation.w");
                            AddVector<Transform>(go, driver, "m_LocalEulerAnglesHint");
                            break;
                        case TweenChannel.AnchoredPosition:
                            if (target is RectTransform)
                            {
                                driver.AddFromName<RectTransform>(go, "m_AnchoredPosition.x");
                                driver.AddFromName<RectTransform>(go, "m_AnchoredPosition.y");
                            }
                            break;
                        case TweenChannel.CanvasAlpha:
                            if (go.TryGetComponent<CanvasGroup>(out _)) driver.AddFromName<CanvasGroup>(go, "m_Alpha");
                            break;
                    }
                }
            }
            base.GatherProperties(director, driver);
        }

        private static void AddVector<T>(GameObject go, IPropertyCollector driver, string property) where T : Component
        {
            driver.AddFromName<T>(go, property + ".x");
            driver.AddFromName<T>(go, property + ".y");
            driver.AddFromName<T>(go, property + ".z");
        }
#endif
    }
}
