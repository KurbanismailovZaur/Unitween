using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;

namespace Unitween.Timeline.Editor
{
    [CustomEditor(typeof(UnitweenClip))]
    public sealed class UnitweenClipInspector : UnityEditor.Editor
    {
        private SerializedProperty Field(string name) => serializedObject.FindProperty(name);

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(Field("channel"));
            var channel = (TweenChannel)Field("channel").enumValueIndex;
            var director = TimelineEditor.inspectedDirector;
            var clip = TimelineEditor.selectedClip;
            var binding = director && clip != null ? director.GetGenericBinding(clip.GetParentTrack()) as Transform : null;
            bool available = binding && (channel != TweenChannel.AnchoredPosition || binding is RectTransform) &&
                (channel != TweenChannel.CanvasAlpha || binding.TryGetComponent<CanvasGroup>(out _));

            if (!available)
            {
                string kind = channel == TweenChannel.CanvasAlpha ? "Transform with a CanvasGroup" :
                    channel == TweenChannel.AnchoredPosition ? "RectTransform" : "Transform";
                EditorGUILayout.HelpBox($"Bind a {kind} to the Unitween track.", MessageType.Info);
            }
            EditorGUILayout.PropertyField(Field("fromBinding"), new GUIContent("Start from binding",
                "Use the value captured when the Timeline graph first evaluates."));
            if (!Field("fromBinding").boolValue) Endpoint("from", channel, available ? binding : null);
            Endpoint("to", channel, available ? binding : null);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(Field("useCurve"), new GUIContent("Custom curve"));
            EditorGUILayout.PropertyField(Field(Field("useCurve").boolValue ? "curve" : "ease"));
            EditorGUILayout.PropertyField(Field("cycles"));
            if (Field("cycles").intValue > 1) EditorGUILayout.PropertyField(Field("yoyo"));
            if (serializedObject.ApplyModifiedProperties()) TimelineEditor.Refresh(RefreshReason.ContentsModified);
        }

        private void Endpoint(string key, TweenChannel channel, Transform binding)
        {
            var property = Field(key);
            string label = ObjectNames.NicifyVariableName(key);
            if (channel == TweenChannel.CanvasAlpha)
            {
                float value = EditorGUILayout.Slider(label, property.vector3Value.x, 0, 1);
                property.vector3Value = new Vector3(value, 0, 0);
            }
            else if (channel == TweenChannel.AnchoredPosition)
                property.vector3Value = EditorGUILayout.Vector2Field(label, property.vector3Value);
            else EditorGUILayout.PropertyField(property);

            using (new EditorGUI.DisabledScope(!binding))
            {
                if (!GUILayout.Button($"Capture {label} from binding")) return;
                property.vector3Value = channel switch
                {
                    TweenChannel.LocalRotation => binding.localEulerAngles,
                    TweenChannel.LocalScale => binding.localScale,
                    TweenChannel.AnchoredPosition => ((RectTransform)binding).anchoredPosition,
                    TweenChannel.CanvasAlpha => new Vector3(binding.GetComponent<CanvasGroup>().alpha, 0, 0),
                    _ => binding.localPosition
                };
            }
        }
    }
}
