using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;

namespace Unitween.Timeline.Editor
{
    [CustomTimelineEditor(typeof(UnitweenClip))]
    public sealed class UnitweenClipEditor : ClipEditor
    {
        public override ClipDrawOptions GetClipOptions(TimelineClip clip)
        {
            var options = base.GetClipOptions(clip);
            if (clip.asset is UnitweenClip asset)
            {
                string curve = asset.useCurve ? "Custom" : asset.ease.ToString();
                options.tooltip = $"{ObjectNames.NicifyVariableName(asset.channel.ToString())} · {curve}";
            }
            return options;
        }

        public override void DrawBackground(TimelineClip clip, ClipBackgroundRegion region)
        {
            if (Event.current.type != EventType.Repaint || clip.asset is not UnitweenClip asset) return;
            Rect area = region.position;
            if (area.width < 5 || area.height < 6) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(area.width / 3), 8, 160);
            var color = Handles.color;
            Handles.color = new Color(.56f, 1f, .9f, .82f);
            Vector3 last = default;
            for (int i = 0; i <= steps; i++)
            {
                float x = (float)i / steps;
                double time = region.startTime + (region.endTime - region.startTime) * x;
                float y = Mathf.Clamp01(.14f + .72f * asset.Evaluate((float)(time / clip.duration)));
                var point = new Vector3(area.x + x * area.width, area.yMax - area.height * y);
                if (i > 0) Handles.DrawLine(last, point);
                last = point;
            }
            Handles.color = color;
        }
    }
}
