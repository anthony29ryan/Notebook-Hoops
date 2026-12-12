using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builds the game's objects once in the saved scene so the Hierarchy window shows the full structure (and which
// asset each object uses) without pressing Play. At Play, Game.Awake replaces these preview objects with the live ones.
public static class HierarchyBaker
{
    [MenuItem("Tools/Notebook Hoops/Bake Hierarchy Preview")]
    public static void Bake()
    {
        var game = Object.FindFirstObjectByType<Game>();
        if (game == null) { Debug.LogError("No Game component in the open scene."); return; }
        game.gameObject.name = "GameManager";
        game.BakePreview();
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        Debug.Log("[NH] Hierarchy preview baked and scene saved.");
    }
}
