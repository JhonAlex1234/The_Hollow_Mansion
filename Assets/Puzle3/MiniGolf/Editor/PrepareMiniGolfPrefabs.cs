using System;
using MiniGolf;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PrepareMiniGolfPrefabs
{
    public const string HolePath = "Assets/MiniGolf/Prefabs/MiniGolfHole01.prefab";
    public const string BallPath = "Assets/MiniGolf/Prefabs/GolfBall.prefab";
    public const string PutterPath = "Assets/MiniGolf/Prefabs/GolfPutter.prefab";
    const string ScenePath = "Assets/Scenes/MiniGolfHole01.unity";

    [MenuItem("MiniGolf/Preparar prefabs para integración")]
    public static void Prepare()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(HolePath))
            throw new InvalidOperationException("Los prefabs ya existen. No se sobrescriben automáticamente.");

        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hole = GameObject.Find("Hoyo 01");
        if (!hole) throw new InvalidOperationException("No se encuentra Hoyo 01 en " + ScenePath);
        var ball = hole.GetComponentInChildren<GolfBall>(true);
        var putter = hole.GetComponentInChildren<GolfPutter>(true);
        if (!ball || !putter || !ball.scoreboard || !putter.head)
            throw new InvalidOperationException("Faltan la bola, el putter o una referencia esencial.");

        var tee = hole.transform.Find("Salida bola");
        if (!tee)
        {
            tee = new GameObject("Salida bola").transform;
            tee.SetParent(hole.transform);
            tee.position = ball.transform.position;
        }
        ball.tee = tee;

        if (!AssetDatabase.IsValidFolder("Assets/MiniGolf/Prefabs"))
            AssetDatabase.CreateFolder("Assets/MiniGolf", "Prefabs");

        SaveAndConnect(ball.gameObject, BallPath);
        // These links are overrides on the nested instance, since both targets
        // live in the complete hole rather than the standalone ball prefab.
        ball.tee = tee;
        ball.scoreboard = hole.GetComponentInChildren<TextMesh>(true);
        PrefabUtility.RecordPrefabInstancePropertyModifications(ball);

        SaveAndConnect(putter.gameObject, PutterPath);
        putter.ball = ball;
        PrefabUtility.RecordPrefabInstancePropertyModifications(putter);

        SaveAndConnect(hole, HolePath);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("MINIGOLF_PREFABS_PREPARED: " + HolePath + ", " + BallPath + ", " + PutterPath);
    }

    static void SaveAndConnect(GameObject instance, string path)
    {
        var asset = PrefabUtility.SaveAsPrefabAssetAndConnect(instance, path,
            InteractionMode.AutomatedAction, out bool success);
        if (!success || !asset) throw new InvalidOperationException("No se pudo crear " + path);
    }
}
