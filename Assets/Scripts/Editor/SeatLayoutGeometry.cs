#if UNITY_EDITOR
using System.Collections.Generic;
using CafeSeatMapper.Domain;
using UnityEngine;

namespace CafeSeatMapper.EditorTools
{
    /// <summary>25×16 좌석 격자를 편집기 화면 좌표로 변환합니다.</summary>
    internal static class SeatLayoutGeometry
    {
        // 캔버스와 격자판의 비율을 25:16으로 맞춰 모든 셀을 화면에서 정사각형으로 표시합니다.
        public const float CanvasWidth = 1750f;
        public const float CanvasHeight = 1120f;
        public const float CanvasPadding = .04f;

        public static Vector2 CanvasSize => new(CanvasWidth, CanvasHeight);
        public static Vector2 GridCellSize => SeatGrid.CellSize;

        public static Rect GetLayoutRect(Rect canvas)
        {
            return new Rect(
                canvas.x + canvas.width * CanvasPadding,
                canvas.y + canvas.height * CanvasPadding,
                canvas.width * (1f - CanvasPadding * 2f),
                canvas.height * (1f - CanvasPadding * 2f));
        }

        /// <summary>테이블 전체 이동이 격자판 밖으로 나가지 않도록 공통 이동량을 제한합니다.</summary>
        public static Vector2 ClampGroupDelta(IEnumerable<SeatDefinition> seats, Vector2 desiredDelta)
        {
            var minimum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var maximum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);

            foreach (var seat in seats)
            {
                minimum.x = Mathf.Max(minimum.x, -seat.normalizedPosition.x);
                maximum.x = Mathf.Min(maximum.x, 1f - GridCellSize.x - seat.normalizedPosition.x);
                minimum.y = Mathf.Max(minimum.y, -seat.normalizedPosition.y);
                maximum.y = Mathf.Min(maximum.y, 1f - GridCellSize.y - seat.normalizedPosition.y);
            }

            return new Vector2(
                Mathf.Clamp(desiredDelta.x, minimum.x, maximum.x),
                Mathf.Clamp(desiredDelta.y, minimum.y, maximum.y));
        }

        public static Rect GetDisplayRect(Rect canvas, SeatDefinition seat)
        {
            var layoutRect = GetLayoutRect(canvas);
            var pixelSide = GridCellSize.y * layoutRect.height;
            return new Rect(
                layoutRect.x + seat.normalizedPosition.x * layoutRect.width,
                layoutRect.y + (1f - seat.normalizedPosition.y - GridCellSize.y) * layoutRect.height,
                pixelSide,
                pixelSide);
        }
    }
}
#endif