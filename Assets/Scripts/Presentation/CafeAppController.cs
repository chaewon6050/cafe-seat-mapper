using System;
using System.Collections.Generic;
using System.Linq;
using CafeSeatMapper.Domain;
using CafeSeatMapper.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace CafeSeatMapper.Presentation
{
    public class CafeAppController : MonoBehaviour
    {
        private const int MaxOrderDigits = 4;
        private const float SeatMapPadding = .04f;
        private readonly Dictionary<string, int> ordersBySeat = new();
        private readonly Dictionary<string, Button> seatButtons = new();
        private SeatLayoutAsset layout;
        private JsonAssignmentRepository repository;
        private AppMode mode = AppMode.Idle;
        private string input = string.Empty;
        private int selectedOrder;
        private string moveSourceSeatId;
        private TMP_Text statusText;
        private TMP_Text inputText;
        private Button undoButton;
        private Transform seatArea;
        private GameObject modal;

        private void Awake()
        {
            Application.targetFrameRate = 20;
            QualitySettings.vSyncCount = 0;
            OnDemandRendering.renderFrameInterval = 2;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            layout = Resources.Load<SeatLayoutAsset>("Config/SeatLayout");
            if (layout != null && layout.layoutVersion < SeatGrid.LayoutVersion)
            {
                foreach (var seat in layout.seats) SeatGrid.SetCellFromPosition(seat, seat.normalizedPosition);
                layout.layoutVersion = SeatGrid.LayoutVersion;
            }
            if (layout == null || layout.seats.Count == 0)
            {
                Debug.LogError("좌석 배치 설정이 없습니다. Cafe 좌석 앱 > 프로젝트 초기 설정을 실행하세요.");
                return;
            }

            repository = new JsonAssignmentRepository();
            LoadAssignments();
            BuildInterface();
            Refresh();
        }

        private void LoadAssignments()
        {
            var validSeatIds = new HashSet<string>(layout.seats.Select(seat => seat.seatId));
            foreach (var assignment in repository.Load().assignments)
            {
                if (validSeatIds.Contains(assignment.seatId) && assignment.orderNumber > 0)
                    ordersBySeat[assignment.seatId] = assignment.orderNumber;
            }
        }

        private void BuildInterface()
        {
            var canvas = NewObject<Canvas>("CafeCanvas");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = NewObject<EventSystem>("EventSystem");
                eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }

            var root = Panel(canvas.transform, "Root", new Color(0.09f, 0.11f, 0.13f));
            Stretch(root.GetComponent<RectTransform>());
            statusText = Label(root.transform, "Status", 32, TextAlignmentOptions.Left);
            Place(statusText.rectTransform, new(0.025f, 0.91f), new(0.95f, 0.07f));

            var keypadPanel = Panel(root.transform, "Keypad", new Color(0.14f, 0.16f, 0.19f));
            Place(keypadPanel.GetComponent<RectTransform>(), new(0.025f, 0.07f), new(0.25f, 0.80f));
            inputText = Label(keypadPanel.transform, "OrderInput", 62, TextAlignmentOptions.Center);
            inputText.fontStyle = FontStyles.Bold;
            Place(inputText.rectTransform, new(0.06f, 0.80f), new(0.88f, 0.14f));
            CreateKeypad(keypadPanel.transform);

            var resetButton = Button(root.transform, "상태 초기화", new Color(0.58f, 0.20f, 0.18f), ConfirmStateReset);
            Place(resetButton.GetComponent<RectTransform>(), new(0.04f, 0.02f), new(0.14f, 0.05f));
            undoButton = Button(root.transform, "상태 초기화 되돌리기", new Color(0.20f, 0.38f, 0.28f), RestoreStateReset);
            Place(undoButton.GetComponent<RectTransform>(), new(0.19f, 0.02f), new(0.14f, 0.05f));

            var mapPanel = Panel(root.transform, "SeatMap", new Color(0.12f, 0.14f, 0.17f));
            Place(mapPanel.GetComponent<RectTransform>(), new(0.30f, 0.07f), new(0.675f, 0.80f));
            seatArea = mapPanel.transform;
            var mapBounds = SeatMapBounds.From(layout.seats, SeatMapPadding);
            foreach (var seat in layout.seats)
            {
                var currentSeat = seat;
                var button = Button(seatArea, currentSeat.displayCode, new Color(0.27f, 0.31f, 0.36f), () => SeatPressed(currentSeat));
                var mapRect = mapBounds.GetRect(currentSeat);
                Place(button.GetComponent<RectTransform>(), mapRect.position, mapRect.size);
                seatButtons[currentSeat.seatId] = button;
            }
        }

        private void CreateKeypad(Transform parent)
        {
            var keys = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "⌫", "0", "↵" };
            for (var index = 0; index < keys.Length; index++)
            {
                var key = keys[index];
                var column = index % 3;
                var row = index / 3;
                var action = key == "⌫" ? (Action)Backspace : key == "↵" ? Submit : () => AddDigit(key);
                var button = Button(parent, key, new Color(0.24f, 0.29f, 0.35f), action);
                Place(button.GetComponent<RectTransform>(), new(0.06f + column * 0.31f, 0.60f - row * 0.16f), new(0.27f, 0.12f));
            }
        }

        private void AddDigit(string digit)
        {
            if (mode != AppMode.Idle) return;
            if (input.Length >= MaxOrderDigits) { ShowToast("최대 4자리까지 입력할 수 있습니다."); return; }
            if (input.Length == 0 && digit == "0") return;
            input += digit;
            Refresh();
        }

        private void Backspace()
        {
            if (mode == AppMode.SelectingNewSeat || mode == AppMode.SelectingMoveTarget)
            {
                mode = AppMode.Idle; selectedOrder = 0; moveSourceSeatId = null; input = string.Empty; Refresh(); return;
            }
            if (input.Length > 0) input = input[..^1];
            Refresh();
        }

        private void Submit()
        {
            if (mode != AppMode.Idle) return;
            if (!int.TryParse(input, out selectedOrder) || selectedOrder <= 0) { ShowToast("주문 번호를 입력하세요."); return; }
            var existingSeat = ordersBySeat.FirstOrDefault(pair => pair.Value == selectedOrder).Key;
            if (!string.IsNullOrEmpty(existingSeat))
            {
                var code = GetSeat(existingSeat).displayCode;
                ShowConfirm($"주문 #{selectedOrder}는 이미 {code}에 있습니다. 계속 배정할까요?", "계속", () => { mode = AppMode.SelectingNewSeat; Refresh(); });
                return;
            }
            mode = AppMode.SelectingNewSeat;
            Refresh();
        }

        private void SeatPressed(SeatDefinition seat)
        {
            if (mode == AppMode.Idle)
            {
                if (!ordersBySeat.ContainsKey(seat.seatId)) { ShowToast("빈 좌석입니다."); return; }
                OpenManagement(seat); return;
            }
            if (mode == AppMode.SelectingNewSeat) { AssignNewSeat(seat); return; }
            if (mode == AppMode.SelectingMoveTarget) { MoveToSeat(seat); }
        }

        private void AssignNewSeat(SeatDefinition target)
        {
            if (ordersBySeat.TryGetValue(target.seatId, out var oldOrder))
            {
                ShowConfirm($"{target.displayCode}에는 주문 #{oldOrder}이 있습니다. 주문 #{selectedOrder}로 바꿀까요?", "덮어쓰기", () =>
                {
                    ordersBySeat[target.seatId] = selectedOrder; FinishMutation();
                });
                return;
            }
            ordersBySeat[target.seatId] = selectedOrder;
            FinishMutation();
        }

        private void OpenManagement(SeatDefinition seat)
        {
            var order = ordersBySeat[seat.seatId];
            ShowChoice($"{seat.displayCode} · 주문 #{order}", "서빙 완료", () => ConfirmServe(seat), "자리 이동", () => BeginMove(seat), "닫기", HideModal);
        }

        private void ConfirmServe(SeatDefinition seat)
        {
            var order = ordersBySeat[seat.seatId];
            ShowConfirm($"{seat.displayCode}의 주문 #{order}를 서빙 완료로 처리할까요?", "서빙 완료", () => { ordersBySeat.Remove(seat.seatId); FinishMutation(); });
        }

        private void BeginMove(SeatDefinition source)
        {
            moveSourceSeatId = source.seatId;
            selectedOrder = ordersBySeat[source.seatId];
            mode = AppMode.SelectingMoveTarget;
            HideModal(); Refresh();
        }

        private void MoveToSeat(SeatDefinition target)
        {
            if (target.seatId == moveSourceSeatId) { ShowToast("같은 좌석입니다. 다른 자리를 선택하세요."); return; }
            if (ordersBySeat.TryGetValue(target.seatId, out var oldOrder))
            {
                ShowConfirm($"{target.displayCode}의 주문 #{oldOrder}을 지우고 주문 #{selectedOrder}를 이동할까요?", "덮어쓰기", () =>
                {
                    ordersBySeat.Remove(moveSourceSeatId); ordersBySeat[target.seatId] = selectedOrder; FinishMutation();
                });
                return;
            }
            ordersBySeat.Remove(moveSourceSeatId); ordersBySeat[target.seatId] = selectedOrder;
            FinishMutation();
        }

        private void ConfirmStateReset()
        {
            if (mode != AppMode.Idle) return;
            var summary = ordersBySeat.Count == 0 ? "현재 활성 주문이 없습니다." : $"현재 활성 좌석은 {ordersBySeat.Count}개입니다.";
            ShowConfirm($"{summary}\n모든 좌석 상태를 초기화할까요?", "상태 초기화", () =>
            {
                repository.SaveUndo(ToSaveData()); ordersBySeat.Clear(); repository.Save(ToSaveData()); input = string.Empty; Refresh();
            });
        }

        private void RestoreStateReset()
        {
            if (!repository.HasUndo()) return;
            ShowConfirm("상태 초기화 직전의 주문 배정을 한 번 복원할까요?", "복원", () =>
            {
                ordersBySeat.Clear();
                foreach (var assignment in repository.LoadUndo().assignments) ordersBySeat[assignment.seatId] = assignment.orderNumber;
                repository.DeleteUndo(); repository.Save(ToSaveData()); Refresh();
            });
        }

        private void FinishMutation()
        {
            mode = AppMode.Idle; input = string.Empty; selectedOrder = 0; moveSourceSeatId = null;
            repository.DeleteUndo(); repository.Save(ToSaveData()); Refresh();
        }

        private AppSaveData ToSaveData() => new() { assignments = ordersBySeat.Select(pair => new SeatAssignment { seatId = pair.Key, orderNumber = pair.Value }).ToList() };
        private SeatDefinition GetSeat(string seatId) => layout.seats.First(seat => seat.seatId == seatId);

        private void Refresh()
        {
            if (inputText == null) return;
            inputText.text = string.IsNullOrEmpty(input) ? "—" : input;
            statusText.text = mode switch
            {
                AppMode.SelectingNewSeat => $"주문 #{selectedOrder}번을 배치할 좌석을 선택하세요. (취소: ⌫)",
                AppMode.SelectingMoveTarget => $"주문 #{selectedOrder}번을 이동할 새 좌석을 선택하세요. (취소: ⌫)",
                _ => "주문 번호를 입력하세요."
            };
            foreach (var seat in layout.seats)
            {
                var label = seatButtons[seat.seatId].GetComponentInChildren<TMP_Text>();
                label.text = ordersBySeat.TryGetValue(seat.seatId, out var order) ? $"{seat.displayCode}\n#{order}" : seat.displayCode;
                seatButtons[seat.seatId].GetComponent<Image>().color = ordersBySeat.ContainsKey(seat.seatId) ? new Color(0.86f, 0.44f, 0.12f) : new Color(0.27f, 0.31f, 0.36f);
            }
            if (undoButton != null) undoButton.gameObject.SetActive(repository.HasUndo());
        }

        private void ShowToast(string message) => ShowChoice(message, "확인", HideModal, null, null, null, null);
        private void ShowConfirm(string message, string confirmLabel, Action confirm) => ShowChoice(message, confirmLabel, confirm, "취소", HideModal, null, null);
        private void ShowChoice(string message, string firstLabel, Action firstAction, string secondLabel, Action secondAction, string thirdLabel, Action thirdAction)
        {
            HideModal();
            modal = Panel(transform.GetComponentInChildren<Canvas>().transform, "Modal", new Color(0f, 0f, 0f, 0.72f)); Stretch(modal.GetComponent<RectTransform>());
            var dialog = Panel(modal.transform, "Dialog", new Color(0.17f, 0.20f, 0.24f)); Place(dialog.GetComponent<RectTransform>(), new(0.29f, 0.30f), new(0.42f, 0.40f));
            var text = Label(dialog.transform, "Message", 30, TextAlignmentOptions.Center); text.text = message; Place(text.rectTransform, new(0.08f, 0.45f), new(0.84f, 0.42f));
            AddDialogButton(dialog.transform, firstLabel, firstAction, 0.31f, new Color(0.32f, 0.48f, 0.68f));
            if (secondLabel != null) AddDialogButton(dialog.transform, secondLabel, secondAction, 0.17f, new Color(0.34f, 0.36f, 0.40f));
            if (thirdLabel != null) AddDialogButton(dialog.transform, thirdLabel, thirdAction, 0.03f, new Color(0.34f, 0.36f, 0.40f));
        }

        private void AddDialogButton(Transform parent, string label, Action action, float y, Color color)
        {
            var button = Button(parent, label, color, action); Place(button.GetComponent<RectTransform>(), new(0.14f, y), new(0.72f, 0.11f));
        }
        private void HideModal() { if (modal != null) Destroy(modal); modal = null; }

        /// <summary>현재 배치의 실제 경계에 일정한 여백을 더해 지도 안에 표시합니다.</summary>
        private readonly struct SeatMapBounds
        {
            private readonly Vector2 minimum;
            private readonly Vector2 size;
            private readonly float padding;

            private SeatMapBounds(Vector2 minimum, Vector2 size, float padding)
            {
                this.minimum = minimum;
                this.size = size;
                this.padding = padding;
            }

            public static SeatMapBounds From(IEnumerable<SeatDefinition> seats, float padding)
            {
                var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                foreach (var seat in seats)
                {
                    minimum = Vector2.Min(minimum, seat.normalizedPosition);
                    maximum = Vector2.Max(maximum, seat.normalizedPosition + seat.normalizedSize);
                }
                return new SeatMapBounds(minimum, Vector2.Max(maximum - minimum, Vector2.one * .01f), padding);
            }

            public Rect GetRect(SeatDefinition seat)
            {
                var contentSize = Vector2.one * (1f - padding * 2f);
                var position = Vector2.one * padding + Vector2.Scale(seat.normalizedPosition - minimum, contentSize) / size;
                var seatSize = Vector2.Scale(seat.normalizedSize, contentSize) / size;
                return new Rect(position, seatSize);
            }
        }
        private static T NewObject<T>(string name) where T : Component => new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
        private static GameObject Panel(Transform parent, string name, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image)); panel.transform.SetParent(parent, false); panel.GetComponent<Image>().color = color; return panel;
        }
        private static TMP_Text Label(Transform parent, string name, int size, TextAlignmentOptions alignment)
        {
            var text = NewObject<TextMeshProUGUI>(name); text.transform.SetParent(parent, false); text.fontSize = size; text.alignment = alignment; text.color = Color.white; text.enableWordWrapping = true; return text;
        }
        private static Button Button(Transform parent, string label, Color color, Action action)
        {
            var buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button)); buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<Image>().color = color; var button = buttonObject.GetComponent<Button>(); button.onClick.AddListener(() => action?.Invoke());
            var text = Label(buttonObject.transform, "Label", 23, TextAlignmentOptions.Center); text.text = label; Stretch(text.rectTransform); return button;
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor + size;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
