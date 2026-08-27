#if UNITY_EDITOR
using System.Collections.Generic;
using CafeSeatMapper.Domain;
using UnityEngine;

namespace CafeSeatMapper.EditorTools
{
    /// <summary>좌석의 정규화 좌표와 편집기 화면 좌표를 변환하는 공용 계산입니다.</summary>
    internal static class SeatLayoutGeometry
    {
        public const float CanvasWidth = 1680f;
        public const float CanvasHeight = 1160f;
        public const float DefaultSeatSide = .061f;
        public const float CanvasPadding = .04f;

        public static Vector2 CanvasSize => new(CanvasWidth, CanvasHeight);

        public static Rect GetLayoutRect(Rect canvas)
        {
            return new Rect(
                canvas.x + canvas.width * CanvasPadding,
                canvas.y + canvas.height * CanvasPadding,
                canvas.width * (1f - CanvasPadding * 2f),
                canvas.height * (1f - CanvasPadding * 2f));
        }

        public static Vector2 GetNormalizedSquareSize(float side) => new(side * CanvasHeight / CanvasWidth, side);

        public static Vector2 GetSquareSize(SeatDefinition seat) => GetNormalizedSquareSize(Mathf.Max(.001f, seat.normalizedSize.y));

        public static void SetSquareSide(SeatDefinition seat, float side) => seat.normalizedSize = GetNormalizedSquareSize(side);

        public static Vector2 ClampPosition(Vector2 position, Vector2 size)
        {
            return new Vector2(
                Mathf.Clamp(position.x, 0f, 1f - size.x),
                Mathf.Clamp(position.y, size.y, 1f));
        }

        /// <summary>테이블 전체 이동이 벽을 넘지 않도록, 모든 좌석에 공통으로 적용할 이동량을 제한합니다.</summary>
        public static Vector2 ClampGroupDelta(IEnumerable<SeatDefinition> seats, Vector2 desiredDelta)
        {
            var minimum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var maximum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);

            foreach (var seat in seats)
            {
                var size = GetSquareSize(seat);
                minimum.x = Mathf.Max(minimum.x, -seat.normalizedPosition.x);
                maximum.x = Mathf.Min(maximum.x, 1f - size.x - seat.normalizedPosition.x);
                minimum.y = Mathf.Max(minimum.y, size.y - seat.normalizedPosition.y);
                maximum.y = Mathf.Min(maximum.y, 1f - seat.normalizedPosition.y);
            }

            return new Vector2(
                Mathf.Clamp(desiredDelta.x, minimum.x, maximum.x),
                Mathf.Clamp(desiredDelta.y, minimum.y, maximum.y));
        }

        public static Rect GetNormalizedRect(SeatDefinition seat, Vector2? position = null) => new(position ?? seat.normalizedPosition, GetSquareSize(seat));

        public static Rect GetDisplayRect(Rect canvas, SeatDefinition seat)
        {
            var layoutRect = GetLayoutRect(canvas);
            var size = GetSquareSize(seat);
            var pixelSide = size.y * layoutRect.height;
            return new Rect(
                layoutRect.x + seat.normalizedPosition.x * layoutRect.width,
                layoutRect.y + (1f - seat.normalizedPosition.y - size.y) * layoutRect.height,
                pixelSide,
                pixelSide);
        }

        public static float OverlapArea(Rect first, Rect second)
        {
            var width = Mathf.Max(0f, Mathf.Min(first.xMax, second.xMax) - Mathf.Max(first.xMin, second.xMin));
            var height = Mathf.Max(0f, Mathf.Min(first.yMax, second.yMax) - Mathf.Max(first.yMin, second.yMin));
            return width * height;
        }
    }
}
#endif