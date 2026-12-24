using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GravityCourier.EditorTools
{
    public static class ProjectTools
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 6.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.06f, 0.12f);
            camera.gameObject.AddComponent<AudioListener>();
            new GameObject("Game").AddComponent<Game>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// Thử mọi góc và lực phóng (không dùng phản lực) để chắc chắn màn nào cũng giải được.
        [MenuItem("Gravity Courier/Kiểm tra các màn")]
        public static void CheckLevels()
        {
            var report = new StringBuilder("LEVEL_REPORT\n");
            foreach (Level level in Level.All)
            {
                int wins = 0, perfect = 0, total = 0;
                int all = (1 << level.Packages.Length) - 1;
                for (int angle = 0; angle < 360; angle++)
                for (float speed = GravitySim.MinLaunch; speed <= GravitySim.MaxLaunch; speed += 0.1f)
                {
                    float radians = angle * Mathf.Deg2Rad;
                    var launch = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * speed;
                    total++;
                    if (GravitySim.Simulate(level, launch, out int collected) != FlightResult.Delivered) continue;
                    wins++;
                    if (collected == all) perfect++;
                }
                report.AppendLine($"LEVEL {level.Name}: {wins}/{total} = {(float)wins / total:P2}, đủ bưu kiện: {perfect} = {(float)perfect / total:P2}");
            }
            Debug.Log(report.ToString());
        }

        public static void SetupAndCheck()
        {
            CreateScene();
            CheckLevels();
        }
    }
}
