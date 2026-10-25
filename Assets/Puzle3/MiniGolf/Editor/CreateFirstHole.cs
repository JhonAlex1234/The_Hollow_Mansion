using System;
using System.Linq;
using MiniGolf;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreateFirstHole
{
    const string ScenePath = "Assets/Scenes/MiniGolfHole01.unity";
    static Transform root;

    [MenuItem("MiniGolf/Crear primer hoyo")]
    public static void Create()
    {
        if (System.IO.File.Exists(ScenePath))
            throw new InvalidOperationException("El hoyo ya existe. Abre " + ScenePath);
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var cube = GameObject.Find("Cube");
        if (!cube || !cube.GetComponent<Grabbable>()) throw new InvalidOperationException("No se encuentra el cubo agarrable.");
        root = new GameObject("Hoyo 01").transform;
        Material green = Material("Cesped", new Color(0.06f, 0.36f, 0.19f));
        Material edge = Material("Bordes", new Color(0.17f, 0.23f, 0.29f));
        Material white = Material("Bola blanca", Color.white);
        Material steel = Material("Putter metal", new Color(0.65f, 0.72f, 0.78f));
        Material grip = Material("Empunadura", new Color(0.04f, 0.07f, 0.1f));
        Material gold = Material("Bandera", new Color(1f, 0.66f, 0.06f));
        Material dark = Material("Interior hoyo", new Color(0.015f, 0.02f, 0.025f));
        var turf = new PhysicsMaterial("Cesped fisica") { dynamicFriction = 0.3f, staticFriction = 0.3f, bounciness = 0f };
        AssetDatabase.CreateAsset(turf, "Assets/MiniGolf/Cesped.physicsMaterial");
        var plane = GameObject.Find("Plane");
        if (plane) UnityEngine.Object.DestroyImmediate(plane);

        // Four slabs leave a real 16 cm square opening, centered at z = 4.5 m.
        Box("Suelo inicio", new Vector3(0, -0.1f, 1.71f), new Vector3(2.4f, 0.2f, 5.42f), green, turf);
        Box("Suelo final", new Vector3(0, -0.1f, 4.94f), new Vector3(2.4f, 0.2f, 0.72f), green, turf);
        Box("Suelo izquierda hoyo", new Vector3(-0.64f, -0.1f, 4.5f), new Vector3(1.12f, 0.2f, 0.16f), green, turf);
        Box("Suelo derecha hoyo", new Vector3(0.64f, -0.1f, 4.5f), new Vector3(1.12f, 0.2f, 0.16f), green, turf);
        Box("Borde izquierdo", new Vector3(-1.25f, 0.06f, 2.15f), new Vector3(0.1f, 0.12f, 6.5f), edge);
        Box("Borde derecho", new Vector3(1.25f, 0.06f, 2.15f), new Vector3(0.1f, 0.12f, 6.5f), edge);
        Box("Borde inicio", new Vector3(0, 0.06f, -1.05f), new Vector3(2.4f, 0.12f, 0.1f), edge);
        Box("Borde final", new Vector3(0, 0.06f, 5.35f), new Vector3(2.4f, 0.12f, 0.1f), edge);
        Box("Fondo hoyo", new Vector3(0, -0.19f, 4.5f), new Vector3(0.16f, 0.02f, 0.16f), dark);
        var cup = new GameObject("Detector hoyo");
        cup.transform.SetParent(root);
        cup.transform.position = new Vector3(0, -0.1f, 4.5f);
        var trigger = cup.AddComponent<BoxCollider>();
        trigger.size = new Vector3(0.15f, 0.08f, 0.15f);
        trigger.isTrigger = true;
        cup.AddComponent<GolfCup>();
        Box("Poste bandera", new Vector3(0.27f, 0.45f, 4.65f), new Vector3(0.016f, 0.9f, 0.016f), steel);
        Box("Bandera 01", new Vector3(0.39f, 0.8f, 4.65f), new Vector3(0.24f, 0.15f, 0.012f), gold);

        var tee = new GameObject("Salida bola");
        tee.transform.SetParent(root);
        tee.transform.position = new Vector3(0, 0.026f, 0.8f);
        var ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballObject.name = "Bola";
        ballObject.transform.SetParent(root);
        ballObject.transform.position = tee.transform.position;
        ballObject.transform.localScale = Vector3.one * 0.05f;
        ballObject.GetComponent<Renderer>().sharedMaterial = white;
        ballObject.GetComponent<Collider>().sharedMaterial = turf;
        var body = ballObject.AddComponent<Rigidbody>();
        body.mass = 0.0459f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.maxAngularVelocity = 100f;
        var ball = ballObject.AddComponent<GolfBall>();
        ball.tee = tee.transform;
        var sign = new GameObject("Marcador");
        sign.transform.SetParent(root);
        sign.transform.position = new Vector3(-1.05f, 1.2f, 4.95f);
        var text = sign.AddComponent<TextMesh>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        text.fontSize = 64;
        text.characterSize = 0.035f;
        text.color = Color.white;
        text.text = "HOYO 1  /  PAR 2\nGolpes: 0\nGrip: agarrar putter  |  A: reiniciar";
        ball.scoreboard = text;

        var putter = UnityEngine.Object.Instantiate(cube, root);
        putter.name = "Putter";
        putter.transform.position = new Vector3(0.4f, 0.88f, 0.55f);
        putter.transform.rotation = Quaternion.identity;
        putter.transform.localScale = Vector3.one;
        UnityEngine.Object.DestroyImmediate(putter.GetComponent<MeshRenderer>());
        UnityEngine.Object.DestroyImmediate(putter.GetComponent<MeshFilter>());
        UnityEngine.Object.DestroyImmediate(putter.GetComponent<HandGrabInteractable>());
        foreach (Transform child in putter.transform.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
        var handleCollider = putter.GetComponent<BoxCollider>();
        handleCollider.size = new Vector3(0.06f, 0.24f, 0.06f);
        handleCollider.isTrigger = true;
        var putterBody = putter.GetComponent<Rigidbody>();
        putterBody.useGravity = false;
        putterBody.isKinematic = true;
        putter.GetComponent<Grabbable>().InjectOptionalThrowWhenUnselected(false);
        putter.GetComponent<Grabbable>().MaxGrabPoints = 1;
        Visual("Grip", putter.transform, Vector3.zero, new Vector3(0.032f, 0.22f, 0.032f), grip);
        Visual("Varilla", putter.transform, new Vector3(0, -0.43f, 0), new Vector3(0.014f, 0.68f, 0.014f), steel);
        var head = Visual("Cabeza", putter.transform, new Vector3(0, -0.85f, 0), new Vector3(0.1f, 0.04f, 0.035f), steel);
        var club = putter.AddComponent<GolfPutter>();
        club.head = head.transform;
        club.ball = ball;
        // Keep the original interaction setup available for comparison in SampleScene.
        UnityEngine.Object.DestroyImmediate(cube);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", false) };
        AssetDatabase.SaveAssets();
        Debug.Log("MINIGOLF_CREATED: " + ScenePath);
    }

    static Material Material(string name, Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = name;
        material.color = color;
        AssetDatabase.CreateAsset(material, "Assets/MiniGolf/" + name + ".mat");
        return material;
    }

    static GameObject Box(string name, Vector3 position, Vector3 scale, Material material, PhysicsMaterial physics = null)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(root);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        obj.GetComponent<Collider>().sharedMaterial = physics;
        return obj;
    }

    static GameObject Visual(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var obj = Box(name, Vector3.zero, scale, material);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }
}
