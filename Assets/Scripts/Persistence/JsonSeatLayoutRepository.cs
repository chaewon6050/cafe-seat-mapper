using System.Collections.Generic;
using CafeSeatMapper.Domain;
using UnityEngine;

namespace CafeSeatMapper.Persistence
{
    /// <summary>빌드에 포함된 공용 좌석 배치 JSON을 읽습니다.</summary>
    public class JsonSeatLayoutRepository
    {
        private const string ResourcePath = "Config/SeatLayout";

        public bool TryLoad(out List<SeatDefinition> seats, out string error)
        {
            seats = null;
            var jsonAsset = Resources.Load<TextAsset>(ResourcePath);
            if (jsonAsset == null) { error = "Assets/Resources/Config/SeatLayout.json을 찾을 수 없습니다. 좌석 배치 편집기에서 JSON 내보내기를 실행하세요."; return false; }

            try
            {
                var data = JsonUtility.FromJson<SeatLayoutJsonData>(jsonAsset.text);
                return SeatLayoutJsonMapper.TryCreateSeats(data, out seats, out error);
            }
            catch (System.Exception exception)
            {
                error = $"배치 JSON 형식이 올바르지 않습니다: {exception.Message}";
                return false;
            }
        }
    }
}
