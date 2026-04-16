using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow
{
    private void BeginMarkerDrag(float clickedTime)
    {
        isDraggingMarkers = true;
        dragAnchorTime = Mathf.Clamp(clickedTime, 0f, chart.LengthSeconds);
        draggedMarkers.Clear();

        foreach (MarkerRef marker in selectedMarkers)
        {
            ChartEvent evt = GetEvent(marker);
            if (evt == null)
                continue;

            draggedMarkers.Add(new DraggedMarker
            {
                marker = marker,
                originalTime = evt.time
            });
        }
    }

    private void MoveDraggedMarkers(float deltaTime)
    {
        if (chart == null)
            return;

        Undo.RecordObject(chart, "Drag Chart Markers");

        for (int i = 0; i < draggedMarkers.Count; i++)
        {
            DraggedMarker dragged = draggedMarkers[i];
            ChartEvent evt = GetEvent(dragged.marker);
            if (evt == null)
                continue;

            float newTime = dragged.originalTime + deltaTime;
            evt.time = snapMode != SnapMode.Off
                ? SnapTime(newTime)
                : Mathf.Clamp(newTime, 0f, chart.LengthSeconds);
        }

        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void FinalizeDraggedMarkers()
    {
        if (chart == null || chart.channels == null)
            return;

        Undo.RecordObject(chart, "Finalize Chart Marker Drag");

        for (int c = 0; c < chart.channels.Count; c++)
        {
            ChartChannel channel = chart.channels[c];
            if (channel != null)
                channel.SortEvents();
        }

        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void ShowWaveformContextMenu(HitResult hit, float clickedTime)
    {
        GenericMenu menu = new GenericMenu();
        bool hasSelection = selectedMarkers.Count > 0;

        if (!IsValidChannelIndex(selectedChannelIndex))
        {
            menu.AddDisabledItem(new GUIContent("No Channel Selected"));
            menu.ShowAsContext();
            return;
        }

        if (hit.hitMarker)
        {
            if (!selectedMarkers.Contains(hit.markerRef))
            {
                selectedMarkers.Clear();
                selectedMarkers.Add(hit.markerRef);
            }

            if (selectedMarkers.Count > 1)
                menu.AddItem(new GUIContent("Delete Selected"), false, DeleteSelectedMarkers);
            else
                menu.AddItem(new GUIContent("Delete Event"), false, () => DeleteSingleMarker(hit.markerRef));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Copy Selected"), false, CopySelectedMarkers);
            menu.AddItem(new GUIContent("Duplicate Selected"), false, DuplicateSelectedMarkers);

            if (selectedMarkers.Count >= 3)
                menu.AddItem(new GUIContent("Evenly Distribute Selected"), false, DistributeSelectedMarkersEvenly);
            else
                menu.AddDisabledItem(new GUIContent("Evenly Distribute Selected"));
        }
        else
        {
            if (hasSelection)
            {
                menu.AddItem(new GUIContent("Delete Selected"), false, DeleteSelectedMarkers);
                menu.AddItem(new GUIContent("Copy Selected"), false, CopySelectedMarkers);
                menu.AddItem(new GUIContent("Duplicate Selected"), false, DuplicateSelectedMarkers);

                if (selectedMarkers.Count >= 3)
                    menu.AddItem(new GUIContent("Evenly Distribute Selected"), false, DistributeSelectedMarkersEvenly);
                else
                    menu.AddDisabledItem(new GUIContent("Evenly Distribute Selected"));

                menu.AddSeparator("");
            }

            string label = $"Add Event/{chart.channels[selectedChannelIndex].channelName}";
            menu.AddItem(new GUIContent(label), false, () => AddMarker(selectedChannelIndex, clickedTime));

            if (copiedMarkers.Count > 0)
                menu.AddItem(new GUIContent("Paste at Cursor"), false, () => PasteCopiedMarkersAt(clickedTime));
            else
                menu.AddDisabledItem(new GUIContent("Paste at Cursor"));
        }

        menu.AddSeparator("");
        menu.AddItem(new GUIContent("Select All in Selected Channel"), false, SelectAllMarkersInSelectedChannel);
        menu.AddItem(new GUIContent("Delete All in Selected Channel"), false, DeleteAllMarkersInSelectedChannel);
        menu.AddItem(new GUIContent("Delete Visible in Selected Channel"), false, DeleteVisibleMarkersInSelectedChannel);

        menu.ShowAsContext();
        Repaint();
    }

    private void ShowLaneContextMenu(int laneIndex, HitResult hit, float clickedTime)
    {
        GenericMenu menu = new GenericMenu();
        bool hasSelection = selectedMarkers.Count > 0;

        if (hit.hitMarker)
        {
            if (!selectedMarkers.Contains(hit.markerRef))
            {
                selectedMarkers.Clear();
                selectedMarkers.Add(hit.markerRef);
            }

            if (selectedMarkers.Count > 1)
                menu.AddItem(new GUIContent("Delete Selected"), false, DeleteSelectedMarkers);
            else
                menu.AddItem(new GUIContent("Delete Event"), false, () => DeleteSingleMarker(hit.markerRef));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Copy Selected"), false, CopySelectedMarkers);
            menu.AddItem(new GUIContent("Duplicate Selected"), false, DuplicateSelectedMarkers);
        }
        else
        {
            if (hasSelection)
            {
                menu.AddItem(new GUIContent("Delete Selected"), false, DeleteSelectedMarkers);
                menu.AddItem(new GUIContent("Copy Selected"), false, CopySelectedMarkers);
                menu.AddItem(new GUIContent("Duplicate Selected"), false, DuplicateSelectedMarkers);
                menu.AddSeparator("");
            }

            string addLabel = $"Add Event/{chart.channels[laneIndex].channelName}";
            menu.AddItem(new GUIContent(addLabel), false, () => AddMarker(laneIndex, clickedTime));

            if (copiedMarkers.Count > 0)
                menu.AddItem(new GUIContent("Paste at Cursor"), false, () => PasteCopiedMarkersAt(clickedTime));
            else
                menu.AddDisabledItem(new GUIContent("Paste at Cursor"));

            menu.AddSeparator("");
            string bpmLabel = $"Generate BPM Pattern.../{chart.channels[laneIndex].channelName}";
            menu.AddItem(new GUIContent(bpmLabel), false, () => OpenBpmPatternPopup(laneIndex));
        }

        menu.AddSeparator("");
        menu.AddItem(new GUIContent("Select All in This Channel"), false, () =>
        {
            selectedChannelIndex = laneIndex;
            SelectAllMarkersInSelectedChannel();
        });
        menu.AddItem(new GUIContent("Delete All in This Channel"), false, () =>
        {
            selectedChannelIndex = laneIndex;
            DeleteAllMarkersInSelectedChannel();
        });
        menu.AddItem(new GUIContent("Delete Visible in This Channel"), false, () =>
        {
            selectedChannelIndex = laneIndex;
            DeleteVisibleMarkersInSelectedChannel();
        });

        menu.ShowAsContext();
        Repaint();
    }

    private void OpenBpmPatternPopup(int channelIndex)
    {
        if (!IsValidChannelIndex(channelIndex))
            return;

        selectedChannelIndex = channelIndex;
        bpmPopupChannelIndex = channelIndex;

        if (bpmPatternPopup != null)
            bpmPatternPopup.Close();

        bpmPatternPopup = BpmPatternPopupWindow.Open(
            this,
            chart.channels[channelIndex].channelName,
            chart != null ? chart.defaultBpm : 120f);
    }

    internal void OnBpmPatternConfirmed(float bpm)
    {
        if (!IsValidChannelIndex(bpmPopupChannelIndex))
            return;

        if (chart != null)
        {
            Undo.RecordObject(chart, "Change Chart BPM");
            chart.defaultBpm = Mathf.Max(1f, bpm);
            EditorUtility.SetDirty(chart);
        }

        AddBpmPatternToChannel(bpmPopupChannelIndex, bpm);
        bpmPatternPopup = null;
        bpmPopupChannelIndex = -1;
    }

    internal void OnBpmPatternCancelled()
    {
        bpmPatternPopup = null;
        bpmPopupChannelIndex = -1;
    }

    private void AddBpmPatternToChannel(int channelIndex, float bpm)
    {
        if (!IsValidChannelIndex(channelIndex))
            return;

        if (bpm <= 0f || chart == null || chart.audioClip == null)
            return;

        float interval = 60f / bpm;
        if (interval <= 0f)
            return;

        Undo.RecordObject(chart, "Generate BPM Pattern");

        ChartChannel channel = chart.channels[channelIndex];
        float songLength = chart.LengthSeconds;

        selectedMarkers.Clear();
        selectedChannelIndex = channelIndex;

        const float epsilon = 0.0001f;

        for (float t = 0f; t <= songLength + epsilon; t += interval)
        {
            float clampedTime = Mathf.Clamp(t, 0f, songLength);
            ChartEvent evt = channel.AddEvent(clampedTime);
            if (evt != null)
                selectedMarkers.Add(new MarkerRef(channelIndex, evt.id));
        }

        channel.SortEvents();
        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void DeleteSingleMarker(MarkerRef marker)
    {
        if (!IsValidChannelIndex(marker.channelIndex))
            return;

        Undo.RecordObject(chart, "Delete Chart Marker");
        chart.channels[marker.channelIndex].RemoveEventById(marker.eventId);
        EditorUtility.SetDirty(chart);

        selectedMarkers.Clear();
        Repaint();
    }

    private void DeleteSelectedMarkers()
    {
        if (chart == null || chart.channels == null || selectedMarkers.Count == 0)
            return;

        Undo.RecordObject(chart, "Delete Selected Chart Markers");

        Dictionary<int, List<string>> perChannel = new Dictionary<int, List<string>>();

        foreach (MarkerRef marker in selectedMarkers)
        {
            if (!IsValidChannelIndex(marker.channelIndex))
                continue;

            if (!perChannel.TryGetValue(marker.channelIndex, out List<string> ids))
            {
                ids = new List<string>();
                perChannel.Add(marker.channelIndex, ids);
            }

            ids.Add(marker.eventId);
        }

        foreach (KeyValuePair<int, List<string>> pair in perChannel)
        {
            ChartChannel channel = chart.channels[pair.Key];
            for (int i = 0; i < pair.Value.Count; i++)
                channel.RemoveEventById(pair.Value[i]);
        }

        selectedMarkers.Clear();
        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void SelectMarkersInRect(Rect selectionRect)
    {
        selectedMarkers.Clear();

        if (chart == null || chart.channels == null)
        {
            Repaint();
            return;
        }

        if (IsValidChannelIndex(selectedChannelIndex))
        {
            ChartChannel selectedChannel = chart.channels[selectedChannelIndex];
            if (selectedChannel != null && selectedChannel.events != null)
            {
                for (int i = 0; i < selectedChannel.events.Count; i++)
                {
                    ChartEvent evt = selectedChannel.events[i];
                    if (evt == null)
                        continue;

                    evt.EnsureId();

                    if (!IsTimeVisible(evt.time))
                        continue;

                    float xWave = TimeToPixel(evt.time, waveformRect);
                    Rect waveformMarkerRect = new Rect(xWave - (MarkerPickWidth * 0.5f), waveformRect.y, MarkerPickWidth, waveformRect.height);

                    if (selectionRect.Overlaps(waveformMarkerRect))
                        selectedMarkers.Add(new MarkerRef(selectedChannelIndex, evt.id));
                }
            }
        }

        for (int c = 0; c < chart.channels.Count; c++)
        {
            if (c < 0 || c >= laneRects.Count)
                continue;

            ChartChannel channel = chart.channels[c];
            if (channel == null || channel.events == null)
                continue;

            for (int i = 0; i < channel.events.Count; i++)
            {
                ChartEvent evt = channel.events[i];
                if (evt == null)
                    continue;

                evt.EnsureId();

                if (!IsTimeVisible(evt.time))
                    continue;

                float xLane = TimeToPixel(evt.time, laneRects[c]);
                Rect laneMarkerRect = new Rect(xLane - (MarkerPickWidth * 0.5f), laneRects[c].y, MarkerPickWidth, laneRects[c].height);

                if (selectionRect.Overlaps(laneMarkerRect))
                    selectedMarkers.Add(new MarkerRef(c, evt.id));
            }
        }

        Repaint();
    }

    private HitResult HitTestMarkers(Rect rect, Vector2 mouse, int laneFilter)
    {
        HitResult result = default;
        float bestDistance = MarkerPickWidth * 0.5f;

        if (chart == null || chart.channels == null)
            return result;

        if (laneFilter >= 0)
        {
            if (!IsValidChannelIndex(laneFilter))
                return result;

            ChartChannel channel = chart.channels[laneFilter];
            if (channel == null || channel.events == null)
                return result;

            for (int i = 0; i < channel.events.Count; i++)
            {
                ChartEvent evt = channel.events[i];
                if (evt == null)
                    continue;

                evt.EnsureId();

                if (!IsTimeVisible(evt.time))
                    continue;

                float x = TimeToPixel(evt.time, rect);
                float d = Mathf.Abs(mouse.x - x);

                if (d <= bestDistance)
                {
                    bestDistance = d;
                    result.hitMarker = true;
                    result.markerRef = new MarkerRef(laneFilter, evt.id);
                }
            }
        }

        return result;
    }

    private int GetLaneIndexAtPoint(Vector2 mouse)
    {
        for (int i = 0; i < laneRects.Count; i++)
        {
            if (laneRects[i].Contains(mouse))
                return i;
        }

        return -1;
    }

    private void AddMarker(int channelIndex, float time)
    {
        if (!IsValidChannelIndex(channelIndex))
            return;

        selectedChannelIndex = channelIndex;

        Undo.RecordObject(chart, "Add Chart Marker");

        float finalTime = snapMode != SnapMode.Off
            ? SnapTime(time)
            : Mathf.Clamp(time, 0f, chart.LengthSeconds);

        ChartEvent evt = chart.channels[channelIndex].AddEvent(finalTime);

        selectedMarkers.Clear();
        if (evt != null)
            selectedMarkers.Add(new MarkerRef(channelIndex, evt.id));

        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void AddMarkerFromKeyboard(int channelIndex)
    {
        if (!IsValidChannelIndex(channelIndex))
            return;

        selectedChannelIndex = channelIndex;
        float captureTime = isPlaying ? GetCurrentPreviewTime() : playheadTime;
        AddMarker(channelIndex, captureTime);
    }

    private int FindChannelIndexForKey(KeyCode keyCode)
    {
        if (chart == null || chart.channels == null)
            return -1;

        for (int i = 0; i < chart.channels.Count; i++)
        {
            ChartChannel channel = chart.channels[i];
            if (channel == null)
                continue;

            if (channel.assignedKey == keyCode)
                return i;
        }

        return -1;
    }
}