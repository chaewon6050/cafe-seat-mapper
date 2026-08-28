#if UNITY_EDITOR
namespace CafeSeatMapper.EditorTools
{
    /// <summary>공통 에셋 경로입니다. 파일 위치를 바꿀 때 이곳만 수정합니다.</summary>
    internal static class SeatLayoutEditorPaths
    {
        public const string LayoutAsset = "Assets/Resources/Config/SeatLayout.asset";
        public const string LayoutJson = "Assets/Resources/Config/SeatLayout.json";
        public const string MainScene = "Assets/Scenes/Main.unity";
    }
}
#endif
