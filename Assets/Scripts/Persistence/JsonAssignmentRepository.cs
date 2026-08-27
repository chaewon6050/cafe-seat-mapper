using System;
using System.IO;
using CafeSeatMapper.Domain;
using UnityEngine;

namespace CafeSeatMapper.Persistence
{
    public class JsonAssignmentRepository
    {
        private readonly string statePath = Path.Combine(Application.persistentDataPath, "seat-assignments.json");
        private readonly string undoPath = Path.Combine(Application.persistentDataPath, "state-reset-undo.json");

        public AppSaveData Load()
        {
            try
            {
                if (!File.Exists(statePath)) return new AppSaveData();
                var data = JsonUtility.FromJson<AppSaveData>(File.ReadAllText(statePath));
                return data ?? new AppSaveData();
            }
            catch (Exception exception)
            {
                Debug.LogError($"좌석 저장 데이터를 읽지 못했습니다: {exception.Message}");
                return new AppSaveData();
            }
        }

        public void Save(AppSaveData data) => Write(statePath, data);
        public bool HasUndo() => File.Exists(undoPath);
        public void SaveUndo(AppSaveData data) => Write(undoPath, data);
        public AppSaveData LoadUndo() => Read(undoPath);

        public void DeleteUndo()
        {
            if (File.Exists(undoPath)) File.Delete(undoPath);
        }

        private static AppSaveData Read(string path)
        {
            try
            {
                return File.Exists(path)
                    ? JsonUtility.FromJson<AppSaveData>(File.ReadAllText(path)) ?? new AppSaveData()
                    : new AppSaveData();
            }
            catch (Exception exception)
            {
                Debug.LogError($"되돌리기 데이터를 읽지 못했습니다: {exception.Message}");
                return new AppSaveData();
            }
        }

        private static void Write(string path, AppSaveData data)
        {
            try
            {
                data.savedAtUtc = DateTime.UtcNow.ToString("O");
                var temporaryPath = path + ".tmp";
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
                File.Copy(temporaryPath, path, true);
                File.Delete(temporaryPath);
            }
            catch (Exception exception)
            {
                Debug.LogError($"좌석 저장에 실패했습니다: {exception.Message}");
            }
        }
    }
}
