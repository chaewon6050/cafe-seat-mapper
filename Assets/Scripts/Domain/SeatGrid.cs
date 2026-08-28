using System.Collections.Generic;
using UnityEngine;

namespace CafeSeatMapper.Domain
{
    /// <summary>좌석 배치의 유일한 격자 기준입니다. 좌석 위치와 크기는 모두 격자 칸 단위입니다.</summary>
    public static class SeatGrid
    {
        public const int Columns = 25;
        public const int Rows = 17;
        public const int LayoutVersion = 4;

        public static Vector2 CellSize => new(1f / Columns, 1f / Rows);
        public static Vector2Int GetCell(SeatDefinition seat) => GetCellFromPosition(seat.normalizedPosition);

        public static Vector2Int GetSizeInCells(SeatDefinition seat) => ClampSize(new Vector2Int(
            Mathf.RoundToInt(seat.normalizedSize.x * Columns),
            Mathf.RoundToInt(seat.normalizedSize.y * Rows)));

        public static Vector2Int ClampSize(Vector2Int size) => new(Mathf.Clamp(size.x, 1, Columns), Mathf.Clamp(size.y, 1, Rows));

        public static bool IsWithinGrid(Vector2Int cell, Vector2Int size)
        {
            size = ClampSize(size);
            return cell.x >= 0 && cell.y >= 0 && cell.x + size.x <= Columns && cell.y + size.y <= Rows;
        }

        public static Vector2Int ClampCell(Vector2Int cell, Vector2Int size)
        {
            size = ClampSize(size);
            return new Vector2Int(Mathf.Clamp(cell.x, 0, Columns - size.x), Mathf.Clamp(cell.y, 0, Rows - size.y));
        }

        public static Vector2Int GetCellFromPosition(Vector2 position) => new(
            Mathf.Clamp(Mathf.FloorToInt(position.x * Columns), 0, Columns - 1),
            Mathf.Clamp(Mathf.FloorToInt(position.y * Rows), 0, Rows - 1));

        public static Vector2Int GetNearestCell(Vector2 position) => new(
            Mathf.Clamp(Mathf.RoundToInt(position.x * Columns), 0, Columns - 1),
            Mathf.Clamp(Mathf.RoundToInt(position.y * Rows), 0, Rows - 1));

        public static Vector2 GetPosition(Vector2Int cell) => new(
            Mathf.Clamp(cell.x, 0, Columns - 1) / (float)Columns,
            Mathf.Clamp(cell.y, 0, Rows - 1) / (float)Rows);

        public static void SetCell(SeatDefinition seat, Vector2Int cell) => SetCell(seat, cell, GetSizeInCells(seat));

        public static void SetCell(SeatDefinition seat, Vector2Int cell, Vector2Int size)
        {
            size = ClampSize(size);
            cell = ClampCell(cell, size);
            seat.normalizedPosition = new Vector2(cell.x / (float)Columns, cell.y / (float)Rows);
            seat.normalizedSize = new Vector2(size.x / (float)Columns, size.y / (float)Rows);
        }

        public static void SetCellFromPosition(SeatDefinition seat, Vector2 position, bool nearestCell = false) =>
            SetCell(seat, nearestCell ? GetNearestCell(position) : GetCellFromPosition(position));

        public static IEnumerable<Vector2Int> GetOccupiedCells(SeatDefinition seat, Vector2Int cell)
        {
            var size = GetSizeInCells(seat);
            for (var row = cell.y; row < cell.y + size.y; row++)
            for (var column = cell.x; column < cell.x + size.x; column++)
                yield return new Vector2Int(column, row);
        }
    }
}
