#if UNITY_EDITOR
using System.Collections.Generic;
using CafeSeatMapper.Domain;
using CafeSeatMapper.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CafeSeatMapper.EditorTools
{
    public static class CafeProjectSetup
    {
        private const string LayoutAssetPath = "Assets/Resources/Config/SeatLayout.asset";

        [MenuItem("Cafe 좌석 앱/프로젝트 초기 설정")]
        public static void CreateProjectFiles()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Config");
            EnsureFolder("Assets", "Scenes");

            var layout = AssetDatabase.LoadAssetAtPath<SeatLayoutAsset>(LayoutAssetPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<SeatLayoutAsset>();
                layout.seats = CreateDefaultSeats();
                AssetDatabase.CreateAsset(layout, LayoutAssetPath);
            }

            var scenePath = "Assets/Scenes/Main.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("CafeApp").AddComponent<CafeAppController>();
                EditorSceneManager.SaveScene(scene, scenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            PlayerSettings.companyName = "Cafe Seat Mapper";
            PlayerSettings.productName = "손님 자리 찾기";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("초기 설정 완료", "Main 씬과 86개 좌석 설정을 만들었습니다. Cafe 좌석 앱 > 좌석 배치 편집기를 열어 실제 홀과 같이 배치하세요.", "확인");
        }

        private static List<SeatDefinition> CreateDefaultSeats()
        {
            var seats = new List<SeatDefinition>();
            AddTable(seats, "FW1", 9, new Vector2(.08f, .74f)); AddTable(seats, "FW2", 5, new Vector2(.27f, .74f));
            AddTable(seats, "FA1", 4, new Vector2(.08f, .54f)); AddTable(seats, "FA2", 2, new Vector2(.27f, .54f)); AddTable(seats, "FA3", 4, new Vector2(.43f, .54f));
            AddTable(seats, "SW1", 5, new Vector2(.08f, .33f)); AddTable(seats, "SW2", 5, new Vector2(.27f, .33f));
            AddTable(seats, "BW1", 5, new Vector2(.60f, .74f)); AddTable(seats, "BW2", 9, new Vector2(.78f, .74f));
            AddTable(seats, "BA1", 12, new Vector2(.56f, .45f)); AddTable(seats, "BA2", 10, new Vector2(.78f, .45f));
            AddTable(seats, "CW1", 2, new Vector2(.57f, .16f)); AddTable(seats, "CW2", 1, new Vector2(.70f, .16f)); AddTable(seats, "CW3", 5, new Vector2(.80f, .16f));
            AddTable(seats, "CA1", 8, new Vector2(.30f, .14f));
            return seats;
        }

        private static void AddTable(List<SeatDefinition> seats, string tableCode, int count, Vector2 origin)
        {
            var idPrefix = tableCode[..2].ToLowerInvariant() + "-" + tableCode[2..];
            var columns = count > 6 ? 3 : 2;
            for (var index = 0; index < count; index++)
            {
                var column = index % columns;
                var row = index / columns;
                seats.Add(new SeatDefinition
                {
                    seatId = $"{idPrefix}-seat-{index + 1}",
                    tableId = idPrefix,
                    tableCode = tableCode,
                    displayCode = $"{tableCode}-{index + 1}",
                    normalizedPosition = origin + new Vector2(column * .062f, -row * .072f),
                    normalizedSize = new Vector2(.057f, .061f)
                });
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            var path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
