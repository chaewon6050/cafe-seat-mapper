using UnityEngine;

namespace CafeSeatMapper.Domain
{
    /// <summary>좌석 배치의 유일한 격자 기준입니다. 모든 좌석은 정확히 한 칸을 차지합니다.</summary>
    public static class SeatGrid
    {
        public const int Columns = 25;
        public const int Rows = 16;
        public const int LayoutVersion = 2;

        public static Vector2 CellSize => new(1f / Columns, 1f / Rows);

        public static Vector2Int GetCell(SeatDefinition seat) => GetCellFromPosition(seat.normalizedPosition);

        public static Vector2Int GetCellFromPosition(Vector2 position)
        {
            return new Vector2Int(
                Mathf.Clamp(Mathf.FloorToInt(position.x * Columns), 0, Columns - 1),
                Mathf.Clamp(Mathf.FloorToInt(position.y * Rows), 0, Rows - 1));
        }

        public static Vector2Int GetNearestCell(Vector2 position)
        {
            return new Vector2Int(
                Mathf.Clamp(Mathf.RoundToInt(position.x * Columns), 0, Columns - 1),
                Mathf.Clamp(Mathf.RoundToInt(position.y * Rows), 0, Rows - 1));
        }

        public static Vector2 GetPosition(Vector2Int cell)
        {
            return new Vector2(
                Mathf.Clamp(cell.x, 0, Columns - 1) / (float)Columns,
                Mathf.Clamp(cell.y, 0, Rows - 1) / (float)Rows);
        }

        public static void SetCell(SeatDefinition seat, Vector2Int cell)
        {
            seat.normalizedPosition = GetPosition(cell);
            seat.normalizedSize = CellSize;
        }

        public static void SetCellFromPosition(SeatDefinition seat, Vector2 position, bool nearestCell = false)
        {
            SetCell(seat, nearestCell ? GetNearestCell(position) : GetCellFromPosition(position));
        }
    }
}