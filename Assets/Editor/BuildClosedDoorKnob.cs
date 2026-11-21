using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IRV.EditorTools
{
    public static class BuildClosedDoorKnob
    {
        private const string MeshPath = "Assets/door-lock/closed_knob_shell.asset";
        private const string KeyholePath = "Assets/door-lock/keyhole_silhouette.asset";
        private const string ObjectName = "Carcasa_opaca_del_pomo";
        private const string RimName = "Bocallave_del_pomo";

        [MenuItem("IRV/Cerrar aberturas de los pomos")]
        private static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity")
            {
                Debug.LogError("POMO: abre SampleScene antes de continuar.");
                return;
            }

            var controllers = Object.FindObjectsByType<KeyTurnController>(FindObjectsInactive.Include)
                .Where(c => c.transform.Find(RimName) != null).ToArray();
            if (controllers.Length != 2)
            {
                Debug.LogError("POMO: se esperaban dos bocallaves, encontradas " + controllers.Length);
                return;
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_DoorLock.mat");
            Material darkMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/door-lock/keyhole_recess.mat");
            if (material == null || darkMaterial == null)
            {
                Debug.LogError("POMO: no se encontro el material de la cerradura.");
                return;
            }

            Mesh generated = MakeShell();
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(generated, MeshPath);
                mesh = generated;
            }
            else
            {
                mesh.Clear();
                mesh.vertices = generated.vertices;
                mesh.triangles = generated.triangles;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Object.DestroyImmediate(generated);
                EditorUtility.SetDirty(mesh);
            }

            Mesh silhouette = AssetDatabase.LoadAssetAtPath<Mesh>(KeyholePath);
            Mesh freshSilhouette = MakeKeyholeSilhouette();
            if (silhouette == null)
            {
                AssetDatabase.CreateAsset(freshSilhouette, KeyholePath);
                silhouette = freshSilhouette;
            }
            else
            {
                silhouette.Clear();
                silhouette.vertices = freshSilhouette.vertices;
                silhouette.triangles = freshSilhouette.triangles;
                silhouette.RecalculateNormals();
                silhouette.RecalculateBounds();
                Object.DestroyImmediate(freshSilhouette);
                EditorUtility.SetDirty(silhouette);
            }

            foreach (var controller in controllers)
            {
                Transform rim = controller.transform.Find(RimName);
                Transform existing = rim.Find(ObjectName);
                GameObject go;
                if (existing == null)
                {
                    go = new GameObject(ObjectName);
                    Undo.RegisterCreatedObjectUndo(go, "Cerrar abertura del pomo");
                    go.transform.SetParent(rim, false);
                }
                else
                {
                    go = existing.gameObject;
                }
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                var filter = go.GetComponent<MeshFilter>();
                if (filter == null) filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                var renderer = go.GetComponent<MeshRenderer>();
                if (renderer == null) renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

                // El antiguo adorno exterior tenía un contorno poligonal.
                // Se oculta el adorno, pero se mantiene una pequeña ranura visible.
                var polygon = rim.GetComponent<MeshRenderer>();
                if (polygon != null)
                {
                    Undo.RecordObject(polygon, "Quitar borde poligonal de la bocallave");
                    polygon.enabled = false;
                }
                Transform dark = rim.Find("Interior_oscuro");
                if (dark != null)
                {
                    Undo.RecordObject(dark, "Mostrar solo la ranura de la llave");
                    dark.localPosition = new Vector3(0f, 0f, -0.0007f);
                    dark.localRotation = Quaternion.identity;
                    dark.localScale = Vector3.one;
                    var darkFilter = dark.GetComponent<MeshFilter>();
                    if (darkFilter != null) darkFilter.sharedMesh = silhouette;
                    var darkRenderer = dark.GetComponent<MeshRenderer>();
                    if (darkRenderer != null) darkRenderer.sharedMaterial = darkMaterial;
                }

                // La malla importada tiene aberturas que dejan ver su eje interior.
                // Solo se sustituye su aspecto; la cerradura y la llave siguen intactas.
                var original = controller.transform.parent.parent
                    .GetComponentsInChildren<MeshRenderer>(true)
                    .FirstOrDefault(r => r.name == "Line018");
                if (original != null)
                {
                    Undo.RecordObject(original, "Ocultar malla abierta del pomo");
                    original.enabled = false;
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("POMO_CERRADO: dos carcasas curvas colocadas; la bocallave y su interaccion permanecen.");
        }

        private static Mesh MakeShell()
        {
            // Distancia desde la cara de la bocallave, radio exterior del metal.
            Vector2[] profile =
            {
                new Vector2(-0.112f, 0f),
                new Vector2(-0.111f, 0.028f),
                new Vector2(-0.107f, 0.048f),
                new Vector2(-0.103f, 0.055f),
                new Vector2(-0.099f, 0.055f),
                new Vector2(-0.095f, 0.047f),
                new Vector2(-0.090f, 0.029f),
                new Vector2(-0.085f, 0.022f),
                new Vector2(-0.077f, 0.027f),
                new Vector2(-0.065f, 0.041f),
                new Vector2(-0.052f, 0.049f),
                new Vector2(-0.041f, 0.052f),
                new Vector2(-0.030f, 0.050f),
                new Vector2(-0.020f, 0.044f),
                new Vector2(-0.012f, 0.034f),
                new Vector2(-0.006f, 0.024f),
                new Vector2(-0.003f, 0.018f),
                new Vector2(-0.003f, 0f)
            };
            const int sides = 64;
            var vertices = new Vector3[profile.Length * sides];
            var triangles = new int[(profile.Length - 1) * sides * 6];
            for (int ring = 0; ring < profile.Length; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    float a = 2f * Mathf.PI * side / sides;
                    vertices[ring * sides + side] = new Vector3(
                        Mathf.Cos(a) * profile[ring].y,
                        Mathf.Sin(a) * profile[ring].y,
                        profile[ring].x);
                }
            }
            int t = 0;
            for (int ring = 0; ring < profile.Length - 1; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    int a = ring * sides + side;
                    int b = ring * sides + next;
                    int c = (ring + 1) * sides + side;
                    int d = (ring + 1) * sides + next;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                    triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
                }
            }
            var mesh = new Mesh { name = "Carcasa_opaca_del_pomo" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh MakeKeyholeSilhouette()
        {
            const int segments = 32;
            var vertices = new Vector3[segments + 1 + 4];
            var triangles = new int[segments * 3 + 6];
            vertices[0] = new Vector3(0f, 0.004f, 0.0001f);
            for (int i = 0; i < segments; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                vertices[i + 1] = new Vector3(
                    Mathf.Cos(angle) * 0.006f,
                    0.004f + Mathf.Sin(angle) * 0.006f,
                    0.0001f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % segments + 1;
            }
            int p = segments + 1;
            vertices[p] = new Vector3(-0.0025f, -0.014f, 0f);
            vertices[p + 1] = new Vector3(0.0025f, -0.014f, 0f);
            vertices[p + 2] = new Vector3(-0.0025f, 0.004f, 0f);
            vertices[p + 3] = new Vector3(0.0025f, 0.004f, 0f);
            int t = segments * 3;
            triangles[t] = p; triangles[t + 1] = p + 1; triangles[t + 2] = p + 2;
            triangles[t + 3] = p + 1; triangles[t + 4] = p + 3; triangles[t + 5] = p + 2;
            var mesh = new Mesh { name = "Ranura_de_llave" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
