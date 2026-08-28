using System;
using System.Collections.Generic;
using UnityEngine;

namespace CafeSeatMapper.Domain
{
    [Serializable]
    public class SeatDefinition
    {
        public string seatId;
        public string displayCode;
        public string tableId;
        public string tableCode;
        public Vector2 normalizedPosition;
        public Vector2 normalizedSize = new(0.085f, 0.10f);
    }

    [CreateAssetMenu(fileName = "SeatLayout", menuName = "Cafe Seat Mapper/Seat Layout")]
    public class SeatLayoutAsset : ScriptableObject
    {
        public int layoutVersion = SeatGrid.LayoutVersion;
        public List<SeatDefinition> seats = new();
    }
}
