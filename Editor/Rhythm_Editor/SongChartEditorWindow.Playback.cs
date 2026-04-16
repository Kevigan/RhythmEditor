using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow
{
    private void StartPreview()
    {
        if (chart == null || chart.audioClip == null)
            return;

        AudioUtilProxy.PlayClip(chart.audioClip, playheadTime);
        isPlaying = true;
        editorPlayStartDspTime = EditorApplication.timeSinceStartup;
        editorPlayStartSongTime = playheadTime;
    }

    private void PausePreview()
    {
        if (!isPlaying)
            return;

        playheadTime = GetCurrentPreviewTime();
        AudioUtilProxy.StopAllClips();
        isPlaying = false;
        Repaint();
    }

    private void StopPreview()
    {
        AudioUtilProxy.StopAllClips();
        isPlaying = false;
        playheadTime = 0f;
        Repaint();
    }

    private void RestartPreviewFromPlayhead()
    {
        AudioUtilProxy.StopAllClips();
        AudioUtilProxy.PlayClip(chart.audioClip, playheadTime);
        editorPlayStartDspTime = EditorApplication.timeSinceStartup;
        editorPlayStartSongTime = playheadTime;
        isPlaying = true;
    }

    private float GetCurrentPreviewTime()
    {
        if (!isPlaying || chart == null || chart.audioClip == null)
            return playheadTime;

        double elapsed = EditorApplication.timeSinceStartup - editorPlayStartDspTime;
        return Mathf.Clamp(editorPlayStartSongTime + (float)elapsed, 0f, chart.audioClip.length);
    }

    private void OnEditorUpdate()
    {
        double now = EditorApplication.timeSinceStartup;
        float deltaTime = Mathf.Max(0f, (float)(now - lastEditorUpdateTime));
        lastEditorUpdateTime = now;

        if (isHoldingPanLeft)
            PanTimeline(-1f, PanHoldSpeedNormalizedPerSecond * deltaTime);

        if (isHoldingPanRight)
            PanTimeline(1f, PanHoldSpeedNormalizedPerSecond * deltaTime);

        if (!isPlaying || chart == null || chart.audioClip == null)
            return;

        playheadTime = GetCurrentPreviewTime();

        if (playheadTime >= chart.audioClip.length)
        {
            isPlaying = false;
            AudioUtilProxy.StopAllClips();
            playheadTime = chart.audioClip.length;
        }

        Repaint();
    }
}