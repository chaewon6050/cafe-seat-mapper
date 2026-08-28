#if UNITY_EDITOR
using CafeSeatMapper.Domain;
using CafeSeatMapper.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CafeSeatMapper.EditorTools
{
    /// <summary>프로젝트에 필요한 최초 에셋과 씬을 만듭니다. 이미 만든 배치 에셋은 덮어쓰지 않습니다.</summary>
    public static class CafeProjectSetup
    {
        [MenuItem("Cafe 좌석 앱/프로젝트 초기 설정")]
        public static void CreateProjectFiles()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Config");
            EnsureFolder("Assets", "Scenes");

            var layout = AssetDatabase.LoadAssetAtPath<SeatLayoutAsset>(SeatLayoutEditorPaths.LayoutAsset);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<SeatLayoutAsset>();
                layout.seats = SeatLayoutDefaults.CreateSeats();
                AssetDatabase.CreateAsset(layout, SeatLayoutEditorPaths.LayoutAsset);
            }

            if (AssetDatabase.LoadAssetAtPath<TextAsset>(SeatLayoutEditorPaths.LayoutJson) == null && !SeatLayoutJsonEditorUtility.Export(layout, out var error))
                Debug.LogError($"기본 좌석 JSON을 만들지 못했습니다: {error}");

            CreateMainSceneIfMissing();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("초기 설정 완료", "Main 씬과 기본 좌석 설정을 만들었습니다. Cafe 좌석 앱 > 좌석 배치 편집기를 열어 실제 홀과 같이 배치하세요.", "확인");
        }

        private static void CreateMainSceneIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SeatLayoutEditorPaths.MainScene) != null) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("CafeApp").AddComponent<CafeAppController>();
            EditorSceneManager.SaveScene(scene, SeatLayoutEditorPaths.MainScene);
        }

        private static void ConfigurePlayer()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SeatLayoutEditorPaths.MainScene, true) };
            PlayerSettings.companyName = "Cafe Seat Mapper";
            PlayerSettings.productName = "손님 자리 찾기";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        private static void EnsureFolder(string parent, string child)
        {
            var path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
