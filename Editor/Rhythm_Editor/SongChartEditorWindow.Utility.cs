using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow
{
    private void EnsureChartData()
    {
        if (chart == null)
            return;

        chart.EnsureIds();
        chart.EnsureDefaultAssignedKeys();
        EditorUtility.SetDirty(chart);
    }

    private void EnsureWaveformCache()
    {
        if (chart == null || chart.audioClip == null)
        {
            waveformCache = null;
            return;
        }

        if (waveformCache != null && waveformCache.clip == chart.audioClip)
            return;

        waveformCache = WaveformCache.Build(chart.audioClip);
    }

    private void ValidateSelectedChannelIndex()
    {
        if (chart == null || chart.channels == null || chart.channels.Count == 0)
        {
            selectedChannelIndex = -1;
            return;
        }

        if (selectedChannelIndex < 0 || selectedChannelIndex >= chart.channels.Count || chart.channels[selectedChannelIndex] == null)
        {
            for (int i = 0; i < chart.channels.Count; i++)
            {
                if (chart.channels[i] != null)
                {
                    selectedChannelIndex = i;
                    return;
                }
            }

            selectedChannelIndex = -1;
        }
    }

    private bool IsValidChannelIndex(int index)
    {
        return chart != null &&
               chart.channels != null &&
               index >= 0 &&
               index < chart.channels.Count &&
               chart.channels[index] != null;
    }

    private ChartEvent GetEvent(MarkerRef marker)
    {
        if (!IsValidChannelIndex(marker.channelIndex))
            return null;

        return chart.channels[marker.channelIndex].GetEventById(marker.eventId);
    }

    private string GetKeyLabel(KeyCode keyCode)
    {
        switch (keyCode)
        {
            case KeyCode.None: return "-";
            case KeyCode.Alpha0: return "0";
            case KeyCode.Alpha1: return "1";
            case KeyCode.Alpha2: return "2";
            case KeyCode.Alpha3: return "3";
            case KeyCode.Alpha4: return "4";
            case KeyCode.Alpha5: return "5";
            case KeyCode.Alpha6: return "6";
            case KeyCode.Alpha7: return "7";
            case KeyCode.Alpha8: return "8";
            case KeyCode.Alpha9: return "9";
            default: return keyCode.ToString();
        }
    }

    private string BuildKeyboardHintText()
    {
        int count = chart.channels != null ? chart.channels.Count : 0;
        if (count <= 0)
            return string.Empty;

        int shown = Mathf.Min(count, 6);
        System.Collections.Generic.List<string> parts = new System.Collections.Generic.List<string>(shown);

        for (int i = 0; i < shown; i++)
        {
            ChartChannel channel = chart.channels[i];
            if (channel == null)
                continue;

            parts.Add($"[{GetKeyLabel(channel.assignedKey)}] {channel.channelName}");
        }

        string text = "Record keys: " + string.Join("   ", parts);

        if (count > shown)
            text += "   ...";

        return text;
    }

    private struct MarkerRef
    {
        public int channelIndex;
        public string eventId;

        public MarkerRef(int channelIndex, string eventId)
        {
            this.channelIndex = channelIndex;
            this.eventId = eventId;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (channelIndex * 397) ^ (eventId != null ? eventId.GetHashCode() : 0);
            }
        }

        public override bool Equals(object obj)
        {
            if (!(obj is MarkerRef other))
                return false;

            return channelIndex == other.channelIndex && eventId == other.eventId;
        }
    }

    private struct DraggedMarker
    {
        public MarkerRef marker;
        public float originalTime;
    }

    private struct HitResult
    {
        public bool hitMarker;
        public MarkerRef markerRef;
    }

    private sealed class WaveformCache
    {
        public AudioClip clip;
        public float[] samples;

        public static WaveformCache Build(AudioClip clip)
        {
            if (clip == null)
                return null;

            int sampleCount = clip.samples * clip.channels;
            if (sampleCount <= 0)
                return new WaveformCache { clip = clip, samples = new float[0] };

            float[] raw = new float[sampleCount];
            clip.GetData(raw, 0);

            if (clip.channels <= 1)
                return new WaveformCache { clip = clip, samples = raw };

            float[] mono = new float[clip.samples];
            for (int i = 0; i < clip.samples; i++)
            {
                float sum = 0f;
                int baseIndex = i * clip.channels;

                for (int c = 0; c < clip.channels; c++)
                    sum += raw[baseIndex + c];

                mono[i] = sum / clip.channels;
            }

            return new WaveformCache
            {
                clip = clip,
                samples = mono
            };
        }
    }

    private static class AudioUtilProxy
    {
        private static readonly System.Reflection.MethodInfo PlayPreviewClipMethod;
        private static readonly System.Reflection.MethodInfo StopAllPreviewClipsMethod;

        static AudioUtilProxy()
        {
            System.Type audioUtilType = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            if (audioUtilType != null)
            {
                PlayPreviewClipMethod = audioUtilType.GetMethod(
                    "PlayPreviewClip",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                    null,
                    new System.Type[] { typeof(AudioClip), typeof(int), typeof(bool) },
                    null);

                StopAllPreviewClipsMethod = audioUtilType.GetMethod(
                    "StopAllPreviewClips",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            }
        }

        public static void PlayClip(AudioClip clip, float startTimeSeconds)
        {
            if (clip == null || PlayPreviewClipMethod == null)
                return;

            int startSample = Mathf.Clamp(Mathf.FloorToInt(startTimeSeconds * clip.frequency), 0, clip.samples - 1);
            PlayPreviewClipMethod.Invoke(null, new object[] { clip, startSample, false });
        }

        public static void StopAllClips()
        {
            StopAllPreviewClipsMethod?.Invoke(null, null);
        }
    }
}

internal static class SongChartEditorMathExtensions
{
    public static int RoundToIntClamped(this float value, int min, int max)
    {
        return Mathf.Clamp(Mathf.RoundToInt(value), min, max);
    }
}