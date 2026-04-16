using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow
{
    private void DrawTopBar()
    {
        Rect bar = new Rect(0f, 0f, position.width, TopBarHeight);
        EditorGUI.DrawRect(bar, new Color(0.15f, 0.15f, 0.15f));

        GUILayout.BeginArea(bar);
        GUILayout.Space(6f);

        EditorGUILayout.BeginHorizontal();

        SongChart newChart = (SongChart)EditorGUILayout.ObjectField("Chart", chart, typeof(SongChart), false, GUILayout.Width(420f));
        if (newChart != chart)
        {
            chart = newChart;
            EnsureChartData();
            EnsureWaveformCache();
            selectedMarkers.Clear();
            ValidateSelectedChannelIndex();
            ClampTimelineViewToSong();
        }

        GUI.enabled = chart != null && chart.audioClip != null;

        if (GUILayout.Button(isPlaying ? "Pause" : "Play", GUILayout.Width(70f)))
        {
            if (isPlaying)
                PausePreview();
            else
                StartPreview();
        }

        if (GUILayout.Button("Stop", GUILayout.Width(70f)))
            StopPreview();

        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(4f);

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = chart != null && chart.audioClip != null;

        float maxLength = chart != null ? Mathf.Max(0.1f, chart.LengthSeconds) : 1f;

        EditorGUILayout.LabelField("Playhead", GUILayout.Width(60f));
        float newPlayhead = EditorGUILayout.Slider(playheadTime, 0f, maxLength);
        if (!Mathf.Approximately(newPlayhead, playheadTime))
        {
            playheadTime = newPlayhead;
            if (isPlaying)
                RestartPreviewFromPlayhead();
            Repaint();
        }

        EditorGUILayout.LabelField($"{playheadTime:0.000}s", GUILayout.Width(80f));

        EditorGUILayout.LabelField("Window", GUILayout.Width(50f));
        float minZoom = GetMinZoomSeconds();
        float maxZoom = GetMaxZoomSeconds();
        float newZoomSeconds = EditorGUILayout.Slider(zoomSeconds, minZoom, maxZoom, GUILayout.Width(240f));
        if (!Mathf.Approximately(newZoomSeconds, zoomSeconds))
        {
            zoomSeconds = newZoomSeconds;
            ClampTimelineViewToSong();
            Repaint();
        }

        EditorGUILayout.LabelField($"{zoomSeconds:0.0}s", GUILayout.Width(60f));

        EditorGUILayout.LabelField("Start", GUILayout.Width(35f));
        float maxStart = GetMaxTimelineStart();
        float newStart = EditorGUILayout.Slider(timelineStartTime, 0f, maxStart);
        if (!Mathf.Approximately(newStart, timelineStartTime))
        {
            timelineStartTime = newStart;
            Repaint();
        }

        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(4f);

        EditorGUILayout.BeginHorizontal();

        GUI.enabled = chart != null;
        if (chart != null)
        {
            EditorGUILayout.LabelField("BPM", GUILayout.Width(32f));
            float newBpm = EditorGUILayout.FloatField(chart.defaultBpm, GUILayout.Width(60f));
            newBpm = Mathf.Max(1f, newBpm);
            if (!Mathf.Approximately(newBpm, chart.defaultBpm))
            {
                Undo.RecordObject(chart, "Change Chart BPM");
                chart.defaultBpm = newBpm;
                EditorUtility.SetDirty(chart);
            }
        }

        EditorGUILayout.LabelField("Snap", GUILayout.Width(36f));
        snapMode = (SnapMode)EditorGUILayout.EnumPopup(snapMode, GUILayout.Width(100f));

        GUI.enabled = chart != null && selectedMarkers.Count > 0;
        if (GUILayout.Button("Nudge -", GUILayout.Width(70f)))
            NudgeSelectedMarkers(snapMode == SnapMode.Off ? -0.005f : -GetSnapIntervalSeconds());

        if (GUILayout.Button("Nudge +", GUILayout.Width(70f)))
            NudgeSelectedMarkers(snapMode == SnapMode.Off ? 0.005f : GetSnapIntervalSeconds());

        if (GUILayout.Button("Copy", GUILayout.Width(55f)))
            CopySelectedMarkers();

        GUI.enabled = chart != null && copiedMarkers.Count > 0;
        if (GUILayout.Button("Paste", GUILayout.Width(55f)))
            PasteCopiedMarkersAt(playheadTime);

        GUI.enabled = chart != null && selectedMarkers.Count > 0;
        if (GUILayout.Button("Duplicate", GUILayout.Width(75f)))
            DuplicateSelectedMarkers();

        GUI.enabled = chart != null && selectedMarkers.Count >= 3;
        if (GUILayout.Button("Even Spacing", GUILayout.Width(95f)))
            DistributeSelectedMarkersEvenly();

        GUI.enabled = chart != null && selectedMarkers.Count > 0;
        if (GUILayout.Button("Select Channel", GUILayout.Width(95f)))
            SelectAllMarkersInSelectedChannel();

        if (GUILayout.Button("Delete Channel", GUILayout.Width(95f)))
            DeleteAllMarkersInSelectedChannel();

        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        if (chart != null && chart.channels != null && chart.channels.Count > 0)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(4f);

            string selectedChannelText = selectedChannelIndex >= 0 && selectedChannelIndex < chart.channels.Count
                ? $"Selected: {chart.channels[selectedChannelIndex].channelName}"
                : "Selected: none";

            string statsText = $"Selected markers: {GetSelectedMarkerCount()}    |    Snap: {snapMode}";

            EditorGUILayout.LabelField($"{BuildKeyboardHintText()}    |    {selectedChannelText}    |    {statsText}", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        GUILayout.EndArea();
    }

    private void DrawEmptyState()
    {
        Rect panelRect = new Rect(
            12f,
            TopBarHeight + 10f,
            position.width - 24f,
            64f);

        EditorGUI.DrawRect(panelRect, new Color(0.18f, 0.18f, 0.18f));

        Rect helpRect = new Rect(
            panelRect.x + 10f,
            panelRect.y + 10f,
            panelRect.width - 20f,
            panelRect.height - 20f);

        EditorGUI.HelpBox(
            helpRect,
            "No SongChart selected.\nAssign one in the Chart field above or select a SongChart asset in the Project window.",
            MessageType.Info);
    }

    private void BuildLayoutRects(float viewWidth)
    {
        laneRects.Clear();

        float contentX = LeftLabelWidth + TimelinePadding;
        float contentWidth = Mathf.Max(100f, viewWidth - LeftLabelWidth - (TimelinePadding * 2f));

        float y = TimelinePadding;

        rulerRect = new Rect(contentX, y, contentWidth, TimeRulerHeight);
        y += TimeRulerHeight + 4f;

        float panButtonsTotalWidth = (PanButtonWidth * 2f) + 4f;
        float panButtonsX = contentX + contentWidth - panButtonsTotalWidth;
        panLeftButtonRect = new Rect(panButtonsX, y, PanButtonWidth, 20f);
        panRightButtonRect = new Rect(panButtonsX + PanButtonWidth + 4f, y, PanButtonWidth, 20f);

        y += 20f + 4f;

        waveformRect = new Rect(contentX, y, contentWidth, WaveformHeight);
        y += WaveformHeight + TimelinePadding;

        if (chart != null && chart.channels != null)
        {
            for (int i = 0; i < chart.channels.Count; i++)
            {
                laneRects.Add(new Rect(contentX, y, contentWidth, LaneHeight));
                y += LaneHeight + LaneGap;
            }
        }

        y += 16f;
        infoPanelRect = new Rect(contentX, y, contentWidth, GetInfoPanelHeight(contentWidth));
    }

    private void DrawTimeRuler(Rect rect)
    {
        EditorGUI.DrawRect(rect, new Color(0.10f, 0.10f, 0.10f));

        Handles.BeginGUI();

        float tickStep = GetNiceTickStep(zoomSeconds);

        for (float t = Mathf.Floor(timelineStartTime / tickStep) * tickStep; t <= timelineStartTime + zoomSeconds; t += tickStep)
        {
            if (t < 0f)
                continue;

            float x = TimeToPixel(t, rect);
            Handles.color = new Color(1f, 1f, 1f, 0.25f);
            Handles.DrawLine(new Vector3(x, rect.yMax - 10f), new Vector3(x, rect.yMax));

            Rect labelRect = new Rect(x + 2f, rect.y + 2f, 60f, 16f);
            GUI.Label(labelRect, t.ToString("0.00"), EditorStyles.miniLabel);
        }

        Handles.EndGUI();

        DrawPlayhead(rect);
        GUI.Box(rect, GUIContent.none);
    }

    private void DrawPanButtons()
    {
        DrawPanButton(panLeftButtonRect, "<", isHoldingPanLeft);
        DrawPanButton(panRightButtonRect, ">", isHoldingPanRight);
    }

    private void DrawPanButton(Rect rect, string label, bool isHeld)
    {
        bool enabled = CanPanTimeline();
        Color bg = enabled
            ? (isHeld ? new Color(0.35f, 0.35f, 0.35f) : new Color(0.22f, 0.22f, 0.22f))
            : new Color(0.15f, 0.15f, 0.15f);

        EditorGUI.DrawRect(rect, bg);
        GUI.Label(rect, label, GetCenteredButtonStyle());
        GUI.Box(rect, GUIContent.none);
    }

    private GUIStyle GetCenteredButtonStyle()
    {
        GUIStyle style = new GUIStyle(EditorStyles.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;
        return style;
    }

    private void DrawWaveformArea(Rect rect)
    {
        EditorGUI.DrawRect(rect, new Color(0.08f, 0.08f, 0.08f));

        Rect labelRect = new Rect(8f, rect.y, LeftLabelWidth - 16f, 20f);
        string waveformLabel = selectedChannelIndex >= 0 && selectedChannelIndex < chart.channels.Count
            ? $"Waveform ({chart.channels[selectedChannelIndex].channelName})"
            : "Waveform";
        GUI.Label(labelRect, waveformLabel, EditorStyles.boldLabel);

        DrawWaveform(rect);
        DrawTimelineGrid(rect);
        DrawWaveformMarkers(rect);
        DrawPlayhead(rect);

        GUI.Box(rect, GUIContent.none);
    }

    private void DrawLanes()
    {
        if (chart == null || chart.channels == null)
            return;

        for (int i = 0; i < chart.channels.Count; i++)
        {
            ChartChannel channel = chart.channels[i];
            if (channel == null)
                continue;

            Rect rect = laneRects[i];
            bool isSelectedChannel = i == selectedChannelIndex;

            EditorGUI.DrawRect(rect, isSelectedChannel
                ? new Color(0.16f, 0.12f, 0.12f)
                : new Color(0.12f, 0.12f, 0.12f));

            Rect labelRect = new Rect(8f, rect.y + 2f, 90f, 16f);
            GUI.Label(labelRect, channel.channelName, EditorStyles.label);

            Rect keyLabelRect = new Rect(8f, rect.y + 17f, 24f, 14f);
            GUI.Label(keyLabelRect, "Key", EditorStyles.miniLabel);

            Rect keyValueRect = new Rect(36f, rect.y + 17f, 40f, 14f);
            GUI.Label(keyValueRect, GetKeyLabel(channel.assignedKey), EditorStyles.miniLabel);

            Rect statsRect = new Rect(80f, rect.y + 17f, 150f, 14f);
            GUI.Label(
                statsRect,
                $"{GetChannelEventCount(i)} ev  |  {GetChannelDensityPerMinute(i):0.0}/min",
                EditorStyles.miniLabel);

            DrawTimelineGrid(rect);
            DrawLaneMarkers(i, channel, rect);
            DrawPlayhead(rect);

            GUI.Box(rect, GUIContent.none);

            if (isSelectedChannel)
                DrawSelectedChannelFrame(rect);
        }
    }

    private void DrawSelectedChannelFrame(Rect rect)
    {
        Handles.BeginGUI();
        Handles.color = new Color(1f, 0.2f, 0.2f, 0.95f);
        Handles.DrawAAPolyLine(
            2.5f,
            new Vector3(rect.xMin, rect.yMin),
            new Vector3(rect.xMax, rect.yMin),
            new Vector3(rect.xMax, rect.yMax),
            new Vector3(rect.xMin, rect.yMax),
            new Vector3(rect.xMin, rect.yMin));
        Handles.EndGUI();
    }

    private void DrawWaveform(Rect rect)
    {
        if (waveformCache == null || waveformCache.samples == null || waveformCache.samples.Length == 0 || chart == null || chart.audioClip == null)
            return;

        int width = Mathf.Max(1, Mathf.RoundToInt(rect.width));
        int totalSamples = waveformCache.samples.Length;
        float clipLength = Mathf.Max(0.001f, chart.audioClip.length);

        int startSample = Mathf.Clamp(Mathf.FloorToInt((timelineStartTime / clipLength) * totalSamples), 0, totalSamples - 1);
        int endSample = Mathf.Clamp(Mathf.CeilToInt(((timelineStartTime + zoomSeconds) / clipLength) * totalSamples), startSample + 1, totalSamples);

        Handles.BeginGUI();
        Color waveformColor = new Color(0.3f, 0.85f, 1f, 0.9f);

        for (int x = 0; x < width; x++)
        {
            float t0 = x / (float)width;
            float t1 = (x + 1) / (float)width;

            int s0 = Mathf.Lerp(startSample, endSample, t0).RoundToIntClamped(startSample, endSample - 1);
            int s1 = Mathf.Lerp(startSample, endSample, t1).RoundToIntClamped(s0 + 1, endSample);

            float min = 1f;
            float max = -1f;

            for (int s = s0; s < s1; s++)
            {
                float v = waveformCache.samples[s];
                if (v < min) min = v;
                if (v > max) max = v;
            }

            float centerY = rect.center.y;
            float yMin = centerY - (max * rect.height * 0.45f);
            float yMax = centerY - (min * rect.height * 0.45f);

            Handles.color = waveformColor;
            Handles.DrawLine(new Vector3(rect.x + x, yMin), new Vector3(rect.x + x, yMax));
        }

        Handles.EndGUI();
    }

    private void DrawTimelineGrid(Rect rect)
    {
        Handles.BeginGUI();

        float tickStep = GetNiceTickStep(zoomSeconds);

        for (float t = Mathf.Floor(timelineStartTime / tickStep) * tickStep; t <= timelineStartTime + zoomSeconds; t += tickStep)
        {
            if (t < 0f)
                continue;

            float x = TimeToPixel(t, rect);
            Handles.color = new Color(1f, 1f, 1f, 0.08f);
            Handles.DrawLine(new Vector3(x, rect.y), new Vector3(x, rect.yMax));
        }

        Handles.EndGUI();
    }

    private void DrawWaveformMarkers(Rect rect)
    {
        if (chart == null || chart.channels == null)
            return;

        if (!IsValidChannelIndex(selectedChannelIndex))
            return;

        ChartChannel channel = chart.channels[selectedChannelIndex];
        if (channel == null || channel.events == null)
            return;

        Color color = channel.color;
        color.a = 0.8f;

        for (int i = 0; i < channel.events.Count; i++)
        {
            ChartEvent evt = channel.events[i];
            if (evt == null)
                continue;

            evt.EnsureId();

            if (!IsTimeVisible(evt.time))
                continue;

            float x = TimeToPixel(evt.time, rect);
            bool selected = selectedMarkers.Contains(new MarkerRef(selectedChannelIndex, evt.id));

            float top = selected ? rect.y + 2f : rect.y + rect.height * 0.25f;
            EditorGUI.DrawRect(new Rect(x - 1f, top, 2f, rect.yMax - top - 2f), color);

            if (selected)
                EditorGUI.DrawRect(new Rect(x - 3f, rect.y + 2f, 6f, 6f), new Color(1f, 1f, 1f, 0.95f));
        }
    }

    private void DrawLaneMarkers(int channelIndex, ChartChannel channel, Rect rect)
    {
        if (channel.events == null)
            return;

        Color color = channel.color;
        color.a = 0.95f;

        for (int i = 0; i < channel.events.Count; i++)
        {
            ChartEvent evt = channel.events[i];
            if (evt == null)
                continue;

            evt.EnsureId();

            if (!IsTimeVisible(evt.time))
                continue;

            float x = TimeToPixel(evt.time, rect);
            bool selected = selectedMarkers.Contains(new MarkerRef(channelIndex, evt.id));

            if (selected)
                EditorGUI.DrawRect(new Rect(x - 4f, rect.y + 2f, 8f, rect.height - 4f), new Color(1f, 1f, 1f, 0.18f));

            EditorGUI.DrawRect(new Rect(x - (MarkerLineWidth * 0.5f), rect.y + 2f, MarkerLineWidth, rect.height - 4f), color);

            if (selected)
                EditorGUI.DrawRect(new Rect(x - 2f, rect.y + 4f, 4f, 4f), new Color(1f, 1f, 1f, 0.95f));
        }
    }

    private void DrawPlayhead(Rect rect)
    {
        float x = TimeToPixel(playheadTime, rect);
        EditorGUI.DrawRect(new Rect(x - 1f, rect.y, 2f, rect.height), new Color(1f, 0.25f, 0.25f, 0.95f));
    }

    private void DrawSelectionBox()
    {
        Rect r = GetNormalizedRect(selectionStart, selectionCurrent);
        EditorGUI.DrawRect(r, new Color(0.3f, 0.7f, 1f, 0.12f));

        Handles.BeginGUI();
        Handles.color = new Color(0.3f, 0.7f, 1f, 0.9f);
        Handles.DrawAAPolyLine(
            2f,
            new Vector3(r.xMin, r.yMin),
            new Vector3(r.xMax, r.yMin),
            new Vector3(r.xMax, r.yMax),
            new Vector3(r.xMin, r.yMax),
            new Vector3(r.xMin, r.yMin));
        Handles.EndGUI();
    }
}