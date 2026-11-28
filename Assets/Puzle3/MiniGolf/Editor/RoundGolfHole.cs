using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Redondea la abertura física y visual del hoyo sin alterar la bola ni el putter.</summary>
public static class RoundGolfHole
{
    const string Root = "Assets/Puzle3/MiniGolf/";
    const string MeshPath = Root + "Hoyo circular.asset";
    const float HalfOpening = 0.08f;
    const float Radius = 0.08f;
    const float Depth = 0.179f;
    const int Segments = 64;

    [MenuItem("MiniGolf/Redondear hoyo")]
    public static void Apply()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        Mesh rebuiltMesh = BuildMesh();
        if (!mesh)
        {
            mesh = rebuiltMesh;
            AssetDatabase.CreateAsset(mesh, MeshPath);
        }
        else
        {
            // Keep the asset GUID so both prefabs retain their mesh reference.
            EditorUtility.CopySerialized(rebuiltMesh, mesh);
            UnityEngine.Object.DestroyImmediate(rebuiltMesh);
            EditorUtility.SetDirty(mesh);
        }

        string[] prefabs =
        {
            Root + "Prefabs/MiniGolfHole01.prefab",
            Root + "Prefabs/MiniGolfHole01_Ensamblable.prefab"
        };
        foreach (string path in prefabs)
            UpdatePrefab(path, mesh);

        AssetDatabase.SaveAssets();
        Debug.Log("HOYO_CIRCULAR_OK: abertura y detector redondos en los dos prefabs.");
    }

    static void UpdatePrefab(string path, Mesh mesh)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.transform.Find("Hoyo circular") != null)
                return;

            Transform detector = root.transform.Find("Detector hoyo");
            if (!detector || !detector.GetComponent<MiniGolf.GolfCup>())
                throw new InvalidOperationException("Falta el detector del hoyo en " + path);

            Material turf = AssetDatabase.LoadAssetAtPath<Material>(Root + "Cesped_borde_hoyo.mat");
            Material dark = AssetDatabase.LoadAssetAtPath<Material>(Root + "Interior hoyo.mat");
            if (!turf || !dark)
                throw new InvalidOperationException("Faltan materiales del hoyo.");

            var ring = new GameObject("Hoyo circular");
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0f, 4.5f);
            ring.AddComponent<MeshFilter>().sharedMesh = mesh;
            ring.AddComponent<MeshRenderer>().sharedMaterials = new[] { turf, dark };
            ring.AddComponent<MeshCollider>().sharedMesh = mesh;

            BoxCollider square = detector.GetComponent<BoxCollider>();
            if (square) UnityEngine.Object.DestroyImmediate(square);
            CapsuleCollider round = detector.gameObject.AddComponent<CapsuleCollider>();
            round.direction = 1;
            round.radius = 0.075f;
            round.height = 0.17f;
            round.center = Vector3.zero;
            round.isTrigger = true;

            Renderer oldBottom = root.transform.Find("Fondo hoyo")?.GetComponent<Renderer>();
            if (oldBottom) oldBottom.enabled = false;

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Mesh BuildMesh()
    {
        var vertices = new List<Vector3>();
        var top = new List<int>();
        var inside = new List<int>();
        const float bottomY = -Depth;

        // Cada punto exterior llega al borde del antiguo hueco cuadrado.
        // Entre ambos contornos se rellenan solo las cuatro esquinas.
        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * (Mathf.PI * 2f / Segments);
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            float outer = HalfOpening / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            vertices.Add(new Vector3(x * Radius, 0f, z * Radius));
            vertices.Add(new Vector3(x * outer, 0f, z * outer));
        }
        for (int i = 0; i < Segments; i++)
        {
            int a = 2 * i;
            int b = a + 2;
            top.Add(a); top.Add(b); top.Add(a + 1);
            top.Add(a + 1); top.Add(b); top.Add(b + 1);
        }

        int wallStart = vertices.Count;
        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * (Mathf.PI * 2f / Segments);
            float x = Mathf.Cos(angle) * Radius;
            float z = Mathf.Sin(angle) * Radius;
            vertices.Add(new Vector3(x, 0f, z));
            vertices.Add(new Vector3(x, bottomY, z));
        }
        for (int i = 0; i < Segments; i++)
        {
            int a = wallStart + 2 * i;
            int b = a + 2;
            inside.Add(a); inside.Add(a + 1); inside.Add(b);
            inside.Add(a + 1); inside.Add(b + 1); inside.Add(b);
        }

        int center = vertices.Count;
        vertices.Add(new Vector3(0f, bottomY, 0f));
        int diskStart = vertices.Count;
        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * (Mathf.PI * 2f / Segments);
            vertices.Add(new Vector3(Mathf.Cos(angle) * Radius, bottomY, Mathf.Sin(angle) * Radius));
        }
        for (int i = 0; i < Segments; i++)
        {
            inside.Add(center); inside.Add(diskStart + i + 1); inside.Add(diskStart + i);
        }

        var mesh = new Mesh { name = "Hoyo circular 16 cm" };
        mesh.SetVertices(vertices);
        // The grass material needs UVs; without them the square filler samples a dark pixel.
        var uvs = new List<Vector2>(vertices.Count);
        foreach (Vector3 vertex in vertices)
            uvs.Add(new Vector2(vertex.x * 6.25f + 0.5f, vertex.z * 6.25f + 0.5f));
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(top, 0);
        mesh.SetTriangles(inside, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
