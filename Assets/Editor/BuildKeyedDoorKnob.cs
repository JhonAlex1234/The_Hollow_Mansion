using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IRV.EditorTools
{
    public static class BuildKeyedDoorKnob
    {
        private const string MeshPath = "Assets/door-lock/keyhole_rim.asset";
        private const string RimMaterialPath = "Assets/door-lock/keyhole_rim.mat";
        private const string RecessMaterialPath = "Assets/door-lock/keyhole_recess.mat";
        private const string VisualName = "Bocallave_del_pomo";

        [MenuItem("IRV/Añadir bocallave a los pomos de la puerta")]
        private static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity")
            {
                Debug.LogError("BOCALLAVE: abre SampleScene antes de continuar.");
                return;
            }

            var sockets = Object.FindObjectsByType<KeyTurnController>(FindObjectsSortMode.None);
            if (sockets.Length != 2)
            {
                Debug.LogError("BOCALLAVE: se esperaban dos puntos de llave; encontrados " + sockets.Length + ". Sin cambios.");
                return;
            }

            foreach (var controller in sockets)
            {
                if (controller.socket == null || controller.keySnapPoint == null ||
                    controller.doorController == null || controller.socket.GetComponent<BoxCollider>() == null ||
                    controller.transform.parent == null || controller.transform.parent.parent == null)
                {
                    Debug.LogError("BOCALLAVE: una cerradura esta incompleta. Sin cambios.");
                    return;
                }
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("BOCALLAVE: falta el shader URP/Lit. Sin cambios.");
                return;
            }

            Mesh rimMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (rimMesh == null)
            {
                rimMesh = MakeRimMesh();
                AssetDatabase.CreateAsset(rimMesh, MeshPath);
            }
            else
            {
                Mesh updated = MakeRimMesh();
                rimMesh.Clear();
                rimMesh.vertices = updated.vertices;
                rimMesh.triangles = updated.triangles;
                rimMesh.RecalculateNormals();
                rimMesh.RecalculateBounds();
                Object.DestroyImmediate(updated);
                EditorUtility.SetDirty(rimMesh);
            }
            Material rim = GetMaterial(RimMaterialPath, lit, new Color(0.42f, 0.29f, 0.12f), 0.8f, 0.35f);
            Material recess = GetMaterial(RecessMaterialPath, lit, new Color(0.012f, 0.009f, 0.006f), 0f, 0.05f);
            int created = 0;

            foreach (var controller in sockets)
            {
                Transform socket = controller.transform;
                Transform existing = socket.Find(VisualName);
                if (existing != null)
                {
                    continue;
                }

                Transform lockRoot = socket.parent.parent;
                Transform door = controller.doorController.doorPivot;
                float side = Mathf.Sign(door.InverseTransformPoint(lockRoot.position).z);
                if (side == 0f)
                {
                    Debug.LogError("BOCALLAVE: no se puede determinar el lado de la puerta. Sin cambios.");
                    return;
                }
                Vector3 outward = door.TransformDirection(Vector3.forward * side).normalized;
                float front = float.NegativeInfinity;
                foreach (var renderer in lockRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.name == VisualName)
                        continue;
                    Bounds b = renderer.bounds;
                    float edge = Vector3.Dot(b.center, outward) +
                        Mathf.Abs(outward.x) * b.extents.x +
                        Mathf.Abs(outward.y) * b.extents.y +
                        Mathf.Abs(outward.z) * b.extents.z;
                    front = Mathf.Max(front, edge);
                }
                if (float.IsInfinity(front))
                {
                    Debug.LogError("BOCALLAVE: no se encontro la malla del pomo. Sin cambios.");
                    return;
                }

                Vector3 insertion = socket.TransformPoint(socket.GetComponent<BoxCollider>().center);
                Vector3 face = insertion + outward * (front - Vector3.Dot(insertion, outward) + 0.003f);
                var root = new GameObject(VisualName);
                Undo.RegisterCreatedObjectUndo(root, "Añadir bocallave al pomo");
                root.transform.SetParent(socket, true);
                root.transform.SetPositionAndRotation(face, Quaternion.LookRotation(outward, door.up));

                var filter = root.AddComponent<MeshFilter>();
                filter.sharedMesh = rimMesh;
                var rendererRim = root.AddComponent<MeshRenderer>();
                rendererRim.sharedMaterial = rim;

                var dark = GameObject.CreatePrimitive(PrimitiveType.Quad);
                dark.name = "Interior_oscuro";
                Undo.RegisterCreatedObjectUndo(dark, "Añadir interior de la bocallave");
                dark.transform.SetParent(root.transform, false);
                dark.transform.localPosition = Vector3.back * 0.0007f;
                dark.transform.localScale = Vector3.one * 0.04f;
                Object.DestroyImmediate(dark.GetComponent<Collider>());
                dark.GetComponent<MeshRenderer>().sharedMaterial = recess;
                created++;
            }

            AssetDatabase.SaveAssets();
            if (created > 0)
                EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("BOCALLAVE_OK: " + created + " bocallaves alineadas con la llave. Guarda la escena.", sockets[0]);
        }

        private static Material GetMaterial(string path, Shader shader, Color color, float metallic, float smoothness)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(shader);
            material.name = System.IO.Path.GetFileNameWithoutExtension(path);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Mesh MakeRimMesh()
        {
            Vector2[] hole =
            {
                new Vector2(-0.004f, -0.018f), new Vector2(0.004f, -0.018f),
                new Vector2(0.004f, -0.005f), new Vector2(0.008f, -0.003f),
                new Vector2(0.009f, 0.003f), new Vector2(0.006f, 0.009f),
                new Vector2(0f, 0.011f), new Vector2(-0.006f, 0.009f),
                new Vector2(-0.009f, 0.003f), new Vector2(-0.008f, -0.003f),
                new Vector2(-0.004f, -0.005f)
            };
            int n = hole.Length;
            var vertices = new Vector3[n * 4];
            var triangles = new int[n * 24];
            for (int i = 0; i < n; i++)
            {
                Vector2 outer = hole[i].normalized * 0.022f;
                vertices[i * 4] = new Vector3(outer.x, outer.y, 0f);
                vertices[i * 4 + 1] = new Vector3(hole[i].x * 0.58f, hole[i].y * 0.58f, 0f);
                vertices[i * 4 + 2] = new Vector3(outer.x, outer.y, -0.006f);
                vertices[i * 4 + 3] = new Vector3(hole[i].x * 0.58f, hole[i].y * 0.58f, -0.006f);
                int j = (i + 1) % n;
                int a = i * 4, b = j * 4, t = i * 24;
                AddQuad(triangles, t, a, b, b + 1, a + 1);
                AddQuad(triangles, t + 6, a + 2, a + 3, b + 3, b + 2);
                AddQuad(triangles, t + 12, a, a + 2, b + 2, b);
                AddQuad(triangles, t + 18, a + 1, b + 1, b + 3, a + 3);
            }
            var mesh = new Mesh { name = "Bocallave_del_pomo" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(int[] triangles, int offset, int a, int b, int c, int d)
        {
            triangles[offset] = a; triangles[offset + 1] = b; triangles[offset + 2] = c;
            triangles[offset + 3] = a; triangles[offset + 4] = c; triangles[offset + 5] = d;
        }
    }
}
