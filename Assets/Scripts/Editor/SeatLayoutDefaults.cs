#if UNITY_EDITOR
using System.Collections.Generic;
using CafeSeatMapper.Domain;
using UnityEngine;

namespace CafeSeatMapper.EditorTools
{
    /// <summary>새 프로젝트에 한 번만 적용하는 기본 좌석 구성입니다.</summary>
    internal static class SeatLayoutDefaults
    {
        private const float SeatSpacingX = .062f;
        private const float SeatSpacingY = .072f;

        private static readonly TableSeed[] Tables =
        {
            new("FW1", 9, new Vector2(.08f, .74f)), new("FW2", 5, new Vector2(.27f, .74f)),
            new("FA1", 4, new Vector2(.08f, .54f)), new("FA2", 2, new Vector2(.27f, .54f)), new("FA3", 4, new Vector2(.43f, .54f)),
            new("SW1", 5, new Vector2(.08f, .33f)), new("SW2", 5, new Vector2(.27f, .33f)),
            new("BW1", 5, new Vector2(.60f, .74f)), new("BW2", 9, new Vector2(.78f, .74f)),
            new("BA1", 12, new Vector2(.56f, .45f)), new("BA2", 10, new Vector2(.78f, .45f)),
            new("CW1", 2, new Vector2(.57f, .16f)), new("CW2", 1, new Vector2(.70f, .16f)), new("CW3", 5, new Vector2(.80f, .16f)),
            new("CA1", 8, new Vector2(.30f, .14f))
        };

        public static List<SeatDefinition> CreateSeats()
        {
            var seats = new List<SeatDefinition>();
            foreach (var table in Tables) AddTable(seats, table);
            foreach (var seat in seats) SeatGrid.SetCellFromPosition(seat, seat.normalizedPosition);
            return seats;
        }

        private static void AddTable(List<SeatDefinition> seats, TableSeed table)
        {
            var tableId = table.code[..2].ToLowerInvariant() + "-" + table.code[2..];
            var columns = table.seatCount > 6 ? 3 : 2;
            for (var index = 0; index < table.seatCount; index++)
            {
                var column = index % columns;
                var row = index / columns;
                seats.Add(new SeatDefinition
                {
                    seatId = $"{tableId}-seat-{index + 1}",
                    tableId = tableId,
                    tableCode = table.code,
                    displayCode = $"{table.code}-{index + 1}",
                    normalizedPosition = table.origin + new Vector2(column * SeatSpacingX, -row * SeatSpacingY),
                    normalizedSize = SeatGrid.CellSize
                });
            }
        }

        private readonly struct TableSeed
        {
            public readonly string code;
            public readonly int seatCount;
            public readonly Vector2 origin;

            public TableSeed(string code, int seatCount, Vector2 origin)
            {
                this.code = code;
                this.seatCount = seatCount;
                this.origin = origin;
            }
        }
    }
}
#endif
