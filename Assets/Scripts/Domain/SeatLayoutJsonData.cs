using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CafeSeatMapper.Domain
{
    [Serializable]
    public class SeatLayoutJsonData
    {
        public int schemaVersion = 1;
        public int gridColumns = SeatGrid.Columns;
        public int gridRows = SeatGrid.Rows;
        public List<SeatLayoutJsonSeat> seats = new();
    }

    [Serializable]
    public class SeatLayoutJsonSeat
    {
        public string seatId;
        public string displayCode;
        public string tableId;
        public string tableCode;
        public int column;
        public int row;
        public int width = 1;
        public int height = 1;
    }

    /// <summary>Unity 편집용 에셋과 Unity/PWA 공용 JSON 사이의 단일 변환·검증 규칙입니다.</summary>
    public static class SeatLayoutJsonMapper
    {
        public static bool TryCreate(SeatLayoutAsset layout, out SeatLayoutJsonData data, out string error)
        {
            data = new SeatLayoutJsonData();
            error = null;
            if (layout == null) { error = "SeatLayout.asset을 찾을 수 없습니다."; return false; }

            foreach (var seat in layout.seats)
            {
                var cell = SeatGrid.GetCell(seat);
                var size = SeatGrid.GetSizeInCells(seat);
                data.seats.Add(new SeatLayoutJsonSeat
                {
                    seatId = seat.seatId, displayCode = seat.displayCode, tableId = seat.tableId, tableCode = seat.tableCode,
                    column = cell.x, row = cell.y, width = size.x, height = size.y
                });
            }
            return TryValidate(data, out error);
        }

        public static bool TryApply(SeatLayoutJsonData data, SeatLayoutAsset layout, out string error)
        {
            if (!TryValidate(data, out error)) return false;
            layout.seats = data.seats.Select(jsonSeat =>
            {
                var seat = new SeatDefinition
                {
                    seatId = jsonSeat.seatId, displayCode = jsonSeat.displayCode,
                    tableId = jsonSeat.tableId, tableCode = jsonSeat.tableCode
                };
                SeatGrid.SetCell(seat, new Vector2Int(jsonSeat.column, jsonSeat.row), new Vector2Int(jsonSeat.width, jsonSeat.height));
                return seat;
            }).ToList();
            layout.layoutVersion = SeatGrid.LayoutVersion;
            return true;
        }

        public static bool TryCreateSeats(SeatLayoutJsonData data, out List<SeatDefinition> seats, out string error)
        {
            seats = null;
            if (!TryValidate(data, out error)) return false;
            seats = data.seats.Select(jsonSeat =>
            {
                var seat = new SeatDefinition
                {
                    seatId = jsonSeat.seatId, displayCode = jsonSeat.displayCode,
                    tableId = jsonSeat.tableId, tableCode = jsonSeat.tableCode
                };
                SeatGrid.SetCell(seat, new Vector2Int(jsonSeat.column, jsonSeat.row), new Vector2Int(jsonSeat.width, jsonSeat.height));
                return seat;
            }).ToList();
            return true;
        }

        public static bool TryValidate(SeatLayoutJsonData data, out string error)
        {
            error = null;
            if (data == null || data.seats == null || data.seats.Count == 0) { error = "좌석 목록이 비어 있습니다."; return false; }
            if (data.schemaVersion != 1) { error = $"지원하지 않는 배치 JSON 버전입니다: {data.schemaVersion}"; return false; }
            if (data.gridColumns != SeatGrid.Columns || data.gridRows != SeatGrid.Rows)
            {
                error = $"이 앱은 {SeatGrid.Columns}×{SeatGrid.Rows} 격자만 지원합니다. JSON은 {data.gridColumns}×{data.gridRows}입니다.";
                return false;
            }

            var seatIds = new HashSet<string>();
            var displayCodes = new HashSet<string>();
            var occupied = new HashSet<Vector2Int>();
            foreach (var seat in data.seats)
            {
                if (string.IsNullOrWhiteSpace(seat.seatId) || string.IsNullOrWhiteSpace(seat.displayCode) ||
                    string.IsNullOrWhiteSpace(seat.tableId) || string.IsNullOrWhiteSpace(seat.tableCode))
                { error = "각 좌석에는 seatId, 표시 코드, 테이블 ID와 코드가 모두 필요합니다."; return false; }
                if (!seatIds.Add(seat.seatId)) { error = $"중복 seatId: {seat.seatId}"; return false; }
                if (!displayCodes.Add(seat.displayCode)) { error = $"중복 표시 코드: {seat.displayCode}"; return false; }

                var cell = new Vector2Int(seat.column, seat.row);
                var size = new Vector2Int(seat.width, seat.height);
                if (size.x < 1 || size.y < 1 || size.x > SeatGrid.Columns || size.y > SeatGrid.Rows || !SeatGrid.IsWithinGrid(cell, size))
                { error = $"{seat.displayCode}의 위치 또는 크기가 격자 범위를 벗어났습니다."; return false; }

                var temporarySeat = new SeatDefinition { normalizedSize = new Vector2(size.x / (float)SeatGrid.Columns, size.y / (float)SeatGrid.Rows) };
                foreach (var occupiedCell in SeatGrid.GetOccupiedCells(temporarySeat, cell))
                    if (!occupied.Add(occupiedCell)) { error = $"{seat.displayCode}가 다른 좌석과 겹칩니다."; return false; }
            }
            return true;
        }
    }
}
