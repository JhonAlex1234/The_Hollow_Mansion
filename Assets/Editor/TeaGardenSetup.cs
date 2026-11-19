using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IRV.EditorTools
{
    public static class TeaGardenSetup
    {
        const string cupPath = "Assets/_Tea&coffe_service/Prefabs/tea_cup.prefab";
        const string saucerPath = "Assets/_Tea&coffe_service/Prefabs/saucer.prefab";
        const string materialPath = "Assets/_Tea&coffe_service/Materials/tea_service.mat";
        const string groupName = "Servicio_Te_Jardin";

        [MenuItem("IRV/Apoyar mesa y sillas en el suelo")]
        static void GroundTable()
        {
            GameObject table = GameObject.Find("Mesa_Jardin_Ornamnetal");
            GameObject service = GameObject.Find(groupName);
            if (!table || !service) { Debug.LogError("ALTURA_JARDIN: faltan la mesa o las tazas."); return; }
            float bottom = float.PositiveInfinity;
            foreach (Renderer r in table.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.min.y < bottom) bottom = r.bounds.min.y;
            if (float.IsInfinity(bottom) || float.IsNaN(bottom) || bottom < 0.30f || bottom > 0.50f)
            {
                Debug.LogError("ALTURA_JARDIN: altura inesperada " + bottom + ". Sin cambios.");
                return;
            }
            Undo.SetCurrentGroupName("Apoyar mesa, sillas y tazas en el suelo");
            Undo.RecordObject(table.transform, "Bajar mesa y sillas");
            Undo.RecordObject(service.transform, "Bajar tazas y apoyo");
            Vector3 offset = Vector3.down * bottom;
            table.transform.position += offset;
            service.transform.position += offset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(table.transform);
            EditorSceneManager.MarkSceneDirty(table.scene);
            Debug.Log("ALTURA_JARDIN_OK: mesa, sillas y tazas bajadas " + bottom.ToString("F3") + " m.", table);
        }

        [MenuItem("IRV/Inspeccionar altura de mesa y sillas")]
        static void InspectHeight()
        {
            GameObject table = GameObject.Find("Mesa_Jardin_Ornamnetal");
            if (!table) { Debug.LogError("ALTURA_JARDIN: falta la mesa ornamental."); return; }
            float bottom = float.PositiveInfinity;
            foreach (Renderer r in table.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.min.y < bottom) bottom = r.bounds.min.y;
            Debug.Log("ALTURA_JARDIN: mesa y sillas, posicion " + table.transform.position + ", minimo Y=" + bottom.ToString("F3"), table);
            foreach (RaycastHit hit in Physics.RaycastAll(new Ray(table.transform.position + Vector3.up * 5f, Vector3.down), 20f))
                if (!hit.transform.IsChildOf(table.transform))
                    Debug.Log("ALTURA_JARDIN: suelo por rayo " + hit.collider.name + " Y=" + hit.point.y.ToString("F3"), hit.collider);
            GameObject garden = GameObject.Find("Jardin_Puzle3");
            if (garden)
                foreach (Renderer r in garden.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("Suelo"))
                        Debug.Log("ALTURA_JARDIN: " + r.name + " maxY=" + r.bounds.max.y.ToString("F3") + " activo=" + r.gameObject.activeInHierarchy, r);
        }

        static bool FindTable(out GameObject table, out Bounds top)
        {
            table = GameObject.Find("Mesa_Jardin_Ornamnetal");
            top = new Bounds();
            if (!table) return false;
            bool found = false;
            foreach (Renderer r in table.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.size.x > 0.7f && r.bounds.size.z > 0.7f && r.bounds.size.y < 0.10f
                    && (!found || r.bounds.max.y > top.max.y))
                {
                    top = r.bounds;
                    found = true;
                }
            return found;
        }

        [MenuItem("IRV/Inspeccionar tablero de jardin")]
        static void Inspect()
        {
            GameObject table;
            Bounds top;
            if (!FindTable(out table, out top)) { Debug.LogError("TE_JARDIN: no encuentro el tablero."); return; }
            Debug.Log("TE_JARDIN: centro " + top.center + ", tamaño " + top.size + ", superficie Y " + top.max.y.ToString("F3"), table);
            foreach (Renderer r in table.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.size.x > 0.7f && r.bounds.size.z > 0.7f)
                    Debug.Log("TE_JARDIN_MESH: " + r.name + " " + r.bounds.center + " " + r.bounds.size + " " + (r.sharedMaterial ? r.sharedMaterial.name : "sin material"), r);
        }

        [MenuItem("IRV/Integrar servicio de te en jardin")]
        static void Apply()
        {
            GameObject table;
            Bounds top;
            GameObject old = GameObject.Find("MesaTazas_Cajon");
            GameObject cupAsset = AssetDatabase.LoadAssetAtPath<GameObject>(cupPath);
            GameObject saucerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(saucerPath);
            Material ceramic = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!FindTable(out table, out top) || !old || !cupAsset || !saucerAsset || !ceramic || !lit)
            {
                Debug.LogError("TE_JARDIN: faltan mesa, modelos, material o shader. Sin cambios.");
                return;
            }
            if (GameObject.Find(groupName)) { Debug.LogWarning("TE_JARDIN: el servicio ya esta integrado."); return; }
            if (Mathf.Min(top.size.x, top.size.z) < 0.45f)
            {
                Debug.LogError("TE_JARDIN: el tablero detectado es demasiado pequeño. Sin cambios.");
                return;
            }
            string[] names = {"Taza_01_Colocada", "Taza_02_Colocada", "Taza_03_Colocada", "Taza_04_Fuera_de_sitio"};
            Transform[] sourceCups = new Transform[4];
            Transform[] sourceMarks = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                sourceCups[i] = old.transform.Find(names[i]);
                sourceMarks[i] = old.transform.Find("Marca_taza_" + (i + 1));
                if (!sourceCups[i] || !sourceMarks[i])
                {
                    Debug.LogError("TE_JARDIN: falta una taza o marca original. Sin cambios.");
                    return;
                }
            }
            Transform oldTarget = old.transform.Find("Lugar_correcto_taza_04");
            IRV.TazasCajon.TazasAbrenCajon controller = old.GetComponent<IRV.TazasCajon.TazasAbrenCajon>();
            if (!oldTarget || !controller || !sourceCups[3].GetComponent<IRV.TazasCajon.TazaAgarrableQuest>())
            {
                Debug.LogError("TE_JARDIN: faltan referencias de encaje. Sin cambios.");
                return;
            }

            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Integrar servicio de te en jardin");
            ConvertMaterial(ceramic, lit);
            GameObject group = new GameObject(groupName);
            Undo.RegisterCreatedObjectUndo(group, "Crear servicio de te");
            float surface = top.max.y;
            float radius = Mathf.Min(0.22f, Mathf.Min(top.size.x, top.size.z) * 0.23f);
            Vector3 center = new Vector3(top.center.x, 0f, top.center.z);
            Vector3[] spots = {
                center + new Vector3(-radius, 0, radius),
                center + new Vector3(radius, 0, radius),
                center + new Vector3(-radius, 0, -radius),
                center + new Vector3(radius, 0, -radius)
            };
            GameObject[] cups = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject mark = Object.Instantiate(sourceMarks[i].gameObject, group.transform);
                Undo.RegisterCreatedObjectUndo(mark, "Duplicar marca");
                mark.name = sourceMarks[i].name;
                mark.transform.localScale = Vector3.one;
                mark.transform.position = spots[i] + Vector3.up * (surface + 0.001f);
                HideGeometry(mark);
                AddVisual(saucerAsset, mark.transform, 0.14f, surface + 0.002f, true);

                GameObject cup = Object.Instantiate(sourceCups[i].gameObject, group.transform);
                Undo.RegisterCreatedObjectUndo(cup, "Duplicar taza");
                cup.name = names[i];
                Vector3 place = i == 3 ? center : spots[i];
                cup.transform.SetPositionAndRotation(place + Vector3.up * (surface + 0.045f), Quaternion.identity);
                HideGeometry(cup);
                AddVisual(cupAsset, cup.transform, 0.09f, surface, false);
                cups[i] = cup;
            }
            GameObject target = Object.Instantiate(oldTarget.gameObject, group.transform);
            Undo.RegisterCreatedObjectUndo(target, "Duplicar objetivo");
            target.name = oldTarget.name;
            target.transform.SetPositionAndRotation(spots[3] + Vector3.up * (surface + 0.045f), Quaternion.identity);

            GameObject support = new GameObject("Apoyo_invisible_tablero");
            Undo.RegisterCreatedObjectUndo(support, "Crear apoyo");
            support.transform.SetParent(group.transform);
            support.transform.position = new Vector3(top.center.x, surface - 0.015f, top.center.z);
            BoxCollider box = Undo.AddComponent<BoxCollider>(support);
            box.size = new Vector3(top.size.x * 0.92f, 0.03f, top.size.z * 0.92f);

            SerializedObject serialized = new SerializedObject(controller);
            serialized.FindProperty("tazaFaltante").objectReferenceValue = cups[3].transform;
            serialized.FindProperty("agarre").objectReferenceValue = cups[3].GetComponent<IRV.TazasCajon.TazaAgarrableQuest>();
            serialized.FindProperty("lugarCorrecto").objectReferenceValue = target.transform;
            serialized.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            foreach (Transform t in sourceCups) { Undo.RecordObject(t.gameObject, "Ocultar taza antigua"); t.gameObject.SetActive(false); }
            foreach (Transform t in sourceMarks) { Undo.RecordObject(t.gameObject, "Ocultar marca antigua"); t.gameObject.SetActive(false); }
            Undo.RecordObject(oldTarget.gameObject, "Ocultar objetivo antiguo");
            oldTarget.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(old.scene);
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(undo);
            Selection.activeGameObject = group;
            Debug.Log("TE_JARDIN: cuatro tazas y platillos colocados; controlador y cajon conservados. Tablero Y=" + surface.ToString("F3"), group);
        }

        static void ConvertMaterial(Material mat, Shader lit)
        {
            if (mat.shader == lit) return;
            Texture tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            Undo.RecordObject(mat, "Adaptar material de ceramica a URP");
            mat.shader = lit;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(mat);
        }

        static void HideGeometry(GameObject root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Undo.RecordObject(renderer, "Ocultar taza o marca original");
                renderer.enabled = false;
            }
        }

        static void AddVisual(GameObject prefab, Transform parent, float desiredSize, float baseY, bool diameter)
        {
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(visual, "Añadir ceramica");
            visual.name = diameter ? "Platillo_ceramico" : "Taza_ceramica";
            visual.transform.localPosition = Vector3.zero;
            Renderer renderer = visual.GetComponent<Renderer>();
            if (!renderer) { Debug.LogError("TE_JARDIN: falta Renderer en " + prefab.name); return; }
            Bounds b = renderer.bounds;
            float size = diameter ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
            if (size < 0.0001f) { Debug.LogError("TE_JARDIN: escala invalida en " + prefab.name); return; }
            visual.transform.localScale *= desiredSize / size;
            b = renderer.bounds;
            visual.transform.position += new Vector3(parent.position.x - b.center.x, baseY - b.min.y, parent.position.z - b.center.z);
        }
    }
}
