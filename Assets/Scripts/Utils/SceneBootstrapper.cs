using UnityEngine;

/// <summary>
/// SceneBootstrapper - Ensures all singleton managers exist when a scene is
/// opened directly in the editor (without going through the Splash scene).
///
/// Place this script on a GameObject in EVERY scene EXCEPT the Splash scene.
/// It instantiates the Managers prefab only if they don't already exist.
///
/// SETUP:
///   1. Create a "Managers" prefab that has:
///      - GameManager (component)
///      - SettingsManager (component)
///      - AudioManager (component)
///      with all references (AudioMixer, etc.) pre-wired.
///   2. Place that prefab in a Resources folder as "Managers".
///   3. Add this SceneBootstrapper to a scene root object.
/// </summary>
public class SceneBootstrapper : MonoBehaviour
{
    [Tooltip("Name of the Managers prefab inside a Resources folder.")]
    public string ManagersPrefabName = "Managers";

    void Awake()
    {
        // If GameManager doesn't exist, we were launched directly into this scene
        if (GameManager.Instance == null)
        {
            var prefab = Resources.Load<GameObject>(ManagersPrefabName);
            if (prefab != null)
            {
                Instantiate(prefab);
                Debug.Log($"[SceneBootstrapper] Instantiated '{ManagersPrefabName}' prefab for direct scene launch.");
            }
            else
            {
                Debug.LogWarning($"[SceneBootstrapper] Could not find prefab '{ManagersPrefabName}' in Resources. " +
                                 "Create a Managers prefab in a Resources folder.");
            }
        }
    }
}
