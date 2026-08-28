#if UNITY_EDITOR
using System.Linq;
using UnityEditor;

namespace CafeSeatMapper.EditorTools
{
    /// <summary>Unity 내부 저장 경로에서도 좌석 배치 JSON 동기화를 예약합니다.</summary>
    internal sealed class SeatLayoutJsonSaveHook : AssetModificationProcessor
    {
        private static string[] OnWillSaveAssets(string[] paths)
        {
            if (paths.Contains(SeatLayoutEditorPaths.LayoutAsset)) SeatLayoutJsonAutoExporter.QueueExport();
            return paths;
        }
    }
}
#endif
