using System;
using System.Collections.Generic;

namespace CafeSeatMapper.Domain
{
    public enum AppMode { Idle, SelectingNewSeat, SelectingMoveTarget }

    [Serializable]
    public class SeatAssignment
    {
        public string seatId;
        public int orderNumber;
    }

    [Serializable]
    public class AppSaveData
    {
        public int schemaVersion = 1;
        public string savedAtUtc;
        public List<SeatAssignment> assignments = new();
    }
}
