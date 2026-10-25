using System;
using MiniGolf;
using Oculus.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ValidateFirstHole
{
    [MenuItem("MiniGolf/Validar primer hoyo")]
    public static void Validate()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MiniGolfHole01.unity");
        foreach (var root in scene.GetRootGameObjects())
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0, "Script ausente: " + node.name);
        var ball = UnityEngine.Object.FindFirstObjectByType<GolfBall>();
        var club = UnityEngine.Object.FindFirstObjectByType<GolfPutter>();
        Require(ball && club && club.ball == ball && club.head, "Referencias bola/putter");
        Require(ball.tee && ball.scoreboard, "Salida y marcador de la bola");
        var holePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrepareMiniGolfPrefabs.HolePath);
        Require(holePrefab, "Prefab del hoyo completo");
        Require(AssetDatabase.LoadAssetAtPath<GameObject>(PrepareMiniGolfPrefabs.BallPath) &&
                AssetDatabase.LoadAssetAtPath<GameObject>(PrepareMiniGolfPrefabs.PutterPath), "Prefabs de bola y putter");
        var prefabBall = holePrefab.GetComponentInChildren<GolfBall>(true);
        var prefabClub = holePrefab.GetComponentInChildren<GolfPutter>(true);
        Require(prefabBall && prefabClub && prefabBall.tee && prefabBall.scoreboard &&
                prefabClub.ball == prefabBall && prefabClub.head, "Referencias internas del prefab completo");
        Require(club.GetComponent<Grabbable>() && club.GetComponent<GrabInteractable>() && club.GetComponent<RayInteractable>(), "Agarre Meta");
        var ray = new SerializedObject(club.GetComponent<RayInteractable>());
        Require(ray.FindProperty("_pointableElement").objectReferenceValue == club.GetComponent<Grabbable>(), "Destino del rayo");
        Require(ray.FindProperty("_surface").objectReferenceValue && ray.FindProperty("_movementProvider").objectReferenceValue, "Superficie/movimiento del rayo");
        Physics.SyncTransforms();
        Require(Physics.Raycast(new Vector3(0.3f, 0.5f, 0.8f), Vector3.down, out var floor, 1f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(floor.point.y) < 0.001f, "Suelo a y=0");
        Require(Physics.Raycast(new Vector3(0, 0.5f, 4.5f), Vector3.down, out var cup, 1f, ~0, QueryTriggerInteraction.Ignore) && cup.point.y < -0.15f, "Hueco real hasta fondo del hoyo");
        Require(Physics.Raycast(new Vector3(3f, 1f, 2f), Vector3.down, out var safeFloor, 2f,
                ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(safeFloor.point.y + 0.01f) < 0.01f,
            "Suelo seguro alrededor de la pista");
        var body = ball.GetComponent<Rigidbody>();
        var simulation = Physics.simulationMode;
        try
        {
            Physics.simulationMode = SimulationMode.Script;
            ball.SendMessage("Awake");
            for (int i = 0; i < 120; i++) Physics.Simulate(0.02f);
            Require(Mathf.Abs(body.position.y - 0.025f) < 0.008f, "La bola reposa sobre el suelo");
            ball.Hit(Vector3.forward);
            Require(ball.Strokes == 1 && body.linearVelocity.z > 1f, "Golpe y contador");
            ball.CompleteHole();
            Require(ball.Holed && body.isKinematic, "Fin de hoyo");
            ball.ResetBall();
            Require(!ball.Holed && ball.Strokes == 0 && !body.isKinematic && body.linearVelocity == Vector3.zero && body.position == ball.TeePosition, "Reinicio");
            body.position = new Vector3(0, 0.026f, 4.5f);
            Physics.SyncTransforms();
            for (int i = 0; i < 60; i++) Physics.Simulate(0.02f);
            Require(body.position.y < -0.03f, "La bola cae dentro del hoyo");

            // The complete hole must remain usable after it is moved into another scene.
            var placedHole = (GameObject)PrefabUtility.InstantiatePrefab(holePrefab);
            try
            {
                placedHole.transform.SetPositionAndRotation(new Vector3(10f, 0f, 6f),
                    Quaternion.Euler(0f, 90f, 0f));
                var placedBall = placedHole.GetComponentInChildren<GolfBall>(true);
                placedBall.SendMessage("Awake");
                placedBall.ResetBall();
                Require(Vector3.Distance(placedBall.GetComponent<Rigidbody>().position,
                    placedBall.tee.position) < 0.001f, "Reinicio tras trasladar y girar el hoyo");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(placedHole);
            }
        }
        finally
        {
            Physics.simulationMode = simulation;
            // Discard test state so the saved scene always starts on the tee.
            EditorSceneManager.OpenScene("Assets/Scenes/MiniGolfHole01.unity");
        }
        Debug.Log("MINIGOLF_VALIDATION_PASSED: referencias Meta, suelo, hueco, reposo, golpe, contador, final y reinicio.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("MINIGOLF_VALIDATION_FAILED: " + message);
    }
}
