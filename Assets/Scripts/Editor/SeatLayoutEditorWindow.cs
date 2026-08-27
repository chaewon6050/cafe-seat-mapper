#if UNITY_EDITOR
using System.Linq;
using CafeSeatMapper.Domain;
using UnityEditor;
using UnityEngine;

namespace CafeSeatMapper.EditorTools
{
    public class SeatLayoutEditorWindow : EditorWindow
    {
        private const string LayoutAssetPath = "Assets/Resources/Config/SeatLayout.asset";
        private SeatLayoutAsset layout;
        private SeatDefinition selected;
        private bool moveWholeTable;

        [MenuItem("Cafe 좌석 앱/좌석 배치 편집기")]
        public static void Open() => GetWindow<SeatLayoutEditorWindow>("좌석 배치 편집기");

        private void OnEnable() => layout = AssetDatabase.LoadAssetAtPath<SeatLayoutAsset>(LayoutAssetPath);

        private void OnGUI()
        {
            if (layout == null)
            {
                EditorGUILayout.HelpBox("먼저 Cafe 좌석 앱 > 프로젝트 초기 설정을 실행하세요.", MessageType.Info);
                if (GUILayout.Button("프로젝트 초기 설정")) CafeProjectSetup.CreateProjectFiles();
                return;
            }

            EditorGUILayout.LabelField("실제 홀 배치", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("좌석을 드래그해서 실제 위치로 옮기세요. Shift를 누른 채 드래그하면 같은 테이블의 모든 좌석이 함께 이동합니다.", MessageType.None);
            moveWholeTable = EditorGUILayout.ToggleLeft("항상 같은 테이블 함께 이동", moveWholeTable);
            var area = GUILayoutUtility.GetRect(420, 580, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(area, new Color(.12f, .14f, .17f));
            DrawGrid(area);
            HandlePointer(area);

            if (selected == null) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"선택: {selected.displayCode}", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            selected.displayCode = EditorGUILayout.TextField("표시 코드", selected.displayCode);
            selected.normalizedPosition = EditorGUILayout.Vector2Field("위치 (0~1)", selected.normalizedPosition);
            selected.normalizedSize = EditorGUILayout.Vector2Field("버튼 크기", selected.normalizedSize);
            if (EditorGUI.EndChangeCheck()) Save();
        }

        private void DrawGrid(Rect area)
        {
            Handles.color = new Color(1f, 1f, 1f, .12f);
            for (var line = 1; line < 10; line++)
            {
                var x = Mathf.Lerp(area.xMin, area.xMax, line / 10f); Handles.DrawLine(new Vector3(x, area.yMin), new Vector3(x, area.yMax));
                var y = Mathf.Lerp(area.yMin, area.yMax, line / 10f); Handles.DrawLine(new Vector3(area.xMin, y), new Vector3(area.xMax, y));
            }
            foreach (var seat in layout.seats)
            {
                var rect = ToRect(area, seat);
                EditorGUI.DrawRect(rect, seat == selected ? new Color(.95f, .55f, .15f) : new Color(.25f, .48f, .72f));
                GUI.Label(rect, seat.displayCode, EditorStyles.centeredGreyMiniLabel);
            }
        }

        private void HandlePointer(Rect area)
        {
            var evt = Event.current;
            if (!area.Contains(evt.mousePosition)) return;
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                selected = layout.seats.LastOrDefault(seat => ToRect(area, seat).Contains(evt.mousePosition));
                Repaint(); evt.Use(); return;
            }
            if (evt.type == EventType.MouseDrag && evt.button == 0 && selected != null)
            {
                var delta = new Vector2(evt.delta.x / area.width, -evt.delta.y / area.height);
                if (evt.shift || moveWholeTable)
                {
                    foreach (var seat in layout.seats.Where(seat => seat.tableId == selected.tableId)) seat.normalizedPosition = Clamp(seat.normalizedPosition + delta, seat.normalizedSize);
                }
                else selected.normalizedPosition = Clamp(selected.normalizedPosition + delta, selected.normalizedSize);
                Save(); Repaint(); evt.Use();
            }
        }

        private static Rect ToRect(Rect area, SeatDefinition seat)
        {
            var size = new Vector2(seat.normalizedSize.x * area.width, seat.normalizedSize.y * area.height);
            return new Rect(area.x + seat.normalizedPosition.x * area.width, area.y + (1f - seat.normalizedPosition.y - seat.normalizedSize.y) * area.height, size.x, size.y);
        }
        private static Vector2 Clamp(Vector2 position, Vector2 size) => new(Mathf.Clamp(position.x, 0, 1 - size.x), Mathf.Clamp(position.y, size.y, 1));
        private void Save() { EditorUtility.SetDirty(layout); AssetDatabase.SaveAssets(); }
    }
}
#endif
