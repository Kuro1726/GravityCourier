using UnityEditor;
using UnityEditor.SceneManagement;

namespace GravityCourier.EditorTools
{
    /// Bấm Play ở scene nào cũng chạy từ Main.unity.
    [InitializeOnLoad]
    static class PlayFromMain
    {
        static PlayFromMain()
        {
            EditorApplication.delayCall += () =>
                EditorSceneManager.playModeStartScene =
                    AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main.unity");
        }
    }
}
