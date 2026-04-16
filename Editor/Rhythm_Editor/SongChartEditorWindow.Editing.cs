using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow
{
    private enum SnapMode
    {
        Off,
        Beat,
        HalfBeat,
        QuarterBeat,
        EighthBeat
    }

    private struct CopiedMarkerData
    {
        public int sourceChannelIndex;
        public float relativeTime;
    }

    private float GetSnapIntervalSeconds()
    {
        if (chart == null)
            return 0f;

        float bpm = Mathf.Max(1f, chart.defaultBpm);
        float beat = 60f / bpm;

        switch (snapMode)
        {
            case SnapMode.Beat: return beat;
            case SnapMode.HalfBeat: return beat * 0.5f;
            case SnapMode.QuarterBeat: return beat * 0.25f;
            case SnapMode.EighthBeat: return beat * 0.125f;
            default: return 0f;
        }
    }

    private float SnapTime(float time)
    {
        if (chart == null)
            return time;

        float interval = GetSnapIntervalSeconds();
        if (interval <= 0f)
            return Mathf.Clamp(time, 0f, chart.LengthSeconds);

        float snapped = Mathf.Round(time / interval) * interval;
        return Mathf.Clamp(snapped, 0f, chart.LengthSeconds);
    }

    private void NudgeSelectedMarkers(float deltaTime)
    {
        if (chart == null || selectedMarkers.Count == 0)
            return;

        Undo.RecordObject(chart, "Nudge Chart Markers");

        foreach (MarkerRef marker in selectedMarkers)
        {
            ChartEvent evt = GetEvent(marker);
            if (evt == null)
                continue;

            float newTime = evt.time + deltaTime;

            if (snapMode != SnapMode.Off)
                newTime = SnapTime(newTime);
            else
                newTime = Mathf.Clamp(newTime, 0f, chart.LengthSeconds);

            evt.time = newTime;
        }

        chart.SortAllChannels();
        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void CopySelectedMarkers()
    {
        copiedMarkers.Clear();

        if (chart == null || selectedMarkers.Count == 0)
            return;

        float minTime = float.MaxValue;
        List<(int channelIndex, float time)> temp = new List<(int channelIndex, float time)>();

        foreach (MarkerRef marker in selectedMarkers)
        {
            ChartEvent evt = GetEvent(marker);
            if (evt == null)
                continue;

            temp.Add((marker.channelIndex, evt.time));
            if (evt.time < minTime)
                minTime = evt.time;
        }

        if (temp.Count == 0)
            return;

        for (int i = 0; i < temp.Count; i++)
        {
            copiedMarkers.Add(new CopiedMarkerData
            {
                sourceChannelIndex = temp[i].channelIndex,
                relativeTime = temp[i].time - minTime
            });
        }
    }

    private void PasteCopiedMarkersAt(float anchorTime)
    {
        if (chart == null || copiedMarkers.Count == 0)
            return;

        float pasteStart = snapMode != SnapMode.Off ? SnapTime(anchorTime) : Mathf.Clamp(anchorTime, 0f, chart.LengthSeconds);

        Undo.RecordObject(chart, "Paste Chart Markers");

        selectedMarkers.Clear();

        for (int i = 0; i < copiedMarkers.Count; i++)
        {
            CopiedMarkerData copied = copiedMarkers[i];

            if (!IsValidChannelIndex(copied.sourceChannelIndex))
                continue;

            float time = pasteStart + copied.relativeTime;
            time = snapMode != SnapMode.Off ? SnapTime(time) : Mathf.Clamp(time, 0f, chart.LengthSeconds);

            ChartEvent evt = chart.channels[copied.sourceChannelIndex].AddEvent(time);
            if (evt != null)
                selectedMarkers.Add(new MarkerRef(copied.sourceChannelIndex, evt.id));
        }

        chart.SortAllChannels();
        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void DuplicateSelectedMarkers()
    {
        if (chart == null || selectedMarkers.Count == 0)
            return;

        float minTime = float.MaxValue;
        float maxTime = float.MinValue;

        foreach (MarkerRef marker in selectedMarkers)
        {
            ChartEvent evt = GetEvent(marker);
            if (evt == null)
                continue;

            if (evt.time < minTime) minTime = evt.time;
            if (evt.time > maxTime) maxTime = evt.time;
        }

        if (minTime == float.MaxValue || maxTime == float.MinValue)
            return;

        CopySelectedMarkers();

        float span = Mathf.Max(0.01f, maxTime - minTime);
        float pasteTime = maxTime + span;

        if (snapMode != SnapMode.Off)
            pasteTime = SnapTime(pasteTime);

        PasteCopiedMarkersAt(pasteTime);
    }

    private int GetSelectedMarkerCount()
    {
        return selectedMarkers.Count;
    }

    private int GetChannelEventCount(int channelIndex)
    {
        if (!IsValidChannelIndex(channelIndex))
            return 0;

        ChartChannel channel = chart.channels[channelIndex];
        return channel.events != null ? channel.events.Count : 0;
    }

    private float GetChannelDensityPerMinute(int channelIndex)
    {
        if (!IsValidChannelIndex(channelIndex) || chart == null || chart.LengthSeconds <= 0f)
            return 0f;

        float minutes = chart.LengthSeconds / 60f;
        if (minutes <= 0f)
            return 0f;

        return GetChannelEventCount(channelIndex) / minutes;
    }

    private void SelectAllMarkersInSelectedChannel()
    {
        if (!IsValidChannelIndex(selectedChannelIndex))
            return;

        selectedMarkers.Clear();

        ChartChannel channel = chart.channels[selectedChannelIndex];
        if (channel == null || channel.events == null)
            return;

        for (int i = 0; i < channel.events.Count; i++)
        {
            ChartEvent evt = channel.events[i];
            if (evt == null)
                continue;

            evt.EnsureId();
            selectedMarkers.Add(new MarkerRef(selectedChannelIndex, evt.id));
        }

        Repaint();
    }

    private void DeleteAllMarkersInSelectedChannel()
    {
        if (!IsValidChannelIndex(selectedChannelIndex))
            return;

        Undo.RecordObject(chart, "Delete Channel Markers");

        ChartChannel channel = chart.channels[selectedChannelIndex];
        if (channel != null)
            channel.events = new List<ChartEvent>();

        selectedMarkers.Clear();
        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void DeleteVisibleMarkersInSelectedChannel()
    {
        if (!IsValidChannelIndex(selectedChannelIndex))
            return;

        ChartChannel channel = chart.channels[selectedChannelIndex];
        if (channel == null || channel.events == null)
            return;

        Undo.RecordObject(chart, "Delete Visible Channel Markers");

        for (int i = channel.events.Count - 1; i >= 0; i--)
        {
            ChartEvent evt = channel.events[i];
            if (evt == null)
                continue;

            if (IsTimeVisible(evt.time))
                channel.events.RemoveAt(i);
        }

        selectedMarkers.Clear();
        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private bool CanRedistributeSelectedMarkers()
    {
        return chart != null && selectedMarkers.Count >= 3;
    }

    private bool CanScaleSelectedMarkerSpacing()
    {
        return chart != null && selectedMarkers.Count >= 2;
    }

    private List<(MarkerRef marker, ChartEvent evt)> GetSelectedMarkersSortedByTime()
    {
        List<(MarkerRef marker, ChartEvent evt)> sorted = new List<(MarkerRef marker, ChartEvent evt)>();

        if (chart == null)
            return sorted;

        foreach (MarkerRef marker in selectedMarkers)
        {
            ChartEvent evt = GetEvent(marker);
            if (evt == null)
                continue;

            sorted.Add((marker, evt));
        }

        sorted.Sort((a, b) =>
        {
            int timeCompare = a.evt.time.CompareTo(b.evt.time);
            if (timeCompare != 0)
                return timeCompare;

            int channelCompare = a.marker.channelIndex.CompareTo(b.marker.channelIndex);
            if (channelCompare != 0)
                return channelCompare;

            return string.CompareOrdinal(a.marker.eventId, b.marker.eventId);
        });

        return sorted;
    }

    private void DistributeSelectedMarkersEvenly()
    {
        if (!CanRedistributeSelectedMarkers())
            return;

        List<(MarkerRef marker, ChartEvent evt)> sorted = GetSelectedMarkersSortedByTime();
        if (sorted.Count < 3)
            return;

        float startTime = sorted[0].evt.time;
        float endTime = sorted[sorted.Count - 1].evt.time;
        float step = (endTime - startTime) / (sorted.Count - 1);

        Undo.RecordObject(chart, "Evenly Distribute Chart Markers");

        for (int i = 0; i < sorted.Count; i++)
        {
            float newTime = startTime + (step * i);

            if (snapMode != SnapMode.Off)
                newTime = SnapTime(newTime);
            else
                newTime = Mathf.Clamp(newTime, 0f, chart.LengthSeconds);

            sorted[i].evt.time = newTime;
        }

        chart.SortAllChannels();
        EditorUtility.SetDirty(chart);
        Repaint();
    }

    private void ScaleSelectedMarkerSpacing(float scaleFactor)
    {
        if (!CanScaleSelectedMarkerSpacing())
            return;

        List<(MarkerRef marker, ChartEvent evt)> sorted = GetSelectedMarkersSortedByTime();
        if (sorted.Count < 2)
            return;

        float startTime = sorted[0].evt.time;
        float endTime = sorted[sorted.Count - 1].evt.time;
        float currentSpan = Mathf.Max(0f, endTime - startTime);

        if (currentSpan <= 0f)
            currentSpan = snapMode != SnapMode.Off ? GetSnapIntervalSeconds() : 0.01f;

        float minSpan = snapMode != SnapMode.Off ? Mathf.Max(GetSnapIntervalSeconds(), 0.0001f) : 0.01f;
        float maxSpan = Mathf.Max(0f, chart.LengthSeconds - startTime);

        float newSpan = Mathf.Clamp(currentSpan * scaleFactor, minSpan, maxSpan);
        float step = sorted.Count > 1 ? newSpan / (sorted.Count - 1) : 0f;

        Undo.RecordObject(chart, "Scale Chart Marker Spacing");

        for (int i = 0; i < sorted.Count; i++)
        {
            float newTime = startTime + (step * i);

            if (snapMode != SnapMode.Off)
                newTime = SnapTime(newTime);
            else
                newTime = Mathf.Clamp(newTime, 0f, chart.LengthSeconds);

            sorted[i].evt.time = newTime;
        }

        chart.SortAllChannels();
        EditorUtility.SetDirty(chart);
        Repaint();
    }
}