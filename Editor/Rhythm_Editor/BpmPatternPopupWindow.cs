using UnityEditor;
using UnityEngine;

public sealed class BpmPatternPopupWindow : EditorWindow
{
    private SongChartEditorWindow owner;
    private string channelName;
    private float bpm = 120f;

    public static BpmPatternPopupWindow Open(SongChartEditorWindow owner, string channelName, float defaultBpm)
    {
        BpmPatternPopupWindow window = CreateInstance<BpmPatternPopupWindow>();
        window.owner = owner;
        window.channelName = string.IsNullOrEmpty(channelName) ? "Channel" : channelName;
        window.bpm = Mathf.Max(1f, defaultBpm);

        window.titleContent = new GUIContent("Generate BPM Pattern");
        window.minSize = new Vector2(280f, 110f);
        window.maxSize = new Vector2(280f, 110f);
        window.ShowUtility();

        return window;
    }

    private void OnGUI()
    {
        GUILayout.Space(10f);

        EditorGUILayout.LabelField($"Channel: {channelName}", EditorStyles.boldLabel);
        GUILayout.Space(6f);

        GUI.SetNextControlName("BpmField");
        bpm = EditorGUILayout.FloatField("BPM", bpm);
        bpm = Mathf.Max(1f, bpm);

        GUILayout.FlexibleSpace();
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("OK", GUILayout.Height(24f)))
        {
            owner?.OnBpmPatternConfirmed(bpm);
            Close();
        }

        if (GUILayout.Button("Cancel", GUILayout.Height(24f)))
        {
            owner?.OnBpmPatternCancelled();
            Close();
        }

        EditorGUILayout.EndHorizontal();

        if (Event.current.type == EventType.KeyDown)
        {
            if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
            {
                owner?.OnBpmPatternConfirmed(bpm);
                Close();
                Event.current.Use();
            }
            else if (Event.current.keyCode == KeyCode.Escape)
            {
                owner?.OnBpmPatternCancelled();
                Close();
                Event.current.Use();
            }
        }
    }

    private void OnLostFocus()
    {
        Close();
    }

    private void OnDestroy()
    {
        owner?.OnBpmPatternCancelled();
    }
}