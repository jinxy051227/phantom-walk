using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PhantomWalk {
    public static class CreateLab {
        [MenuItem("Phantom Walk/Create or Open Lab Scene")]
        public static void Create() {
            const string path = "Assets/PhantomWalk/Lab.unity";
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (System.IO.File.Exists(path)) { EditorSceneManager.OpenScene(path); return; }
            const string materialPath = "Assets/PhantomWalk/Resources/PhantomWalk/WorldMaterial.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(materialPath)==null) {
                AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), materialPath);
                AssetDatabase.SaveAssets();
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Phantom Walk Lab").AddComponent<WalkLab>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,path);
            EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(path,true)};
            Debug.Log("Phantom Walk scene created. Configure Android OpenXR before building.");
        }
    }
}
