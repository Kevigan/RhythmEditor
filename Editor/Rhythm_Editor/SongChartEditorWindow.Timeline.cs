using UnityEngine;

public partial class SongChartEditorWindow
{
    private void PanTimeline(float direction)
    {
        PanTimeline(direction, 0.15f);
    }

    private void PanTimeline(float direction, float normalizedAmount)
    {
        if (!CanPanTimeline())
            return;

        timelineStartTime += direction * (zoomSeconds * normalizedAmount);
        ClampTimelineViewToSong();
        Repaint();
    }

    private bool CanPanTimeline()
    {
        return chart != null && chart.audioClip != null && zoomSeconds < chart.LengthSeconds;
    }

    private float GetMinZoomSeconds()
    {
        return 0.25f;
    }

    private float GetMaxZoomSeconds()
    {
        if (chart == null || chart.audioClip == null)
            return 30f;

        return Mathf.Max(GetMinZoomSeconds(), chart.LengthSeconds);
    }

    private float GetMaxTimelineStart()
    {
        if (chart == null || chart.audioClip == null)
            return 0f;

        return Mathf.Max(0f, chart.LengthSeconds - zoomSeconds);
    }

    private void ClampTimelineViewToSong()
    {
        if (chart == null || chart.audioClip == null)
            return;

        zoomSeconds = Mathf.Clamp(zoomSeconds, GetMinZoomSeconds(), GetMaxZoomSeconds());
        timelineStartTime = Mathf.Clamp(timelineStartTime, 0f, GetMaxTimelineStart());
    }

    private bool IsTimeVisible(float time)
    {
        return time >= timelineStartTime && time <= timelineStartTime + zoomSeconds;
    }

    private float TimeToPixel(float time, Rect rect)
    {
        float normalized = Mathf.InverseLerp(timelineStartTime, timelineStartTime + zoomSeconds, time);
        return rect.x + normalized * rect.width;
    }

    private float PixelToTime(float pixelX, Rect rect)
    {
        float normalized = Mathf.InverseLerp(rect.x, rect.xMax, pixelX);
        return Mathf.Lerp(timelineStartTime, timelineStartTime + zoomSeconds, normalized);
    }

    private Rect GetNormalizedRect(Vector2 a, Vector2 b)
    {
        return Rect.MinMaxRect(
            Mathf.Min(a.x, b.x),
            Mathf.Min(a.y, b.y),
            Mathf.Max(a.x, b.x),
            Mathf.Max(a.y, b.y));
    }

    private float GetLanesHeight(SongChart currentChart)
    {
        if (currentChart == null || currentChart.channels == null || currentChart.channels.Count == 0)
            return 0f;

        return currentChart.channels.Count * LaneHeight + Mathf.Max(0, currentChart.channels.Count - 1) * LaneGap;
    }

    private float GetNiceTickStep(float secondsVisible)
    {
        if (secondsVisible <= 1f) return 0.05f;
        if (secondsVisible <= 2f) return 0.1f;
        if (secondsVisible <= 4f) return 0.25f;
        if (secondsVisible <= 8f) return 0.5f;
        if (secondsVisible <= 16f) return 1f;
        if (secondsVisible <= 32f) return 2f;
        if (secondsVisible <= 64f) return 5f;
        return 10f;
    }
}