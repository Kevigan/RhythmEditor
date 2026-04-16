using System.Collections.Generic;
using System.Drawing.Drawing2D;
using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow : EditorWindow
{
    private const float TopBarHeight = 118f;
    private const float TimeRulerHeight = 28f;
    private const float WaveformHeight = 120f;
    private const float LaneHeight = 34f;
    private const float LaneGap = 6f;
    private const float LeftLabelWidth = 170f;
    private const float TimelinePadding = 12f;
    private const float MarkerLineWidth = 2f;
    private const float MarkerPickWidth = 10f;
    private const float PanButtonWidth = 28f;
    private const float PanHoldSpeedNormalizedPerSecond = 1.2f;

    private SongChart chart;
    private Vector2 scroll;
    private float zoomSeconds = 8f;
    private float timelineStartTime = 0f;
    private float playheadTime = 0f;
    private bool isPlaying;

    private WaveformCache waveformCache;
    private double editorPlayStartDspTime;
    private float editorPlayStartSongTime;
    private double lastEditorUpdateTime;

    private Rect scrollViewRect;
    private Rect rulerRect;
    private Rect waveformRect;
    private Rect panLeftButtonRect;
    private Rect panRightButtonRect;
    private Rect infoPanelRect;
    private readonly List<Rect> laneRects = new List<Rect>();

    private bool isScrubbingTimeline;

    private bool isBoxSelecting;
    private Vector2 selectionStart;
    private Vector2 selectionCurrent;

    private bool isDraggingMarkers;
    private float dragAnchorTime;
    private readonly List<DraggedMarker> draggedMarkers = new List<DraggedMarker>();

    private bool isPanningView;
    private Vector2 panStartMouseWindow;
    private float panStartTimelineStartTime;

    private bool isHoldingPanLeft;
    private bool isHoldingPanRight;

    private readonly HashSet<MarkerRef> selectedMarkers = new HashSet<MarkerRef>();

    private int selectedChannelIndex = -1;

    private BpmPatternPopupWindow bpmPatternPopup;
    private int bpmPopupChannelIndex = -1;

    private SnapMode snapMode = SnapMode.Off;
    private readonly List<CopiedMarkerData> copiedMarkers = new List<CopiedMarkerData>();

    [MenuItem("Window/Rhythm Editor/Song Chart Editor")]
    public static void Open()
    {
        GetWindow<SongChartEditorWindow>("Song Chart Editor");
    }

    private void OnEnable()
    {
        EditorApplication.update += OnEditorUpdate;
        lastEditorUpdateTime = EditorApplication.timeSinceStartup;
    }

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        StopPreview();

        if (bpmPatternPopup != null)
            bpmPatternPopup.Close();
    }

    private void OnSelectionChange()
    {
        if (Selection.activeObject is SongChart selectedChart)
        {
            chart = selectedChart;
            EnsureChartData();
            EnsureWaveformCache();
            selectedMarkers.Clear();
            ValidateSelectedChannelIndex();
            ClampTimelineViewToSong();
            Repaint();
        }
    }

    private void OnGUI()
    {
        HandleKeyboardInput(Event.current);
        DrawTopBar();

        if (chart == null)
        {
            DrawEmptyState();
            return;
        }

        if (chart.audioClip == null)
        {
            EditorGUILayout.HelpBox("SongChart has no AudioClip assigned.", MessageType.Warning);
            return;
        }

        EnsureChartData();
        EnsureWaveformCache();
        ValidateSelectedChannelIndex();
        ClampTimelineViewToSong();

        scrollViewRect = new Rect(0f, TopBarHeight, position.width, position.height - TopBarHeight);

        float contentWidth = Mathf.Max(100f, Mathf.Max(scrollViewRect.width - 16f, 100f) - LeftLabelWidth - (TimelinePadding * 2f));
        float infoPanelHeight = GetInfoPanelHeight(contentWidth);

        float totalHeight =
            TimelinePadding +
            TimeRulerHeight +
            4f +
            20f +
            4f +
            WaveformHeight +
            TimelinePadding +
            GetLanesHeight(chart) +
            16f +
            infoPanelHeight +
            24f;

        Rect viewRect = new Rect(0f, 0f, Mathf.Max(scrollViewRect.width - 16f, 100f), totalHeight);

        BuildLayoutRects(viewRect.width);
        HandlePreScrollViewMouse(Event.current);

        scroll = GUI.BeginScrollView(scrollViewRect, scroll, viewRect);

        DrawTimeRuler(rulerRect);
        DrawPanButtons();
        DrawWaveformArea(waveformRect);
        DrawLanes();
        DrawInfoPanel();

        if (isBoxSelecting)
            DrawSelectionBox();

        GUI.EndScrollView();

        HandleMouse();

        if (Event.current.type == EventType.MouseDown)
            GUI.FocusControl(null);
    }
}