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
        private const float ZoomMinimum = .5f;
        private const float ZoomMaximum = 2.5f;

        [SerializeField] private SeatLayoutAsset layout;
        [SerializeField] private SeatDefinition selectedSeat;
        [SerializeField] private bool moveWholeTable;
        [SerializeField] private bool showGrid = true;
        [SerializeField] private bool preventSeatOverlap = true;
        [SerializeField] private float layoutZoom = 1f;
        [SerializeField] private Vector2 layoutScroll;
        [SerializeField] private Color normalSeatColor = new(.12f, .38f, .72f);
        [SerializeField] private Color selectedSeatColor = new(.95f, .48f, .05f);
        [SerializeField] private Color seatTextColor = Color.white;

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
            EnsureGridLayout();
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
            EnsureGridLayout();
        }

        private void EnsureGridLayout()
        {
            if (layout == null || layout.layoutVersion >= SeatGrid.LayoutVersion) return;

            foreach (var seat in layout.seats) SeatGrid.SetCellFromPosition(seat, seat.normalizedPosition);
            layout.layoutVersion = SeatGrid.LayoutVersion;
            SaveLayout();
        }

        private void DrawControls()
        {
            EditorGUILayout.LabelField("실제 홀 배치", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "드래그: 좌석 이동 · Shift+드래그: 같은 테이블 이동 · Ctrl/⌘+트랙패드 스크롤: 확대/축소",
                MessageType.None);

            EditorGUILayout.LabelField($"고정 격자: {SeatGrid.Columns}열 × {SeatGrid.Rows}행 · 좌석 1개 = 격자 1칸", EditorStyles.miniLabel);
            moveWholeTable = EditorGUILayout.ToggleLeft("항상 같은 테이블 함께 이동", moveWholeTable);
            showGrid = EditorGUILayout.ToggleLeft("점선 격자 표시", showGrid);
            preventSeatOverlap = EditorGUILayout.ToggleLeft("다른 좌석과 겹치지 않기", preventSeatOverlap);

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
            var layoutRect = SeatLayoutGeometry.GetLayoutRect(canvasRect);

            EditorGUI.DrawRect(canvasRect, new Color(.08f, .10f, .12f));
            EditorGUI.DrawRect(layoutRect, new Color(.12f, .14f, .17f));
            HandleCanvasInput(canvasRect);
            DrawGrid(layoutRect);
            DrawSeats(canvasRect);
            EditorGUILayout.EndScrollView();
        }

        private void DrawGrid(Rect layoutRect)
        {
            if (!showGrid) return;
            Handles.color = new Color(1f, 1f, 1f, .16f);

            for (var column = 0; column <= SeatGrid.Columns; column++)
            {
                var x = Mathf.Lerp(layoutRect.xMin, layoutRect.xMax, column / (float)SeatGrid.Columns);
                Handles.DrawDottedLine(new Vector3(x, layoutRect.yMin), new Vector3(x, layoutRect.yMax), 4f);
            }
            for (var row = 0; row <= SeatGrid.Rows; row++)
            {
                var y = Mathf.Lerp(layoutRect.yMax, layoutRect.yMin, row / (float)SeatGrid.Rows);
                Handles.DrawDottedLine(new Vector3(layoutRect.xMin, y), new Vector3(layoutRect.xMax, y), 4f);
            }
        }

        private void DrawSeats(Rect canvasRect)
        {
            var labelStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel) { fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = seatTextColor;

            foreach (var seat in layout.seats)
            {
                var rect = SeatLayoutGeometry.GetDisplayRect(canvasRect, seat);
                EditorGUI.DrawRect(rect, seat == selectedSeat ? selectedSeatColor : normalSeatColor);
                GUI.Label(rect, seat.displayCode, labelStyle);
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
                changedDuringDrag = false;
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
            var rawPosition = selectedSeat.normalizedPosition + new Vector2(evt.delta.x / layoutRect.width, -evt.delta.y / layoutRect.height);
            var snappedPosition = SeatGrid.GetPosition(SeatGrid.GetNearestCell(rawPosition));
            var movingSeats = GetMovingSeats(movesTable).ToList();
            var delta = SeatLayoutGeometry.ClampGroupDelta(movingSeats, snappedPosition - selectedSeat.normalizedPosition);

            if (preventSeatOverlap && HasOccupiedTargetCell(delta, movingSeats))
            {
                Repaint();
                return;
            }

            RecordDragUndo();
            foreach (var seat in movingSeats) SeatGrid.SetCellFromPosition(seat, seat.normalizedPosition + delta, true);
            changedDuringDrag = true;
            EditorUtility.SetDirty(layout);
            Repaint();
        }

        private bool HasOccupiedTargetCell(Vector2 delta, IReadOnlyCollection<SeatDefinition> movingSeats)
        {
            var occupiedCells = new HashSet<Vector2Int>(
                layout.seats
                    .Where(seat => !movingSeats.Contains(seat))
                    .Select(SeatGrid.GetCell));

            foreach (var seat in movingSeats)
            {
                var targetCell = SeatGrid.GetNearestCell(seat.normalizedPosition + delta);
                if (!occupiedCells.Add(targetCell)) return true;
            }
            return false;
        }

        private IEnumerable<SeatDefinition> GetMovingSeats(bool movesTable)
        {
            return movesTable ? layout.seats.Where(seat => seat.tableId == selectedSeat.tableId) : new[] { selectedSeat };
        }

        private void DrawSelectedSeatInspector()
        {
            if (selectedSeat == null) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"선택: {selectedSeat.displayCode}", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var displayCode = EditorGUILayout.TextField("표시 코드", selectedSeat.displayCode);
            var cell = EditorGUILayout.Vector2IntField("격자 위치 (열, 행)", SeatGrid.GetCell(selectedSeat));
            if (!EditorGUI.EndChangeCheck()) return;

            Undo.RecordObject(layout, "좌석 속성 수정");
            selectedSeat.displayCode = displayCode;
            SeatGrid.SetCell(selectedSeat, cell);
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