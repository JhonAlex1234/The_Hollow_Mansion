using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AddMiniGolfSafetyArea
{
    const string ScenePath = "Assets/Scenes/MiniGolfHole01.unity";
    const string RootName = "Suelo seguro (solo escena de pruebas)";

    [MenuItem("MiniGolf/Añadir suelo seguro de pruebas")]
    public static void Add()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (GameObject.Find(RootName))
            throw new InvalidOperationException("El suelo seguro ya está en la escena.");

        var root = new GameObject(RootName).transform;
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/MiniGolf/Bordes.mat");
        if (!material) throw new InvalidOperationException("Falta el material Bordes.mat");

        // Four surrounding slabs leave the original course and its real cup untouched.
        // Their top is 1 cm below the green, so the player can walk off the course.
        Slab("Lateral izquierdo", -5.65f, 2.5f, 8.7f, 25f, root, material);
        Slab("Lateral derecho", 5.65f, 2.5f, 8.7f, 25f, root, material);
        Slab("Antes de la salida", 0f, -5.55f, 2.6f, 8.9f, root, material);
        Slab("Después del hoyo", 0f, 10.2f, 2.6f, 9.6f, root, material);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MINIGOLF_SAFETY_AREA_ADDED: suelo alrededor del hoyo, fuera del prefab portable.");
    }

    static void Slab(string name, float x, float z, float width, float length,
        Transform parent, Material material)
    {
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = name;
        slab.transform.SetParent(parent);
        slab.transform.position = new Vector3(x, -0.11f, z);
        slab.transform.localScale = new Vector3(width, 0.2f, length);
        slab.GetComponent<Renderer>().sharedMaterial = material;
    }
}
