using UnityEditor;
using UnityEngine;

public partial class SongChartEditorWindow
{
    private void HandleMouse()
    {
        if (chart == null || chart.audioClip == null)
            return;

        Event e = Event.current;
        if (e == null)
            return;

        if (!scrollViewRect.Contains(e.mousePosition))
        {
            if (e.type == EventType.MouseUp)
                StopPanButtonHold();

            return;
        }

        Vector2 mouse = WindowToContentMouse(e.mousePosition);

        if (e.type == EventType.MouseDown && e.button == 2)
        {
            if (waveformRect.Contains(mouse) || rulerRect.Contains(mouse))
            {
                isPanningView = true;
                panStartMouseWindow = e.mousePosition;
                panStartTimelineStartTime = timelineStartTime;
                GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
                e.Use();
                return;
            }
        }

        if (e.type == EventType.MouseDrag && e.button == 2)
        {
            if (isPanningView)
            {
                float deltaPixels = e.mousePosition.x - panStartMouseWindow.x;
                float secondsPerPixel = waveformRect.width > 0f ? zoomSeconds / waveformRect.width : 0f;
                timelineStartTime = panStartTimelineStartTime - (deltaPixels * secondsPerPixel);
                ClampTimelineViewToSong();
                Repaint();
                e.Use();
                return;
            }
        }

        if (e.type == EventType.MouseUp && e.button == 2)
        {
            if (isPanningView)
            {
                isPanningView = false;
                GUIUtility.hotControl = 0;
                e.Use();
                return;
            }
        }

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            if (panLeftButtonRect.Contains(mouse))
            {
                StartPanButtonHold(true);
                PanTimeline(-1f, 0.18f);
                e.Use();
                return;
            }

            if (panRightButtonRect.Contains(mouse))
            {
                StartPanButtonHold(false);
                PanTimeline(1f, 0.18f);
                e.Use();
                return;
            }

            if (rulerRect.Contains(mouse))
            {
                isScrubbingTimeline = true;
                SetPlayheadFromRect(mouse.x, rulerRect);
                GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
                e.Use();
                return;
            }

            HitResult waveformHit = HitTestMarkers(waveformRect, mouse, selectedChannelIndex);
            if (waveformRect.Contains(mouse))
            {
                HandleLeftMouseDownInWaveform(mouse, waveformRect, waveformHit);
                e.Use();
                return;
            }

            int laneIndex = GetLaneIndexAtPoint(mouse);
            if (laneIndex >= 0)
            {
                selectedChannelIndex = laneIndex;

                HitResult laneHit = HitTestMarkers(laneRects[laneIndex], mouse, laneIndex);
                HandleLeftMouseDownInMarkerArea(mouse, laneRects[laneIndex], laneHit, laneIndex);
                e.Use();
                return;
            }
        }

        if (e.type == EventType.MouseDrag && e.button == 0)
        {
            if (isScrubbingTimeline)
            {
                SetPlayheadFromRect(mouse.x, rulerRect);
                e.Use();
                return;
            }

            if (isDraggingMarkers)
            {
                float currentTime = Mathf.Clamp(PixelToTime(mouse.x, waveformRect), 0f, chart.LengthSeconds);
                MoveDraggedMarkers(currentTime - dragAnchorTime);
                e.Use();
                return;
            }

            if (isBoxSelecting)
            {
                selectionCurrent = mouse;
                Repaint();
                e.Use();
                return;
            }
        }

        if (e.type == EventType.MouseUp && e.button == 0)
        {
            StopPanButtonHold();

            if (isScrubbingTimeline)
            {
                isScrubbingTimeline = false;
                GUIUtility.hotControl = 0;
                e.Use();
                return;
            }

            if (isDraggingMarkers)
            {
                FinalizeDraggedMarkers();
                isDraggingMarkers = false;
                draggedMarkers.Clear();
                GUIUtility.hotControl = 0;
                e.Use();
                return;
            }

            if (isBoxSelecting)
            {
                isBoxSelecting = false;
                SelectMarkersInRect(GetNormalizedRect(selectionStart, selectionCurrent));
                GUIUtility.hotControl = 0;
                e.Use();
                return;
            }
        }

