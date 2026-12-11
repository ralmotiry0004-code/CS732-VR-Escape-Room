#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically populates Member 2's three puzzle stations and clue props in Edit Mode
/// when CS732_VR_Final Project.unity is opened, and provides a manual MenuItem refresh.
/// </summary>
[InitializeOnLoad]
public static class Member2SceneAutoBuilder
{
    static Member2SceneAutoBuilder()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += TryBuildActiveScene;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.name.Contains("CS732_VR_Final"))
            EditorApplication.delayCall += TryBuildActiveScene;
    }

    private static void TryBuildActiveScene()
    {
        if (Application.isPlaying)
            return;

        EscapeRoomMember2Manager manager = Object.FindFirstObjectByType<EscapeRoomMember2Manager>();
        if (manager != null)
        {
            manager.BuildEnvironmentIfNeeded();
        }
    }

    [MenuItem("CS732 Escape Room/Build or Refresh All (Member 2 + Member 3 + VR)")]
    public static void BuildOrRefreshMember2Menu()
    {
        EscapeRoomMember2Manager manager = Object.FindFirstObjectByType<EscapeRoomMember2Manager>();
        if (manager == null)
        {
            GameObject root = GameObject.Find("EscapeRoom_Manager");
            if (root != null)
                manager = root.AddComponent<EscapeRoomMember2Manager>();
        }

        if (manager != null)
        {
            manager.ForceRebuildEnvironment();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[CS732 Final] Built/refreshed all 3 puzzles, AI Hint Kiosk, OpenXR dual mode controller, and door lock indicators.");
        }
        else
        {
            Debug.LogWarning("[CS732 Final] EscapeRoom_Manager not found in active scene.");
        }
    }
}
#endif
