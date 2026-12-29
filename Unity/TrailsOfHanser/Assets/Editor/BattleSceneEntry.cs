using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TrailsOfHanser.Editor
{
    public static class BattleSceneEntry
    {
        private const string MenuPath = "Trails of Hanser/打开战斗场景";
        private const string ScenePath = "Assets/Scenes/BattlePrototype.unity";

        [MenuItem(MenuPath, true)]
        private static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        public static void Open()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.isLoaded || scene.path != ScenePath)
                throw new System.InvalidOperationException("无法打开战斗场景 " + ScenePath);

            if (Application.isBatchMode)
            {
                if (scene.buildIndex != 0 || Camera.main == null || !Camera.main.isActiveAndEnabled)
                    throw new System.InvalidOperationException("请检查首个构建场景及主相机。");

                Debug.Log($"Battle entry OK | {scene.path} | build index {scene.buildIndex} | {Camera.main.name}");
            }
        }
    }
}
