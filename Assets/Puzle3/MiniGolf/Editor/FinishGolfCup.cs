using System;
using System.Collections.Generic;
using MiniGolf;
using UnityEditor;
using UnityEngine;

public static class FinishGolfCup
{
    const string Root = "Assets/Puzle3/MiniGolf/";
    const string FloorMeshPath = Root + "Fondo cazoleta blanca.asset";
    const string MaterialPath = Root + "Cazoleta blanca.mat";
    const int Segments = 64;
    const float Radius = 0.077f;

    [MenuItem("MiniGolf/Cerrar fondo de cazoleta")]
    public static void Apply()
    {
        Material white = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!white) throw new InvalidOperationException("Falta el material de la cazoleta blanca.");

        Mesh floorMesh = AssetDatabase.LoadAssetAtPath<Mesh>(FloorMeshPath);
        if (!floorMesh)
        {
            floorMesh = BuildFloorMesh();
            AssetDatabase.CreateAsset(floorMesh, FloorMeshPath);
        }

        UpdatePrefab(Root + "Prefabs/MiniGolfHole01.prefab", floorMesh, white);
        UpdatePrefab(Root + "Prefabs/MiniGolfHole01_Ensamblable.prefab", floorMesh, white);
        AssetDatabase.SaveAssets();
        Debug.Log("FONDO_CAZOLETA_OK: ambos hoyos tienen fondo blanco y punto de reposo para la bola.");
    }

    static void UpdatePrefab(string path, Mesh mesh, Material material)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (!root) throw new InvalidOperationException("No se encontró el hoyo: " + path);
        try
        {
            Transform liner = root.transform.Find("Cazoleta blanca");
            Transform detector = root.transform.Find("Detector hoyo");
            GolfCup cup = detector ? detector.GetComponent<GolfCup>() : null;
            if (!liner || !cup) throw new InvalidOperationException("Falta la cazoleta o el detector en " + path);

            Transform floor = root.transform.Find("Fondo cazoleta blanca");
            if (!floor)
            {
                floor = new GameObject("Fondo cazoleta blanca").transform;
                floor.SetParent(root.transform, false);
            }
            floor.localPosition = new Vector3(0f, -0.15f, 4.5f);
            floor.localRotation = Quaternion.identity;
            floor.localScale = Vector3.one;
            MeshFilter filter = floor.GetComponent<MeshFilter>();
            if (!filter) filter = floor.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
            if (!renderer) renderer = floor.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            MeshCollider collider = floor.GetComponent<MeshCollider>();
            if (!collider) collider = floor.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = false;
            collider.isTrigger = false;

            // La bandera ocupa el centro; la bola descansa a su lado.
            Transform rest = root.transform.Find("Punto reposo bola");
            if (!rest)
            {
                rest = new GameObject("Punto reposo bola").transform;
                rest.SetParent(root.transform, false);
            }
            rest.localPosition = new Vector3(0.043f, -0.125f, 4.5f);
            rest.localRotation = Quaternion.identity;
            rest.localScale = Vector3.one;

            SerializedObject serializedCup = new SerializedObject(cup);
            serializedCup.FindProperty("restingPoint").objectReferenceValue = rest;
            serializedCup.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Mesh BuildFloorMesh()
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        vertices.Add(Vector3.zero);
        for (int i = 0; i < Segments; i++)
        {
            float angle = 2f * Mathf.PI * i / Segments;
            vertices.Add(new Vector3(Mathf.Cos(angle) * Radius, 0f, Mathf.Sin(angle) * Radius));
        }
        int bottomCenter = vertices.Count;
        vertices.Add(new Vector3(0f, -0.008f, 0f));
        int bottomRing = vertices.Count;
        for (int i = 0; i < Segments; i++)
        {
            float angle = 2f * Mathf.PI * i / Segments;
            vertices.Add(new Vector3(Mathf.Cos(angle) * Radius, -0.008f, Mathf.Sin(angle) * Radius));
        }
        for (int i = 0; i < Segments; i++)
        {
            int next = (i + 1) % Segments;
            int topA = 1 + i;
            int topB = 1 + next;
            int bottomA = bottomRing + i;
            int bottomB = bottomRing + next;
            triangles.Add(0); triangles.Add(topB); triangles.Add(topA);
            triangles.Add(bottomCenter); triangles.Add(bottomA); triangles.Add(bottomB);
            triangles.Add(topA); triangles.Add(topB); triangles.Add(bottomA);
            triangles.Add(topB); triangles.Add(bottomB); triangles.Add(bottomA);
        }
        var mesh = new Mesh { name = "Fondo circular cazoleta blanca" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}