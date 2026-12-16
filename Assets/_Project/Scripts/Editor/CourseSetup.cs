using Chain.Runtime.Player;
using Chain.Runtime.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Chain.Editor
{
    public static class CourseSetup
    {
        public static void Generate()
        {
            const string path = "Assets/_Project/Scenes/Movement.unity";
            const string tuning = "Assets/_Project/Data/Movement.asset";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) return;
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(tuning);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<MovementSettings>();
                AssetDatabase.CreateAsset(settings,tuning);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var view = new GameObject("Main Camera").AddComponent<Camera>();
            view.tag = "MainCamera";
            view.gameObject.AddComponent<AudioListener>();
            new GameObject("Thanatos Jeya").AddComponent<MovementCourse>().Configure(view,settings);
            if (!EditorSceneManager.SaveScene(scene,path)) throw new System.IO.IOException(path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path,true) };
            AssetDatabase.SaveAssets();
        }
    }
}
