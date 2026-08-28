#if UNITY_EDITOR
using System.Linq;
using CafeSeatMapper.Domain;
using UnityEditor;
using UnityEngine;

namespace CafeSeatMapper.EditorTools
{
    /// <summary>SeatLayout.asset이 저장되면 실행용 JSON을 한 번만 자동 갱신합니다.</summary>
    [InitializeOnLoad]
    internal sealed class SeatLayoutJsonAutoExporter : AssetPostprocessor
    {
        private static bool exportQueued;

        static SeatLayoutJsonAutoExporter()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (importedAssets.Contains(SeatLayoutEditorPaths.LayoutAsset)) QueueExport();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) ExportNow();
        }

        internal static void QueueExport()
        {
            if (exportQueued) return;
            exportQueued = true;
            EditorApplication.delayCall += ExportNow;
        }

        private static void ExportNow()
        {
            exportQueued = false;
            var layout = AssetDatabase.LoadAssetAtPath<SeatLayoutAsset>(SeatLayoutEditorPaths.LayoutAsset);
            if (layout == null || layout.seats.Count == 0) return;

            if (!SeatLayoutJsonEditorUtility.Export(layout, out var message))
                Debug.LogError($"[좌석 배치 JSON] 자동 동기화 실패: {message}");
            else
                Debug.Log($"[좌석 배치 JSON] 자동 동기화 완료: {message}");
        }
    }
}
#endif