        if (e.type == EventType.MouseDown && e.button == 1)
        {
            if (waveformRect.Contains(mouse))
            {
                HitResult hit = HitTestMarkers(waveformRect, mouse, selectedChannelIndex);
                ShowWaveformContextMenu(hit, PixelToTime(mouse.x, waveformRect));
                e.Use();
                return;
            }

            int laneIndex = GetLaneIndexAtPoint(mouse);
            if (laneIndex >= 0)
            {
                selectedChannelIndex = laneIndex;
                HitResult hit = HitTestMarkers(laneRects[laneIndex], mouse, laneIndex);
                ShowLaneContextMenu(laneIndex, hit, PixelToTime(mouse.x, laneRects[laneIndex]));
                e.Use();
                return;
            }
        }
    }

    private void StartPanButtonHold(bool left)
    {
        if (!CanPanTimeline())
            return;

        isHoldingPanLeft = left;
        isHoldingPanRight = !left;
        GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
        Repaint();
    }

    private void StopPanButtonHold()
    {
        if (!isHoldingPanLeft && !isHoldingPanRight)
            return;

        isHoldingPanLeft = false;
        isHoldingPanRight = false;
        GUIUtility.hotControl = 0;
        Repaint();
    }

    private Vector2 WindowToContentMouse(Vector2 windowMouse)
    {
        return new Vector2(
            windowMouse.x + scroll.x,
            (windowMouse.y - scrollViewRect.y) + scroll.y
        );
    }

    private void HandleLeftMouseDownInWaveform(Vector2 mouse, Rect areaRect, HitResult hit)
    {
        if (!IsValidChannelIndex(selectedChannelIndex))
            return;

        if (hit.hitMarker)
        {
            MarkerRef id = hit.markerRef;

            if (!selectedMarkers.Contains(id))
            {
                selectedMarkers.Clear();
                selectedMarkers.Add(id);
            }

            BeginMarkerDrag(PixelToTime(mouse.x, areaRect));
            GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
            Repaint();
            return;
        }

        selectedMarkers.Clear();
        isBoxSelecting = true;
        selectionStart = mouse;
        selectionCurrent = mouse;
        GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
        Repaint();
    }

    private void HandleLeftMouseDownInMarkerArea(Vector2 mouse, Rect areaRect, HitResult hit, int laneIndex)
    {
        selectedChannelIndex = laneIndex;

        if (hit.hitMarker)
        {
            MarkerRef id = hit.markerRef;

            if (!selectedMarkers.Contains(id))
            {
                selectedMarkers.Clear();
                selectedMarkers.Add(id);
            }

            BeginMarkerDrag(PixelToTime(mouse.x, areaRect));
            GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
            Repaint();
            return;
        }

        selectedMarkers.Clear();
        isBoxSelecting = true;
        selectionStart = mouse;
        selectionCurrent = mouse;
        GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
        Repaint();
    }

    private void HandlePreScrollViewMouse(Event e)
    {
        if (chart == null || chart.audioClip == null)
            return;

        if (e == null)
            return;

        if (e.type != EventType.ScrollWheel)
            return;

        if (!scrollViewRect.Contains(e.mousePosition))
            return;

        Vector2 mouse = WindowToContentMouse(e.mousePosition);
        bool ctrl = e.control || e.command;

        if (ctrl && selectedMarkers.Count >= 2 && (waveformRect.Contains(mouse) || GetLaneIndexAtPoint(mouse) >= 0))
        {
            float scaleFactor = e.delta.y > 0f ? 0.92f : 1.08f;
            ScaleSelectedMarkerSpacing(scaleFactor);
            e.Use();
            return;
        }

        if (waveformRect.Contains(mouse))
        {
            ZoomAtMouse(mouse.x, e.delta.y);
            e.Use();
        }
    }

    private void SetPlayheadFromRect(float mouseX, Rect rect)
    {
        playheadTime = Mathf.Clamp(PixelToTime(mouseX, rect), 0f, chart.LengthSeconds);

        if (isPlaying)
            RestartPreviewFromPlayhead();

        Repaint();
    }

    private void ZoomAtMouse(float mouseX, float scrollDeltaY)
    {
        if (chart == null || chart.audioClip == null)
            return;

        float oldZoom = zoomSeconds;
        float hoveredTime = Mathf.Clamp(PixelToTime(mouseX, waveformRect), 0f, chart.LengthSeconds);

        float zoomMultiplier = scrollDeltaY > 0f ? 1.1f : 0.9f;
        float newZoom = Mathf.Clamp(oldZoom * zoomMultiplier, GetMinZoomSeconds(), GetMaxZoomSeconds());

        if (Mathf.Approximately(newZoom, oldZoom))
            return;

        float normalizedMouse = Mathf.InverseLerp(waveformRect.x, waveformRect.xMax, mouseX);
        zoomSeconds = newZoom;
        timelineStartTime = hoveredTime - (normalizedMouse * zoomSeconds);

        ClampTimelineViewToSong();
        Repaint();
    }

    private void HandleKeyboardInput(Event e)
    {
        if (chart == null || chart.channels == null || chart.channels.Count == 0)
            return;

        if (e == null || e.type != EventType.KeyDown)
            return;

        if (EditorGUIUtility.editingTextField)
            return;

        bool ctrl = e.control || e.command;
        bool shift = e.shift;

        if (e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace)
        {
            if (selectedMarkers.Count > 0)
            {
                DeleteSelectedMarkers();
                e.Use();
            }
            return;
        }

        if (ctrl && e.keyCode == KeyCode.C)
        {
            CopySelectedMarkers();
            e.Use();
            return;
        }

        if (ctrl && e.keyCode == KeyCode.V)
        {
            PasteCopiedMarkersAt(playheadTime);
            e.Use();
            return;
        }

        if (ctrl && e.keyCode == KeyCode.D)
        {
            DuplicateSelectedMarkers();
            e.Use();
            return;
        }

        if (ctrl && e.keyCode == KeyCode.A)
        {
            SelectAllMarkersInSelectedChannel();
            e.Use();
            return;
        }

        if (e.keyCode == KeyCode.Escape)
        {
            selectedMarkers.Clear();
            Repaint();
            e.Use();
            return;
        }

        if (e.keyCode == KeyCode.LeftArrow)
        {
            float delta = shift ? -0.01f : -0.005f;
            NudgeSelectedMarkers(delta);
            e.Use();
            return;
        }

        if (e.keyCode == KeyCode.RightArrow)
        {
            float delta = shift ? 0.01f : 0.005f;
            NudgeSelectedMarkers(delta);
            e.Use();
            return;
        }

        int channelIndex = FindChannelIndexForKey(e.keyCode);
        if (channelIndex < 0)
            return;

        AddMarkerFromKeyboard(channelIndex);
        e.Use();
    }
}