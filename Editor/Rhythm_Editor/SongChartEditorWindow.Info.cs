using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow
{
    private const float InfoPanelInnerPadding = 10f;

    private float GetInfoPanelHeight(float width)
    {
        float contentWidth = Mathf.Max(100f, width - (InfoPanelInnerPadding * 2f));
        float y = 0f;

        y += 18f;
        y += 24f;

        y += 16f;
        y += 18f;
        y += 18f * 2f;
        y += 8f;

        y += 16f;
        y += 18f;
        y += 18f * 6f;
        y += 8f;

        y += 16f;
        y += 18f;
        y += 18f * 4f;
        y += 8f;

        y += 16f;
        y += 18f;
        y += 18f * 7f;
        y += 8f;

        y += 16f;
        y += 18f;
        y += 18f * 6f;
        y += 8f;

        y += 16f;
        y += 18f;
        y += 18f * 8f;
        y += 8f;

        y += 16f;
        y += 20f;
        y += GetCodeBlockHeight(contentWidth, GetSubscribeCode());
        y += 8f;

        y += 16f;
        y += 20f;
        y += GetCodeBlockHeight(contentWidth, GetChannelCode());
        y += 8f;

        y += 16f;
        y += 20f;
        y += GetCodeBlockHeight(contentWidth, GetPlayCode());

        return y + (InfoPanelInnerPadding * 2f);
    }

    private void DrawInfoPanel()
    {
        if (chart == null)
            return;

        Rect separatorRect = new Rect(
            infoPanelRect.x,
            infoPanelRect.y - 8f,
            infoPanelRect.width,
            1f);

        EditorGUI.DrawRect(separatorRect, new Color(1f, 1f, 1f, 0.18f));

        EditorGUI.DrawRect(infoPanelRect, new Color(0.10f, 0.10f, 0.10f));
        GUI.Box(infoPanelRect, GUIContent.none);

        float x = infoPanelRect.x + InfoPanelInnerPadding;
        float y = infoPanelRect.y + InfoPanelInnerPadding;
        float width = infoPanelRect.width - (InfoPanelInnerPadding * 2f);

        GUI.Label(new Rect(x, y, width, 18f), "Info", EditorStyles.boldLabel);
        y += 24f;

        GUI.Label(new Rect(x, y, width, 16f), "Open the editor", EditorStyles.boldLabel);
        y += 18f;

        DrawInfoLine(ref y, x, width, "• Top menu: Window -> Rhythm Editor -> Song Chart Editor");
        DrawInfoLine(ref y, x, width, "• Or use the MenuItem shortcut in code");

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Create a SongChart", EditorStyles.boldLabel);
        y += 18f;

        DrawInfoLine(ref y, x, width, "• In the Project window: right click");
        DrawInfoLine(ref y, x, width, "• Create -> Rhythm Editor -> Song Chart");
        DrawInfoLine(ref y, x, width, "• Select the SongChart asset");
        DrawInfoLine(ref y, x, width, "• Assign an AudioClip");
        DrawInfoLine(ref y, x, width, "• Add channels");
        DrawInfoLine(ref y, x, width, "• Set channel name, color and assigned key");

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Use it in the editor", EditorStyles.boldLabel);
        y += 18f;

        DrawInfoLine(ref y, x, width, "• Open the Song Chart Editor");
        DrawInfoLine(ref y, x, width, "• Drag the SongChart into the Chart field");
        DrawInfoLine(ref y, x, width, "• Or select the SongChart asset in the Project window");
        DrawInfoLine(ref y, x, width, "• Once an AudioClip is assigned, waveform and channels appear");

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Mouse behaviour", EditorStyles.boldLabel);
        y += 18f;

        DrawInfoLine(ref y, x, width, "• Scroll in/out of waveform: mouse scroll on waveform");
        DrawInfoLine(ref y, x, width, "• Drag waveform view: hold middle mouse button and drag");
        DrawInfoLine(ref y, x, width, "• Right click empty waveform: add event");
        DrawInfoLine(ref y, x, width, "• Right click empty channel: add event + BPM pattern");
        DrawInfoLine(ref y, x, width, "• Right click event: delete / copy / duplicate");
        DrawInfoLine(ref y, x, width, "• Left click event: select and drag");
        DrawInfoLine(ref y, x, width, "• Drag empty area: box select multiple events");

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Editing tools", EditorStyles.boldLabel);
        y += 18f;

        DrawInfoLine(ref y, x, width, "• Snap modes: Off, Beat, Half Beat, Quarter Beat, Eighth Beat");
        DrawInfoLine(ref y, x, width, "• BPM field in the top bar defines beat snap spacing");
        DrawInfoLine(ref y, x, width, "• Copy selected events");
        DrawInfoLine(ref y, x, width, "• Paste copied events at the playhead or cursor");
        DrawInfoLine(ref y, x, width, "• Duplicate selected events");
        DrawInfoLine(ref y, x, width, "• Nudge selected events left/right");
        DrawInfoLine(ref y, x, width, "• Per-channel event count and density are shown in each lane");
        DrawInfoLine(ref y, x, width, "• Batch actions: select all / delete all / delete visible in channel");
        DrawInfoLine(ref y, x, width, "• Even Spacing: spreads selected events evenly from first to last");
        DrawInfoLine(ref y, x, width, "• Ctrl/Cmd + mouse wheel: expand/compress selected event spacing evenly");

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Keyboard shortcuts", EditorStyles.boldLabel);
        y += 18f;

        DrawInfoLine(ref y, x, width, "• While playing: press channel keys to record events in real time");
        DrawInfoLine(ref y, x, width, "• Delete / Backspace: delete selected");
        DrawInfoLine(ref y, x, width, "• Ctrl/Cmd + C: copy selected");
        DrawInfoLine(ref y, x, width, "• Ctrl/Cmd + V: paste at playhead");
        DrawInfoLine(ref y, x, width, "• Ctrl/Cmd + D: duplicate selected");
        DrawInfoLine(ref y, x, width, "• Ctrl/Cmd + A: select all in selected channel");
        DrawInfoLine(ref y, x, width, "• Left / Right Arrow: nudge selected");
        DrawInfoLine(ref y, x, width, "• Shift + Left / Right Arrow: larger nudge");
        DrawInfoLine(ref y, x, width, "• Escape: clear selection");
        DrawInfoLine(ref y, x, width, "• Ctrl/Cmd + mouse wheel over timeline: spread selected events wider/narrower");

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Subscribe to chart events", EditorStyles.boldLabel);
        y += 20f;
        DrawCodeBlock(ref y, x, width, GetSubscribeCode());

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Get the correct channel", EditorStyles.boldLabel);
        y += 20f;
        DrawCodeBlock(ref y, x, width, GetChannelCode());

        y += 8f;

        GUI.Label(new Rect(x, y, width, 16f), "Play a song with chart events", EditorStyles.boldLabel);
        y += 20f;
        DrawCodeBlock(ref y, x, width, GetPlayCode());
    }

    private void DrawInfoLine(ref float y, float x, float width, string text)
    {
        GUI.Label(new Rect(x, y, width, 18f), text, EditorStyles.label);
        y += 18f;
    }

    private float GetCodeBlockHeight(float width, string code)
    {
        GUIStyle style = GetInfoCodeStyle();
        float textHeight = style.CalcHeight(new GUIContent(code), Mathf.Max(60f, width - 12f));
        return textHeight + 10f;
    }

    private void DrawCodeBlock(ref float y, float x, float width, string code)
    {
        GUIStyle style = GetInfoCodeStyle();
        float blockHeight = GetCodeBlockHeight(width, code);

        Rect bgRect = new Rect(x, y, width, blockHeight);
        EditorGUI.DrawRect(bgRect, new Color(0.14f, 0.14f, 0.14f));
        GUI.Box(bgRect, GUIContent.none);

        Rect textRect = new Rect(x + 6f, y + 5f, width - 12f, blockHeight - 10f);
        GUI.Label(textRect, code, style);

        y += blockHeight;
    }

    private GUIStyle GetInfoCodeStyle()
    {
        GUIStyle style = new GUIStyle(EditorStyles.textArea);
        style.wordWrap = false;
        style.richText = false;
        style.fontSize = 11;
        style.padding = new RectOffset(4, 4, 4, 4);
        return style;
    }

    private string GetSubscribeCode()
    {
        return
            "songChartPlayer.OnChartEventFired -= OnChartEventFired;\\n" +
            "songChartPlayer.OnChartEventFired += OnChartEventFired;";
    }

    private string GetChannelCode()
    {
        return
            "private void OnChartEventFired(SongChartPlayer.FiredChartEvent evt)\\n" +
            "{\\n" +
            "    string channel = evt.channelName;\\n" +
            "    int channelIndex = evt.channelIndex;\\n" +
            "}";
    }

    private string GetPlayCode()
    {
        return
            "AudioManager.Instance.PlayMusic(\\\"YourMusicId\\\");\\n\\n" +
            "SongChartPlayer songChartPlayer = AudioManager.Instance.ChartPlayer;\\n" +
            "songChartPlayer.OnChartEventFired -= OnChartEventFired;\\n" +
            "songChartPlayer.OnChartEventFired += OnChartEventFired;\\n\\n" +
            "private void OnChartEventFired(SongChartPlayer.FiredChartEvent evt)\\n" +
            "{\\n" +
            "    Debug.Log($\\\"Event fired: {evt.channelName} at {evt.time:0.000}s\\\");\\n" +
            "}";
    }
}