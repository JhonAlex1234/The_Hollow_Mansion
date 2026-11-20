using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Añade la cazoleta visible y centra la bandera sin cambiar la física del hoyo.</summary>
public static class DecorateGolfCup
{
    const string Root = "Assets/Puzle3/MiniGolf/";
    const string MeshPath = Root + "Cazoleta blanca.asset";
    const string MaterialPath = Root + "Cazoleta blanca.mat";
    const int Segments = 64;

    [MenuItem("MiniGolf/Colocar cazoleta y centrar bandera")]
    public static void Apply()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (!mesh)
        {
            mesh = BuildLiner();
            AssetDatabase.CreateAsset(mesh, MeshPath);
        }

        Material white = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!white)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("No se encontró el material URP/Lit.");
            white = new Material(shader) { name = "Cazoleta blanca" };
            white.SetColor("_BaseColor", new Color(0.94f, 0.94f, 0.89f));
            white.SetFloat("_Smoothness", 0.22f);
            AssetDatabase.CreateAsset(white, MaterialPath);
        }

        foreach (string path in new[]
        {
            Root + "Prefabs/MiniGolfHole01.prefab",
            Root + "Prefabs/MiniGolfHole01_Ensamblable.prefab"
        })
            UpdatePrefab(path, mesh, white);

        AssetDatabase.SaveAssets();
        Debug.Log("CAZOLETA_GOLF_OK: cazoleta blanca y bandera centrada en ambos hoyos; detector intacto.");
    }

    static void UpdatePrefab(string path, Mesh mesh, Material white)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform detector = root.transform.Find("Detector hoyo");
            Transform pole = root.transform.Find("Poste bandera");
            Transform flag = root.transform.Find("Bandera 01");
            if (!detector || !detector.GetComponent<MiniGolf.GolfCup>() ||
                !detector.GetComponent<CapsuleCollider>() || !pole || !flag)
                throw new InvalidOperationException("Faltan piezas del hoyo en " + path);

            Transform liner = root.transform.Find("Cazoleta blanca");
            if (!liner)
            {
                liner = new GameObject("Cazoleta blanca").transform;
                liner.SetParent(root.transform, false);
            }
            liner.localPosition = new Vector3(0f, 0f, 4.5f);
            liner.localRotation = Quaternion.identity;
            liner.localScale = Vector3.one;
            MeshFilter filter = liner.GetComponent<MeshFilter>();
            if (!filter) filter = liner.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = liner.GetComponent<MeshRenderer>();
            if (!renderer) renderer = liner.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = white;

            pole.localPosition = new Vector3(0f, 0.35f, 4.5f);
            pole.localScale = new Vector3(0.016f, 1f, 0.016f);
            flag.localPosition = new Vector3(0.12f, 0.73f, 4.5f);
            flag.localScale = new Vector3(0.24f, 0.15f, 0.012f);
            // Estas dos piezas son decoración. Su colisión impediría entrar a la bola.
            foreach (Collider collider in pole.GetComponents<Collider>())
                UnityEngine.Object.DestroyImmediate(collider);
            foreach (Collider collider in flag.GetComponents<Collider>())
                UnityEngine.Object.DestroyImmediate(collider);

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Mesh BuildLiner()
    {
        const float innerRadius = 0.077f;
        const float outerRadius = 0.091f;
        const float lipY = 0.002f;
        const float bottomY = -0.15f;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            vertices.Add(new Vector3(x * innerRadius, lipY, z * innerRadius));
            vertices.Add(new Vector3(x * outerRadius, lipY, z * outerRadius));
            vertices.Add(new Vector3(x * innerRadius, bottomY, z * innerRadius));
        }

        for (int i = 0; i < Segments; i++)
        {
            int a = i * 3;
            int b = a + 3;
            triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
            triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            triangles.Add(a); triangles.Add(a + 2); triangles.Add(b);
            triangles.Add(a + 2); triangles.Add(b + 2); triangles.Add(b);
        }

        var mesh = new Mesh { name = "Cazoleta blanca sin colision" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
