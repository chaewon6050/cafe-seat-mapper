#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using CafeSeatMapper.Domain;
using UnityEditor;
using UnityEngine;

namespace CafeSeatMapper.EditorTools
{
    public class SeatLayoutEditorWindow : EditorWindow
    {
        private const int GridDivisions = 20;
        private const float GlobalAlignmentThreshold = .018f;
        private const float ZoomMinimum = .5f;
        private const float ZoomMaximum = 2.5f;
        private const float OverlapTolerance = .000001f;

        [SerializeField] private SeatLayoutAsset layout;
        [SerializeField] private SeatDefinition selectedSeat;
        [SerializeField] private bool moveWholeTable;
        [SerializeField] private bool showAlignmentGuides = true;
        [SerializeField] private bool snapToAlignment = true;
        [SerializeField] private bool preventSeatOverlap = true;
        [SerializeField] private float sameTableMagnetRange = .045f;
        [SerializeField] private float layoutZoom = 1f;
        [SerializeField] private Vector2 layoutScroll;
        [SerializeField] private Color normalSeatColor = new(.12f, .38f, .72f);
        [SerializeField] private Color selectedSeatColor = new(.95f, .48f, .05f);
        [SerializeField] private Color seatTextColor = Color.white;

        private float? guideX;
        private float? guideY;
        private bool changedDuringDrag;
        private bool dragUndoRecorded;

        [MenuItem("Cafe 좌석 앱/좌석 배치 편집기")]
        public static void Open()
        {
            var window = GetWindow<SeatLayoutEditorWindow>("좌석 배치 편집기");
            window.minSize = new Vector2(760f, 620f);
        }

        private void OnEnable()
        {
            layout ??= AssetDatabase.LoadAssetAtPath<SeatLayoutAsset>(SeatLayoutEditorPaths.LayoutAsset);
            minSize = new Vector2(760f, 620f);
        }

        private void OnGUI()
        {
            if (layout == null)
            {
                DrawMissingLayoutMessage();
                return;
            }

            DrawControls();
            DrawCanvas();
            DrawSelectedSeatInspector();
        }

        private void DrawMissingLayoutMessage()
        {
            EditorGUILayout.HelpBox("먼저 Cafe 좌석 앱 > 프로젝트 초기 설정을 실행하세요.", MessageType.Info);
            if (!GUILayout.Button("프로젝트 초기 설정")) return;
            CafeProjectSetup.CreateProjectFiles();
            layout = AssetDatabase.LoadAssetAtPath<SeatLayoutAsset>(SeatLayoutEditorPaths.LayoutAsset);
        }

        private void DrawControls()
        {
            EditorGUILayout.LabelField("실제 홀 배치", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "드래그: 좌석 이동 · Shift+드래그: 같은 테이블 이동 · Ctrl/⌘+트랙패드 스크롤: 확대/축소",
                MessageType.None);

            moveWholeTable = EditorGUILayout.ToggleLeft("항상 같은 테이블 함께 이동", moveWholeTable);
            showAlignmentGuides = EditorGUILayout.ToggleLeft("점선 격자·정렬선 표시", showAlignmentGuides);
            snapToAlignment = EditorGUILayout.ToggleLeft("가까운 행·열에 자동 맞춤", snapToAlignment);
            preventSeatOverlap = EditorGUILayout.ToggleLeft("다른 좌석과 겹치지 않기", preventSeatOverlap);
            sameTableMagnetRange = EditorGUILayout.Slider("같은 테이블 자석 범위", sameTableMagnetRange, .01f, .10f);

            EditorGUILayout.BeginHorizontal();
            layoutZoom = EditorGUILayout.Slider("배치 화면 확대", layoutZoom, ZoomMinimum, ZoomMaximum);
            if (GUILayout.Button("100%", GUILayout.Width(60f))) layoutZoom = 1f;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("배치 화면 색상", EditorStyles.boldLabel);
            normalSeatColor = EditorGUILayout.ColorField("기본 좌석", normalSeatColor);
            selectedSeatColor = EditorGUILayout.ColorField("선택 좌석", selectedSeatColor);
            seatTextColor = EditorGUILayout.ColorField("좌석 글자", seatTextColor);
        }

        private void DrawCanvas()
        {
            layoutScroll = EditorGUILayout.BeginScrollView(layoutScroll, true, true, GUILayout.ExpandHeight(true));
            var canvasSize = SeatLayoutGeometry.CanvasSize * layoutZoom;
            var canvasRect = GUILayoutUtility.GetRect(canvasSize.x, canvasSize.y, GUILayout.ExpandWidth(false));

            EditorGUI.DrawRect(canvasRect, new Color(.08f, .10f, .12f));
            EditorGUI.DrawRect(SeatLayoutGeometry.GetLayoutRect(canvasRect), new Color(.12f, .14f, .17f));
            HandleCanvasInput(canvasRect);
            DrawGrid(canvasRect);
            DrawSeats(canvasRect);
            DrawAlignmentGuides(canvasRect);
            EditorGUILayout.EndScrollView();
        }

