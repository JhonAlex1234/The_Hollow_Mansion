using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IRV.EditorTools
{
    public static class SalonFumadorDecorator
    {
        const string AssetRoot = "Assets/Sala del fumador/";
        const string GroupName = "SalonFumador_Decor";
        static readonly string[] ModelPaths = {
            "wall-mounted-candle-holder/source/003_WallCandle_low.fbx",
            "vintage-framed-art-and-photos/source/PictureFramesGrp.fbx",
            "trolley-bar/model.fbx",
            "whiskey-decanterglass-lowpoly/source/sketchWhiskey.fbx",
            "persian-rug/source/rug01_MDL_nar.fbx.fbx",
            "vintage-gramophone/source/old gramophone.fbx",
            "early-1900s-wooden-coat-racks-type-b/source/Sketchfab_2023_08_12_13_15_45.blend",
            "vintage-newspaper/source/news paper/news paper.obj",
            "cigar-ashtray-used/source/Sketchfab_2020_06_17_14_00_02.blend",
            "bulldog-smoking-pipe/source/fef59a8750d043f18f4f5af26c88dbc9.fbx.fbx"
        };

        static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:F4}, {1:F4}, {2:F4})", v.x, v.y, v.z);
        static string Hierarchy(Transform t) => t.parent ? Hierarchy(t.parent) + "/" + t.name : t.name;
        static bool TryBounds(GameObject go, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return found;
        }
        static string BoundsText(Bounds b) => $"center={V(b.center)} size={V(b.size)} min={V(b.min)} max={V(b.max)}";

        [MenuItem("Tools/IRV/Analizar salón del fumador")]
        public static void Audit()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") throw new InvalidOperationException("Abre SampleScene antes de analizar.");
            var text = new StringBuilder();
            text.AppendLine("LIVE SCENE " + scene.path + " dirty=" + scene.isDirty);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (TryBounds(root, out var bounds))
                    text.AppendLine("ROOT " + root.name + " pos=" + V(root.transform.position) + " rot=" + V(root.transform.eulerAngles) + " " + BoundsText(bounds));
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.IndexOf("fum", StringComparison.OrdinalIgnoreCase) >= 0 || t.name == "Table (1)" || t.name == "Soft_Chair" || t.name == "fireplace_Wall" || t.name.StartsWith("Wall") || t.name.Contains("Telescopio") || t.name.StartsWith("Suelo") || t.name.StartsWith("Floor"))
                        if (TryBounds(t.gameObject, out var b)) text.AppendLine("ANCHOR " + Hierarchy(t) + " pos=" + V(t.position) + " rot=" + V(t.eulerAngles) + " " + BoundsText(b));
            }
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var relative in ModelPaths)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot + relative);
                    if (!asset) { text.AppendLine("MISSING " + relative); continue; }
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, preview);
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    text.AppendLine("ASSET " + relative + " scale=" + V(go.transform.localScale));
                    if (TryBounds(go, out var all)) text.AppendLine(" ALL " + BoundsText(all));
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        var mf = r.GetComponent<MeshFilter>();
                        text.AppendLine(" MESH " + Hierarchy(r.transform) + " localPos=" + V(r.transform.localPosition) + " rot=" + V(r.transform.eulerAngles) + " " + BoundsText(r.bounds) + " vertices=" + (mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : 0) + " materials=" + string.Join(";", r.sharedMaterials.Select(m => m ? m.name + ":" + m.shader.name : "NULL")));
                        if (r.name == "Object102") text.AppendLine(" SURFACES " + string.Join(";", HorizontalSurfaces(r.gameObject).OrderByDescending(p => p.Key).Select(p => p.Key + " area=" + p.Value)));
                    }
                    foreach (var m in go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct())
                        text.AppendLine(" MATERIAL " + m.name + " " + string.Join(";", m.GetTexturePropertyNames().Select(p => p + "=" + AssetDatabase.GetAssetPath(m.GetTexture(p)))));
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
            Directory.CreateDirectory(".utmp");
            File.WriteAllText(".utmp/SalonFumadorAudit.txt", text.ToString());
            Debug.Log("SALON_AUDIT_OK: .utmp/SalonFumadorAudit.txt (Renderer.bounds medidos en Editor)");
        }

        // Broad horizontal triangles identify a real tabletop/shelf, excluding handles and horns.
        static Dictionary<float, float> HorizontalSurfaces(GameObject go)
        {
            var planes = new Dictionary<float, float>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var vertices = mf.sharedMesh.vertices;
                var triangles = mf.sharedMesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = mf.transform.TransformPoint(vertices[triangles[i]]);
                    var b = mf.transform.TransformPoint(vertices[triangles[i + 1]]);
                    var c = mf.transform.TransformPoint(vertices[triangles[i + 2]]);
                    var normal = Vector3.Cross(b - a, c - a);
                    if (normal.sqrMagnitude < 1e-12f || normal.normalized.y < 0.98f) continue;
                    float y = Mathf.Round((a.y + b.y + c.y) / 3f * 1000f) / 1000f;
                    planes.TryGetValue(y, out float area);
                    planes[y] = area + normal.magnitude * 0.5f;
                }
            }
            return planes;
        }

        const string Generated = AssetRoot + "URP_Salon/";
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static readonly HashSet<string> PreparedTextures = new HashSet<string>();

        sealed class Room
        {
            public Vector3 origin, forward, right;
            public float front, back, left, rightWall, floor;
            public MeshFilter[] walls;
            public Vector3 Point(float r, float f, float y) => origin + right * r + forward * f + Vector3.up * (y - origin.y);
        }

        static GameObject Required(Scene scene, string name) => scene.GetRootGameObjects().Single(g => g.name == name);
        static Bounds B(GameObject go)
        {
            if (!TryBounds(go, out var b)) throw new InvalidOperationException("Modelo sin Renderer.bounds: " + go.name);
            return b;
        }
        static float Extent(Bounds b, Vector3 direction) => Vector3.Dot(b.extents, new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
        static float WallDistance(Vector3 origin, Vector3 direction, GameObject[] walls)
        {
            float best = float.PositiveInfinity;
            var across = Vector3.Cross(Vector3.up, direction);
            foreach (var wall in walls)
            {
                if (!wall.name.StartsWith("Wall", StringComparison.OrdinalIgnoreCase) && !wall.name.StartsWith("MasterWall", StringComparison.OrdinalIgnoreCase)) continue;
                if (!TryBounds(wall, out var b)) continue;
                if (b.size.y < 2.3f || Extent(b, direction) > 0.28f || Extent(b, across) < 0.3f) continue;
                if (Mathf.Abs(Vector3.Dot(b.center - origin, across)) > Extent(b, across)) continue;
                float d = Vector3.Dot(b.center - origin, direction) - Extent(b, direction);
                if (d > 0.5f) best = Mathf.Min(best, d);
            }
            if (float.IsInfinity(best)) throw new InvalidOperationException("No se ha encontrado una pared del salón.");
            return best;
        }
        static Room MeasureRoom(Scene scene, GameObject table, GameObject fireplace)
        {
            var tb = B(table);
            var delta = B(fireplace).center - tb.center;
            var f = Mathf.Abs(delta.z) > Mathf.Abs(delta.x) ? Vector3.forward * Mathf.Sign(delta.z) : Vector3.right * Mathf.Sign(delta.x);
            var all = scene.GetRootGameObjects();
            var floor = Required(scene, "Habitacle").transform.Find("Floor");
            if (!floor) throw new InvalidOperationException("Falta el suelo existente Habitacle/Floor.");
            var room = new Room { origin = tb.center, forward = f, right = Vector3.Cross(Vector3.up, f), floor = B(floor.gameObject).max.y };
            room.walls = all.Where(g => g.name.StartsWith("Wall", StringComparison.OrdinalIgnoreCase) || g.name.StartsWith("MasterWall", StringComparison.OrdinalIgnoreCase))
                .SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).Where(m => m.sharedMesh).ToArray();
            room.front = WallDistance(tb.center, f, all);
            room.back = WallDistance(tb.center, -f, all);
            room.left = WallDistance(tb.center, -room.right, all);
            room.rightWall = WallDistance(tb.center, room.right, all);
            if (room.left + room.rightWall < 4 || room.front + room.back < 4 || room.left + room.rightWall > 9 || room.front + room.back > 9)
                throw new InvalidOperationException("Los límites medidos no corresponden a esta habitación.");
            return room;
        }

        static GameObject Model(Scene scene, Transform parent, int index, string name, string part = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot + ModelPaths[index]);
            if (!asset) { Debug.LogWarning("SALON: modelo no importado: " + ModelPaths[index]); return null; }
            var wrapper = new GameObject(name);
            SceneManager.MoveGameObjectToScene(wrapper, scene);
            Undo.RegisterCreatedObjectUndo(wrapper, "Decorar salón del fumador");
            wrapper.transform.SetParent(parent, false);
            if (part == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                instance.transform.SetParent(wrapper.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
            }
            else
            {
                // Copy only the chosen mesh, preserving the original mesh/material asset references.
                // This avoids importing the other coat rack, all six frames or 60+ trolley accessories.
                var preview = EditorSceneManager.NewPreviewScene();
                try
                {
                    var sample = (GameObject)PrefabUtility.InstantiatePrefab(asset, preview);
                    sample.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var source = sample.GetComponentsInChildren<MeshFilter>(true).Single(m => m.name == part);
                    var child = new GameObject(part);
                    child.transform.SetParent(wrapper.transform, false);
                    child.transform.SetLocalPositionAndRotation(source.transform.position, source.transform.rotation);
                    child.transform.localScale = source.transform.lossyScale;
                    child.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    child.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<Renderer>().sharedMaterials;
                }
                finally { EditorSceneManager.ClosePreviewScene(preview); }
            }
            foreach (var light in wrapper.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var camera in wrapper.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var collider in wrapper.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var animator in wrapper.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var rigidbody in wrapper.GetComponentsInChildren<Rigidbody>(true)) rigidbody.isKinematic = true;
            foreach (var r in wrapper.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => DecorMaterial(index, m)).ToArray();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Simple;
            }
            // Texture reimports can refresh imported FBX instances. Persist their overrides afterwards.
            foreach (var light in wrapper.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var collider in wrapper.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var animator in wrapper.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var component in wrapper.GetComponentsInChildren<Component>(true))
                if (component && PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            return wrapper;
        }

        static void Height(GameObject g, float height) { if (g) g.transform.localScale *= height / B(g).size.y; }
        static void BottomAt(GameObject g, Vector3 center, float bottom)
        {
            if (!g) return;
            var b = B(g);
            g.transform.position += new Vector3(center.x - b.center.x, bottom - b.min.y, center.z - b.center.z);
        }
        static void OnWall(GameObject g, Room room, Vector3 wall, Vector3 inward, float height)
        {
            if (!g) return;
            wall.y = room.floor + height;
            wall = ActualWall(room, wall, inward);
            var b = B(g);
            var center = wall + inward * (Extent(b, inward) + 0.006f);
            center.y = room.floor + height;
            g.transform.position += center - b.center;
        }
        static Vector3 ActualWall(Room room, Vector3 expected, Vector3 inward)
        {
            var origin = expected + inward * 0.7f;
            var direction = -inward;
            float best = float.PositiveInfinity;
            foreach (var mf in room.walls)
            {
                var vertices = mf.sharedMesh.vertices;
                var triangles = mf.sharedMesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = mf.transform.TransformPoint(vertices[triangles[i]]);
                    var e1 = mf.transform.TransformPoint(vertices[triangles[i + 1]]) - a;
                    var e2 = mf.transform.TransformPoint(vertices[triangles[i + 2]]) - a;
                    var p = Vector3.Cross(direction, e2);
                    float determinant = Vector3.Dot(e1, p);
                    if (Mathf.Abs(determinant) < 1e-8f) continue;
                    var t = origin - a;
                    float u = Vector3.Dot(t, p) / determinant;
                    if (u < 0 || u > 1) continue;
                    var q = Vector3.Cross(t, e1);
                    float v = Vector3.Dot(direction, q) / determinant;
                    if (v < 0 || u + v > 1) continue;
                    float distance = Vector3.Dot(e2, q) / determinant;
                    if (distance > 0 && distance < 1.2f) best = Mathf.Min(best, distance);
                }
            }
            if (float.IsInfinity(best)) throw new InvalidOperationException("No se ha encontrado una cara de pared en " + V(expected));
            return origin + direction * best;
        }
        static float Surface(GameObject g, float minimumArea)
        {
            var surfaces = HorizontalSurfaces(g).Where(p => p.Value >= minimumArea).OrderByDescending(p => p.Key).ToArray();
            if (surfaces.Length == 0) throw new InvalidOperationException("No hay una superficie de apoyo amplia en " + g.name);
            return surfaces[0].Key;
        }

        static Texture2D OriginalTexture(int index, string match)
        {
            string folder = AssetRoot + ModelPaths[index].Split('/')[0] + "/textures";
            string path = AssetDatabase.FindAssets("t:Texture2D", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileName(p).IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(p => p.EndsWith(".jpg") ? 0 : 1).ThenBy(p => p).FirstOrDefault();
            return path == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void PrepareTexture(Texture texture, bool normal, int maxSize = 2048)
        {
            if (!texture) return;
            var path = AssetDatabase.GetAssetPath(texture);
            if (!path.StartsWith(AssetRoot) || !PreparedTextures.Add(path)) return;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return;
            if (normal) importer.textureType = TextureImporterType.NormalMap;
            var settings = importer.GetPlatformTextureSettings("Android");
            settings.name = "Android";
            settings.overridden = true;
            settings.maxTextureSize = maxSize;
            settings.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
        }
        static Texture2D LoadPixels(Texture source)
        {
            if (!source) return null;
            var result = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!ImageConversion.LoadImage(result, File.ReadAllBytes(AssetDatabase.GetAssetPath(source)))) throw new IOException("No se puede leer " + source.name);
            return result;
        }
        static Texture2D PackedMetallic(string key, Texture metal, Texture rough)
        {
            if (!metal && !rough) return null;
            var path = Generated + key + "_MetallicSmoothness.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            var m = LoadPixels(metal);
            var r = LoadPixels(rough);
            int size = Mathf.Min(1024, Mathf.Max(m ? m.width : 0, r ? r.width : 0));
            var output = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            try
            {
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    byte metallic = (byte)Mathf.RoundToInt((m ? m.GetPixelBilinear(u, v).r : 0f) * 255f);
                    byte smoothness = (byte)Mathf.RoundToInt((r ? 1f - r.GetPixelBilinear(u, v).r : 0.35f) * 255f);
                    pixels[y * size + x] = new Color32(metallic, metallic, metallic, smoothness);
                }
                output.SetPixels32(pixels);
                File.WriteAllBytes(path, output.EncodeToPNG());
            }
            finally
            {
                if (m) UnityEngine.Object.DestroyImmediate(m);
                if (r) UnityEngine.Object.DestroyImmediate(r);
                UnityEngine.Object.DestroyImmediate(output);
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
            var packed = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            PrepareTexture(packed, false, 1024);
            return packed;
        }
        static Material DecorMaterial(int index, Material original)
        {
            string key = "Salon_" + index + (index == 3 && original && original.name.Contains("Glass") ? "_Glass" : "");
            if (Materials.TryGetValue(key, out var cached)) return cached;
            string path = Generated + key + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) { Materials[key] = material; return material; }
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = key, enableInstancing = true };
            string baseMatch = "Base", normalMatch = "Normal", metalMatch = "Met", roughMatch = "Rou";
            if (index == 1) baseMatch = "_Bas";
            if (index == 2) { baseMatch = "albedo"; metalMatch = "metallic"; roughMatch = "roughness"; }
            if (index == 3)
            {
                string prefix = key.EndsWith("Glass") ? "WhiskeyGlassLowPoly_WhiskeyGlass_" : "WhiskeyBottleLowPoly_WhiskeyBottle_";
                baseMatch = prefix + "Base"; normalMatch = prefix + "Normal"; metalMatch = prefix + "Met"; roughMatch = prefix + "Rou";
            }
            if (index == 4) baseMatch = "diff";
            if (index == 6) { baseMatch = "Ornate_Albedo"; normalMatch = "Ornate_Normal"; metalMatch = "Ornate_MetallicSmoothness"; }
            if (index == 7) baseMatch = "classic-newspaper";
            if (index == 9) normalMatch = "Norma";
            var albedo = OriginalTexture(index, baseMatch);
            var normal = OriginalTexture(index, normalMatch);
            var metal = OriginalTexture(index, metalMatch);
            var rough = OriginalTexture(index, roughMatch);
            if (!albedo) throw new InvalidOperationException("Falta la textura original de color de " + ModelPaths[index]);
            PrepareTexture(albedo, false, index == 4 || index == 2 || index == 1 ? 2048 : 1024);
            PrepareTexture(normal, true, index == 2 ? 2048 : 1024);
            material.SetTexture("_BaseMap", albedo);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", index == 4 || index == 7 ? 0.08f : 0.45f);
            if (normal) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); }
            var packed = index == 6 ? metal : PackedMetallic(key, metal, rough);
            if (packed)
            {
                if (index == 6)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(packed));
                    importer.sRGBTexture = false;
                    importer.SaveAndReimport();
                }
                PrepareTexture(packed, false, 1024);
                material.SetTexture("_MetallicGlossMap", packed);
                material.SetFloat("_Smoothness", 1);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (index == 2 || index == 5)
            {
                var ao = OriginalTexture(index, "AO");
                if (ao) { PrepareTexture(ao, false, 1024); material.SetTexture("_OcclusionMap", ao); material.EnableKeyword("_OCCLUSIONMAP"); }
            }
            if (index == 3)
            {
                material.SetFloat("_Surface", 1);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0);
                material.SetColor("_BaseColor", new Color(1, 1, 1, key.EndsWith("Glass") ? 0.7f : 0.9f));
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3000;
            }
            if (index == 7) material.SetFloat("_Cull", 0);
            AssetDatabase.CreateAsset(material, path);
            Materials[key] = material;
            return material;
        }

        [MenuItem("Tools/IRV/Revisar apoyos del salón")]
        public static void CheckPlacement()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity" || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Abre SampleScene fuera de Play Mode.");
            var decor = Required(scene, GroupName);
            var room = MeasureRoom(scene, Required(scene, "Table (1)"), Required(scene, "fireplace_Wall"));
            foreach (var mat in decor.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && m.name.StartsWith("Salon_")).Distinct())
                foreach (string property in new[] { "_MetallicGlossMap", "_OcclusionMap" })
                {
                    var texture = mat.GetTexture(property);
                    if (!texture) continue;
                    var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                    if (importer && importer.sRGBTexture) { importer.sRGBTexture = false; importer.SaveAndReimport(); }
                }
            // Imported model files may contain studio lights/physics; these belong only to the new decor.
            foreach (var light in decor.GetComponentsInChildren<Light>(true)) { Undo.RecordObject(light, "Desactivar luz importada decorativa"); light.enabled = false; }
            foreach (var collider in decor.GetComponentsInChildren<Collider>(true)) { Undo.RecordObject(collider, "Desactivar collider decorativo"); collider.enabled = false; }
            foreach (var animator in decor.GetComponentsInChildren<Animator>(true)) { Undo.RecordObject(animator, "Desactivar animador decorativo"); animator.enabled = false; }
            foreach (var component in decor.GetComponentsInChildren<Component>(true))
                if (component && PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            foreach (Transform child in decor.transform)
            {
                bool candle = child.name.StartsWith("Aplique_");
                bool frame = child.name.StartsWith("Cuadro_");
                if (!candle && !frame) continue;
                var b = B(child.gameObject);
                float r = Vector3.Dot(b.center - room.origin, room.right);
                float f = Vector3.Dot(b.center - room.origin, room.forward);
                bool left = child.name.Contains("Pared_Izquierda");
                Vector3 inward = candle ? -room.forward : left ? room.right : -room.right;
                var wall = candle ? room.Point(r, room.front, b.center.y) : room.Point(left ? -room.left : room.rightWall, f, b.center.y);
                Undo.RecordObject(child, "Ajustar contacto con pared real");
                OnWall(child.gameObject, room, wall, inward, b.center.y - room.floor);
            }
            var renderers = decor.GetComponentsInChildren<Renderer>(true);
            if (renderers.Any(r => r.sharedMaterials.Any(m => !m || !m.shader || !m.HasProperty("_BaseMap") || !m.GetTexture("_BaseMap"))))
                throw new InvalidOperationException("Hay un material decorativo sin textura original.");
            if (decor.GetComponentsInChildren<Light>(true).Any(l => l.enabled) || decor.GetComponentsInChildren<Collider>(true).Any(c => c.enabled))
                throw new InvalidOperationException("Hay luces o colliders decorativos activos.");
            var report = new StringBuilder();
            report.AppendLine("REVISION FINAL: paredes medidas por intersección con sus triángulos, separación 6 mm.");
            report.AppendLine("Habitación: " + (room.left + room.rightWall).ToString("F3") + " x " + (room.front + room.back).ToString("F3") + " m.");
            report.AppendLine("Grupos=" + decor.transform.childCount + "; Renderers=" + renderers.Length + "; materiales compartidos=" + renderers.SelectMany(r => r.sharedMaterials).Distinct().Count()
                + "; triángulos=" + decor.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh).Sum(m => m.sharedMesh.triangles.Length / 3));
            foreach (Transform child in decor.transform) report.AppendLine(child.name + " " + BoundsText(B(child.gameObject)));
            var small = new[] { "Periodico_Sobre_Mesa", "Cenicero_Sobre_Mesa", "Pipa_Junto_Cenicero" }.Select(n => B(decor.transform.Find(n).gameObject)).ToArray();
            for (int i = 0; i < small.Length; i++) for (int j = i + 1; j < small.Length; j++)
                if (small[i].Intersects(small[j])) throw new InvalidOperationException("Hay intersección entre los adornos de la mesa.");
            var tableBounds = B(Required(scene, "Table (1)"));
            foreach (string name in new[] { "Carrito_Bebidas", "Soporte_Gramofono_Madera", "Perchero_Entrada_Izquierda" })
            {
                var b = B(decor.transform.Find(name).gameObject);
                float gap = Mathf.Abs(Vector3.Dot(b.center - tableBounds.center, room.right)) - Extent(b, room.right) - Extent(tableBounds, room.right);
                report.AppendLine("Separación lateral mesa / " + name + ": " + gap.ToString("F3") + " m.");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.FlushUndoRecordObjects();
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("No se ha guardado la revisión.");
            File.AppendAllText(".utmp/SalonFumadorResultado.txt", "\n" + report);
            Selection.activeGameObject = null;
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(room.Point(0, 0, room.floor + 1.05f), Quaternion.LookRotation(-room.forward + Vector3.down * 0.12f), 1.15f);
            Debug.Log("SALON_REVISION_OK: apoyos, materiales y separación comprobados; escena guardada.");
        }

        static GameObject Stand(Scene scene, Transform parent, Vector3 center, float floor, float height, Material wood)
        {
            var stand = new GameObject("Soporte_Gramofono_Madera");
            SceneManager.MoveGameObjectToScene(stand, scene);
            stand.transform.SetParent(parent, false);
            stand.transform.position = new Vector3(center.x, floor, center.z);
            Undo.RegisterCreatedObjectUndo(stand, "Soporte del gramófono");
            Action<string, Vector3, Vector3> cube = (name, pos, size) =>
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = name;
                piece.transform.SetParent(stand.transform, false);
                piece.transform.localPosition = pos;
                piece.transform.localScale = size;
                UnityEngine.Object.DestroyImmediate(piece.GetComponent<BoxCollider>());
                piece.GetComponent<Renderer>().sharedMaterial = wood;
                piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            };
            cube("Tablero", new Vector3(0, height - 0.03f, 0), new Vector3(0.72f, 0.06f, 0.72f));
            foreach (float x in new[] { -0.28f, 0.28f }) foreach (float z in new[] { -0.28f, 0.28f })
                cube("Pata", new Vector3(x, (height - 0.06f) / 2, z), new Vector3(0.055f, height - 0.06f, 0.055f));
            return stand;
        }

        [MenuItem("Tools/IRV/Decorar salón del fumador")]
        public static void Decorate()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/SampleScene.unity")
                throw new InvalidOperationException("Abre SampleScene fuera de Play Mode.");
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == GroupName);
            if (existing) { Selection.activeGameObject = existing; Debug.Log("SALON: ya existe SalonFumador_Decor. No se crean duplicados ni se sobrescribe la decoración."); return; }
            var table = Required(scene, "Table (1)");
            var fireplace = Required(scene, "fireplace_Wall");
            var room = MeasureRoom(scene, table, fireplace);
            var sideArch = B(Required(scene, "WallArch"));
            var telescope = B(Required(scene, "TelescopioAntiguo_Chimenea"));
            float barStart = Vector3.Dot(sideArch.center - room.origin, room.forward) + Extent(sideArch, room.forward);
            float barEnd = Vector3.Dot(telescope.center - room.origin, room.forward) - Extent(telescope, room.forward);
            float barF = (barStart + barEnd) / 2;
            var prior = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).Where(c => c)
                .ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            Directory.CreateDirectory(".utmp/SalonFumador-BeforeDecoration-20261122");
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new IOException("No se ha guardado el trabajo previo.");
            string backup = ".utmp/SalonFumador-BeforeDecoration-20261122/SampleScene.unity";
            if (!File.Exists(backup)) File.Copy(scene.path, backup);
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
            Materials.Clear(); PreparedTextures.Clear();
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Decorar salón del fumador");
            try
            {
                var group = new GameObject(GroupName);
                SceneManager.MoveGameObjectToScene(group, scene);
                Undo.RegisterCreatedObjectUndo(group, "Decoración del salón");
                var parent = group.transform;
                float fireR = Vector3.Dot(B(fireplace).center - room.origin, room.right);
                float spacing = Extent(B(fireplace), room.right) + 0.47f;
                for (int i = 0; i < 2; i++)
                {
                    var candle = Model(scene, parent, 0, i == 0 ? "Aplique_Chimenea_Izquierdo" : "Aplique_Chimenea_Derecho");
                    if (!candle) continue;
                    candle.transform.rotation = Quaternion.FromToRotation(Vector3.left, -room.forward);
                    Height(candle, 0.34f);
                    OnWall(candle, room, room.Point(fireR + (i == 0 ? -spacing : spacing), room.front, room.floor), -room.forward, 1.96f);
                }
                string[] frames = { "pictureFrame1", "pictureFrame2", "pictureFrame3" };
                for (int i = 0; i < 3; i++)
                {
                    bool left = i == 0;
                    var frame = Model(scene, parent, 1, "Cuadro_" + (left ? "Pared_Izquierda" : "Pared_Derecha_" + i), frames[i]);
                    if (!frame) continue;
                    var inward = left ? room.right : -room.right;
                    frame.transform.rotation = Quaternion.LookRotation(inward);
                    Height(frame, i == 1 ? 0.56f : 0.72f);
                    float f = i == 0 ? barF : i == 1 ? -room.back * 0.65f : room.front * 0.72f;
                    OnWall(frame, room, room.Point(left ? -room.left : room.rightWall, f, room.floor), inward, 1.84f);
                }
                var trolley = Model(scene, parent, 2, "Carrito_Bebidas", "Object102");
                float shelf = 0;
                if (trolley)
                {
                    trolley.transform.rotation = Quaternion.LookRotation(room.right);
                    Height(trolley, 0.90f);
                    float available = barEnd - barStart - 0.07f;
                    if (available < 0.35f) throw new InvalidOperationException("No hay espacio libre entre el arco lateral y el telescopio para el carrito.");
                    if (2 * Extent(B(trolley), room.forward) > available) trolley.transform.localScale *= available / (2 * Extent(B(trolley), room.forward));
                    var b = B(trolley);
                    BottomAt(trolley, room.Point(-room.left + Extent(b, room.right) + 0.08f, barF, room.floor), room.floor + 0.002f);
                    shelf = Surface(trolley, B(trolley).size.x * B(trolley).size.z * 0.2f);
                    var whiskey = Model(scene, parent, 3, "Licorera_y_Vaso_Sobre_Carrito");
                    if (whiskey)
                    {
                        whiskey.transform.rotation = Quaternion.LookRotation(room.right);
                        Height(whiskey, 0.30f);
                        BottomAt(whiskey, B(trolley).center, shelf + 0.001f);
                    }
                }
                var rug = Model(scene, parent, 4, "Alfombra_Persa_Bajo_Mesa");
                if (rug)
                {
                    var b = B(rug);
                    rug.transform.localScale = new Vector3(2.65f / b.size.x, 0.35f, 3.25f / b.size.z);
                    rug.transform.rotation = Quaternion.LookRotation(room.forward);
                    BottomAt(rug, B(table).center, room.floor + 0.001f);
                }
                var gramophone = Model(scene, parent, 5, "Gramofono_Pared_Derecha");
                if (gramophone)
                {
                    var wood = table.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).First(m => m);
                    var support = Stand(scene, parent, room.Point(room.rightWall - 0.46f, -room.back * 0.42f, room.floor), room.floor, 0.65f, wood);
                    gramophone.transform.rotation = Quaternion.LookRotation(-room.right);
                    Height(gramophone, 0.76f);
                    // Centre the cabinet/base on the support, rather than the offset horn's bounds.
                    var baseMesh = gramophone.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Cube.001");
                    var baseCenter = baseMesh.bounds.center;
                    gramophone.transform.position += new Vector3(B(support).center.x - baseCenter.x, room.floor + 0.651f - B(gramophone).min.y, B(support).center.z - baseCenter.z);
                }
                var coat = Model(scene, parent, 6, "Perchero_Entrada_Izquierda", "Early 1900s Wooden Coat Rack Type B Ornate");
                if (coat)
                {
                    Height(coat, 1.5f);
                    var b = B(coat);
                    BottomAt(coat, room.Point(-room.left + Extent(b, room.right) + 0.08f, -room.back + Extent(b, room.forward) + 0.035f, room.floor), room.floor + 0.001f);
                }
                float top = Surface(table, 0.1f);
                var newspaper = Model(scene, parent, 7, "Periodico_Sobre_Mesa");
                if (newspaper)
                {
                    newspaper.transform.rotation = Quaternion.LookRotation(room.forward) * Quaternion.Euler(0, -14, 0);
                    newspaper.transform.localScale *= 0.42f / Mathf.Max(B(newspaper).size.x, B(newspaper).size.z);
                    BottomAt(newspaper, room.Point(-0.27f, -0.15f, top), top + 0.0015f);
                }
                var ashtray = Model(scene, parent, 8, "Cenicero_Sobre_Mesa");
                if (ashtray)
                {
                    ashtray.transform.localScale *= 0.18f / B(ashtray).size.x;
                    BottomAt(ashtray, room.Point(0.23f, 0.1f, top), top + 0.001f);
                }
                var pipe = Model(scene, parent, 9, "Pipa_Junto_Cenicero");
                if (pipe)
                {
                    pipe.transform.rotation = Quaternion.LookRotation(room.forward) * Quaternion.Euler(0, 22, 0);
                    pipe.transform.localScale *= 0.18f / Mathf.Max(B(pipe).size.x, B(pipe).size.z);
                    BottomAt(pipe, room.Point(0.17f, -0.16f, top), top + 0.001f);
                }
                foreach (var t in group.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                foreach (var pair in prior)
                    if (!pair.Key || EditorJsonUtility.ToJson(pair.Key) != pair.Value) throw new InvalidOperationException("Un objeto previo ha cambiado: " + (pair.Key ? pair.Key.name : "destruido"));
                var report = new StringBuilder();
                report.AppendLine("SALON DECORADO CON UNITY EDITOR / " + scene.path);
                report.AppendLine("Dimensiones medidas: " + (room.left + room.rightWall).ToString("F3") + " x " + (room.front + room.back).ToString("F3") + " m; suelo=" + room.floor);
                report.AppendLine("Componentes anteriores sin modificar: " + prior.Count);
                report.AppendLine("Mesa: " + BoundsText(B(table)) + " superficie=" + top + "; balda carrito=" + shelf);
                foreach (Transform child in parent) report.AppendLine(child.name + " " + BoundsText(B(child.gameObject)));
                report.AppendLine("Sin luces nuevas activas, sin colliders decorativos activos, sin rebake. Materiales URP con texturas originales; Android ASTC 6x6, 1024/2048.");
                foreach (var mat in Materials.Values) AssetDatabase.SaveAssetIfDirty(mat);
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.FlushUndoRecordObjects();
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("No se ha guardado SampleScene.");
                report.AppendLine("SaveScene=True; dirty=" + scene.isDirty);
                File.WriteAllText(".utmp/SalonFumadorResultado.txt", report.ToString());
                Undo.CollapseUndoOperations(undo);
                Selection.activeGameObject = group;
                if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(room.Point(0, 0.3f, room.floor + 1.05f), Quaternion.LookRotation(room.forward + Vector3.down * 0.13f), 1.15f);
                Debug.Log("SALON_DECOR_OK: SampleScene guardada. " + parent.childCount + " grupos decorativos. Informe: .utmp/SalonFumadorResultado.txt");
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                throw;
            }
        }
    }
}
