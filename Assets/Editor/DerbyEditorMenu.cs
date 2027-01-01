#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DerbyOfTheDamned;

namespace DerbyOfTheDamned.EditorTools
{
    /// <summary>Editor menu shortcuts for the first playable slice.</summary>
    public static class DerbyEditorMenu
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/DerbySlice.unity";

        [MenuItem("Derby/Create Playable Scene")]
        public static void CreatePlayableScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            if (!Directory.Exists(SceneFolder)) Directory.CreateDirectory(SceneFolder);

            GameObject gameObject = new GameObject("DerbyGame");
            gameObject.AddComponent<DerbyGame>();
            Selection.activeGameObject = gameObject;

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                Debug.LogError("Derby of the Damned: could not save " + ScenePath);
                return;
            }

            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            Debug.Log("Derby of the Damned: created " + ScenePath + ". Press Play to start the jam.");
        }

        [MenuItem("Derby/Open Playable Scene")]
        public static void OpenPlayableScene()
        {
            if (!File.Exists(ScenePath))
            {
                CreatePlayableScene();
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }
}
#endif