        private void DrawGrid(Rect canvasRect)
        {
            if (!showAlignmentGuides) return;
            var layoutRect = SeatLayoutGeometry.GetLayoutRect(canvasRect);
            Handles.color = new Color(1f, 1f, 1f, .12f);
            for (var line = 1; line < GridDivisions; line++)
            {
                var ratio = line / (float)GridDivisions;
                var x = Mathf.Lerp(layoutRect.xMin, layoutRect.xMax, ratio);
                var y = Mathf.Lerp(layoutRect.yMin, layoutRect.yMax, ratio);
                Handles.DrawDottedLine(new Vector3(x, layoutRect.yMin), new Vector3(x, layoutRect.yMax), 4f);
                Handles.DrawDottedLine(new Vector3(layoutRect.xMin, y), new Vector3(layoutRect.xMax, y), 4f);
            }
        }

        private void DrawSeats(Rect canvasRect)
        {
            var labelStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                fontStyle = FontStyle.Bold
            };
            labelStyle.normal.textColor = seatTextColor;

            foreach (var seat in layout.seats)
            {
                var rect = SeatLayoutGeometry.GetDisplayRect(canvasRect, seat);
                EditorGUI.DrawRect(rect, seat == selectedSeat ? selectedSeatColor : normalSeatColor);
                GUI.Label(rect, seat.displayCode, labelStyle);
            }
        }

        private void DrawAlignmentGuides(Rect canvasRect)
        {
            if (!showAlignmentGuides) return;
            var layoutRect = SeatLayoutGeometry.GetLayoutRect(canvasRect);
            Handles.color = new Color(.98f, .78f, .18f, .9f);
            if (guideX.HasValue)
            {
                var x = layoutRect.x + guideX.Value * layoutRect.width;
                Handles.DrawDottedLine(new Vector3(x, layoutRect.yMin), new Vector3(x, layoutRect.yMax), 3f);
            }
            if (guideY.HasValue)
            {
                var y = layoutRect.y + (1f - guideY.Value) * layoutRect.height;
                Handles.DrawDottedLine(new Vector3(layoutRect.xMin, y), new Vector3(layoutRect.xMax, y), 3f);
            }
        }

        private void HandleCanvasInput(Rect canvasRect)
        {
            var evt = Event.current;
            if (evt.type == EventType.MouseUp && evt.button == 0)
            {
                FinalizeDrag();
                return;
            }
            if (!canvasRect.Contains(evt.mousePosition)) return;

            if (evt.type == EventType.ScrollWheel && (evt.control || evt.command))
            {
                layoutZoom = Mathf.Clamp(layoutZoom * Mathf.Exp(-evt.delta.y * .08f), ZoomMinimum, ZoomMaximum);
                evt.Use();
                Repaint();
                return;
            }

            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                selectedSeat = layout.seats.LastOrDefault(seat => SeatLayoutGeometry.GetDisplayRect(canvasRect, seat).Contains(evt.mousePosition));
                guideX = null;
                guideY = null;
                dragUndoRecorded = false;
                Repaint();
                evt.Use();
                return;
            }

