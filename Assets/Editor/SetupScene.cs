using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ReelWords.Editor
{
    /// <summary>
    /// Editor utility that adds <see cref="GameBootstrapper"/> (and therefore
    /// <see cref="WordValidator"/> via RequireComponent) to the Main Camera in
    /// SampleScene, then saves the scene.
    ///
    /// Run via menu: ReelWords → Setup Scene.
    /// Idempotent — safe to run multiple times.
    /// </summary>
    public static class SetupScene
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("ReelWords/Setup Scene")]
        public static void SetupSampleScene()
        {
            // Open or ensure SampleScene is the active scene.
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Locate Main Camera.
            GameObject mainCamera = GameObject.Find("Main Camera");
            if (mainCamera == null)
            {
                Debug.LogError("[SetupScene] 'Main Camera' GameObject not found in SampleScene.");
                return;
            }

            // Add GameBootstrapper if not already present.
            // RequireComponent will auto-add WordValidator when GameBootstrapper is added.
            GameBootstrapper bootstrapper = mainCamera.GetComponent<GameBootstrapper>();
            if (bootstrapper == null)
            {
                mainCamera.AddComponent<GameBootstrapper>();
                Debug.Log("[SetupScene] Added GameBootstrapper (+ WordValidator via RequireComponent) to Main Camera.");
            }
            else
            {
                Debug.Log("[SetupScene] GameBootstrapper already present on Main Camera — nothing to do.");
            }

            // Save the scene so the changes are persisted to SampleScene.unity.
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[SetupScene] SampleScene saved: {ScenePath}");
        }
    }
}
