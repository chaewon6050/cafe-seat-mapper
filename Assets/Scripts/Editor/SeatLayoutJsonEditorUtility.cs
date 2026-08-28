#if UNITY_EDITOR
using System;
using System.IO;
using CafeSeatMapper.Domain;
using UnityEditor;
using UnityEngine;

namespace CafeSeatMapper.EditorTools
{
    internal static class SeatLayoutJsonEditorUtility
    {
        public static bool Export(SeatLayoutAsset layout, out string message)
        {
            if (!SeatLayoutJsonMapper.TryCreate(layout, out var data, out message)) return false;
            File.WriteAllText(SeatLayoutEditorPaths.LayoutJson, JsonUtility.ToJson(data, true));
            AssetDatabase.ImportAsset(SeatLayoutEditorPaths.LayoutJson);
            message = $"{data.seats.Count}개 좌석을 SeatLayout.json으로 내보냈습니다.";
            return true;
        }

        public static bool Import(SeatLayoutAsset layout, string jsonPath, out string message)
        {
            try
            {
                var data = JsonUtility.FromJson<SeatLayoutJsonData>(File.ReadAllText(jsonPath));
                if (!SeatLayoutJsonMapper.TryApply(data, layout, out message)) return false;
                EditorUtility.SetDirty(layout);
                AssetDatabase.SaveAssets();
                message = $"{data.seats.Count}개 좌석을 JSON에서 불러왔습니다.";
                return true;
            }
            catch (Exception exception)
            {
                message = $"JSON을 읽지 못했습니다: {exception.Message}";
                return false;
            }
        }
    }
}
#endif