            if (evt.type == EventType.MouseDrag && evt.button == 0 && selectedSeat != null)
            {
                MoveSelectedSeat(canvasRect, evt);
                evt.Use();
            }
        }

        private void MoveSelectedSeat(Rect canvasRect, Event evt)
        {
            var movesTable = evt.shift || moveWholeTable;
            var layoutRect = SeatLayoutGeometry.GetLayoutRect(canvasRect);
            var selectedSize = SeatLayoutGeometry.GetSquareSize(selectedSeat);
            var rawPosition = selectedSeat.normalizedPosition + new Vector2(evt.delta.x / layoutRect.width, -evt.delta.y / layoutRect.height);
            var targetPosition = SeatLayoutGeometry.ClampPosition(rawPosition, selectedSize);
            var snappedPosition = snapToAlignment ? GetSnappedPosition(targetPosition, movesTable) : targetPosition;
            var movingSeats = GetMovingSeats(movesTable).ToList();
            var delta = SeatLayoutGeometry.ClampGroupDelta(movingSeats, snappedPosition - selectedSeat.normalizedPosition);

            if (preventSeatOverlap && IncreasesOverlap(delta, movingSeats))
            {
                guideX = null;
                guideY = null;
                Repaint();
                return;
            }

            RecordDragUndo();
            foreach (var seat in movingSeats)
            {
                seat.normalizedPosition += delta;
            }
            changedDuringDrag = true;
            EditorUtility.SetDirty(layout);
            Repaint();
        }

        private Vector2 GetSnappedPosition(Vector2 position, bool movesTable)
        {
            guideX = null;
            guideY = null;

            if (!movesTable && TryGetSameTableMagnetTarget(position, out var magnetTarget))
            {
                guideX = magnetTarget.x;
                guideY = magnetTarget.y;
                return SeatLayoutGeometry.ClampPosition(magnetTarget, SeatLayoutGeometry.GetSquareSize(selectedSeat));
            }

            foreach (var candidate in layout.seats.Where(seat => seat.seatId != selectedSeat.seatId && seat.tableId != selectedSeat.tableId))
            {
                if (!guideX.HasValue && Mathf.Abs(candidate.normalizedPosition.x - position.x) <= GlobalAlignmentThreshold)
                {
                    position.x = candidate.normalizedPosition.x;
                    guideX = position.x;
                }
                if (!guideY.HasValue && Mathf.Abs(candidate.normalizedPosition.y - position.y) <= GlobalAlignmentThreshold)
                {
                    position.y = candidate.normalizedPosition.y;
                    guideY = position.y;
                }
                if (guideX.HasValue && guideY.HasValue) break;
            }
            return position;
        }

        private bool TryGetSameTableMagnetTarget(Vector2 position, out Vector2 magnetTarget)
        {
            var closestDistance = sameTableMagnetRange * sameTableMagnetRange;
            magnetTarget = position;
            var selectedSize = SeatLayoutGeometry.GetSquareSize(selectedSeat);

            foreach (var candidate in layout.seats.Where(seat => seat.seatId != selectedSeat.seatId && seat.tableId == selectedSeat.tableId))
            {
                var candidateSize = SeatLayoutGeometry.GetSquareSize(candidate);
                var targets = new[]
                {
                    new Vector2(candidate.normalizedPosition.x - selectedSize.x, candidate.normalizedPosition.y),
                    new Vector2(candidate.normalizedPosition.x + candidateSize.x, candidate.normalizedPosition.y),
                    new Vector2(candidate.normalizedPosition.x, candidate.normalizedPosition.y - selectedSize.y),
                    new Vector2(candidate.normalizedPosition.x, candidate.normalizedPosition.y + candidateSize.y)
                };
                foreach (var target in targets)
                {
                    var distance = (position - target).sqrMagnitude;
                    if (distance >= closestDistance) continue;
                    closestDistance = distance;
                    magnetTarget = target;
                }
            }
            return closestDistance < sameTableMagnetRange * sameTableMagnetRange;
        }

        private bool IncreasesOverlap(Vector2 delta, IReadOnlyCollection<SeatDefinition> movingSeats)
        {
            var overlapBefore = 0f;
            var overlapAfter = 0f;

            foreach (var movingSeat in movingSeats)
            {
                var currentRect = SeatLayoutGeometry.GetNormalizedRect(movingSeat);
                var movedRect = SeatLayoutGeometry.GetNormalizedRect(movingSeat, movingSeat.normalizedPosition + delta);
                foreach (var otherSeat in layout.seats)
                {
                    if (movingSeats.Contains(otherSeat)) continue;
                    overlapBefore += SeatLayoutGeometry.OverlapArea(currentRect, SeatLayoutGeometry.GetNormalizedRect(otherSeat));
                    overlapAfter += SeatLayoutGeometry.OverlapArea(movedRect, SeatLayoutGeometry.GetNormalizedRect(otherSeat));
                }
            }
            return overlapAfter > overlapBefore + OverlapTolerance;
        }

        private IEnumerable<SeatDefinition> GetMovingSeats(bool movesTable)
        {
            return movesTable
                ? layout.seats.Where(seat => seat.tableId == selectedSeat.tableId)
                : new[] { selectedSeat };
        }

        private void DrawSelectedSeatInspector()
        {
            if (selectedSeat == null) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"선택: {selectedSeat.displayCode}", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var displayCode = EditorGUILayout.TextField("표시 코드", selectedSeat.displayCode);
            var position = EditorGUILayout.Vector2Field("위치 (0~1)", selectedSeat.normalizedPosition);
            var side = EditorGUILayout.Slider("좌석 한 변 크기", selectedSeat.normalizedSize.y, .02f, .12f);
            if (!EditorGUI.EndChangeCheck()) return;

            Undo.RecordObject(layout, "좌석 속성 수정");
            selectedSeat.displayCode = displayCode;
            selectedSeat.normalizedPosition = SeatLayoutGeometry.ClampPosition(position, SeatLayoutGeometry.GetNormalizedSquareSize(side));
            SeatLayoutGeometry.SetSquareSide(selectedSeat, side);
            SaveLayout();
        }

        private void RecordDragUndo()
        {
            if (dragUndoRecorded) return;
            Undo.RecordObject(layout, "좌석 배치 이동");
            dragUndoRecorded = true;
        }

        private void FinalizeDrag()
        {
            if (!changedDuringDrag) return;
            SaveLayout();
            changedDuringDrag = false;
            dragUndoRecorded = false;
        }

        private void SaveLayout()
        {
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif