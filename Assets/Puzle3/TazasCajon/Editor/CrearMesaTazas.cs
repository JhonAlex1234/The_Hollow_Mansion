using System;
using System.IO;
using IRV.TazasCajon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Construye un prefab transferible y una escena de pruebas con el rig Quest existente.</summary>
public static class CrearMesaTazas
{
    private const string EscenaBase = "Assets/Scenes/MesaLibros_Prueba.unity";
    private const string EscenaDestino = "Assets/Scenes/MesaTazas_Prueba.unity";
    private const string PrefabDestino = "Assets/TazasCajon/Prefabs/MesaTazas_Cajon.prefab";
    private const string Materiales = "Assets/TazasCajon/Materiales/";
    private static double finPrueba;

    [MenuItem("IRV/Crear puzle de tazas y cajón")]
    public static void Crear()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de crear el puzle.");
        if (File.Exists(EscenaDestino) || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino))
            throw new InvalidOperationException("El puzle ya existe. Se conserva para no borrar tus cambios.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AsegurarCarpeta("Assets/TazasCajon", "Prefabs");
        AsegurarCarpeta("Assets/TazasCajon", "Materiales");

        Material madera = Material("Madera_oscura", new Color(0.29f, 0.15f, 0.09f), 0f);
        Material maderaClara = Material("Madera_cajon", new Color(0.47f, 0.28f, 0.15f), 0f);
        Material interior = Material("Interior_cajon", new Color(0.63f, 0.44f, 0.27f), 0f);
        Material porcelana = Material("Porcelana_blanca", new Color(0.88f, 0.85f, 0.75f), 0.05f);
        Material bronce = Material("Bronce", new Color(0.70f, 0.51f, 0.22f), 0.6f);

        Scene escena = EditorSceneManager.OpenScene(EscenaBase, OpenSceneMode.Single);
        foreach (GameObject raiz in escena.GetRootGameObjects())
            if (raiz.name == "Mesa_con_seis_libros") UnityEngine.Object.DestroyImmediate(raiz);

        GameObject mesa = new GameObject("MesaTazas_Cajon");
        Cubo("Tablero", mesa.transform, new Vector3(0f, 0.79f, 0f), new Vector3(1.5f, 0.08f, 0.90f), madera);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Cubo("Pata", mesa.transform, new Vector3(x * 0.68f, 0.38f, z * 0.38f),
                new Vector3(0.08f, 0.76f, 0.08f), madera);

        GameObject estructura = new GameObject("Estructura_bajo_tablero");
        estructura.transform.SetParent(mesa.transform, false);
        Cubo("Lateral_izquierdo", estructura.transform, new Vector3(-0.32f, 0.61f, -0.14f),
            new Vector3(0.035f, 0.28f, 0.53f), madera);
        Cubo("Lateral_derecho", estructura.transform, new Vector3(0.32f, 0.61f, -0.14f),
            new Vector3(0.035f, 0.28f, 0.53f), madera);
        Cubo("Trasera", estructura.transform, new Vector3(0f, 0.61f, 0.135f),
            new Vector3(0.64f, 0.27f, 0.035f), madera);

        GameObject cajon = new GameObject("Cajon_automatico");
        cajon.transform.SetParent(mesa.transform, false);
        cajon.transform.localPosition = new Vector3(0f, 0.60f, -0.13f);
        Cubo("Fondo", cajon.transform, new Vector3(0f, -0.10f, 0f),
            new Vector3(0.59f, 0.025f, 0.52f), interior);
        Cubo("Pared_izquierda", cajon.transform, new Vector3(-0.28f, -0.015f, 0f),
            new Vector3(0.025f, 0.17f, 0.52f), interior);
        Cubo("Pared_derecha", cajon.transform, new Vector3(0.28f, -0.015f, 0f),
            new Vector3(0.025f, 0.17f, 0.52f), interior);
        Cubo("Pared_trasera", cajon.transform, new Vector3(0f, -0.015f, 0.245f),
            new Vector3(0.59f, 0.17f, 0.025f), interior);
        Cubo("Frente", cajon.transform, new Vector3(0f, 0f, -0.27f),
            new Vector3(0.67f, 0.25f, 0.035f), maderaClara);
        Cubo("Tirador", cajon.transform, new Vector3(0f, 0f, -0.30f),
            new Vector3(0.16f, 0.035f, 0.035f), bronce);
        Transform contenido = new GameObject("Punto_Cabeza_Palo").transform;
        contenido.SetParent(cajon.transform, false);
        contenido.localPosition = new Vector3(0f, -0.055f, -0.02f);

        float[] posiciones = { -0.45f, -0.15f, 0.15f, 0.45f };
        Transform objetivo = null;
        for (int i = 0; i < posiciones.Length; i++)
        {
            Cilindro("Marca_taza_" + (i + 1), mesa.transform,
                new Vector3(posiciones[i], 0.834f, 0.10f), new Vector3(0.062f, 0.002f, 0.062f), bronce);
            if (i == 3)
            {
                objetivo = new GameObject("Lugar_correcto_taza_04").transform;
                objetivo.SetParent(mesa.transform, false);
                objetivo.localPosition = new Vector3(posiciones[i], 0.885f, 0.10f);
            }
        }

        for (int i = 0; i < 4; i++)
        {
            bool fuera = i == 3;
            GameObject taza = new GameObject("Taza_" + (i + 1).ToString("00") + (fuera ? "_Fuera_de_sitio" : "_Colocada"));
            taza.transform.SetParent(mesa.transform, false);
            taza.transform.localPosition = fuera
                ? new Vector3(0.45f, 0.885f, -0.25f)
                : new Vector3(posiciones[i], 0.885f, 0.10f);
            TazaVisual(taza.transform, porcelana);
            if (!fuera) continue;

            BoxCollider collider = taza.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.10f, 0.09f, 0.10f);
            Rigidbody cuerpo = taza.AddComponent<Rigidbody>();
            cuerpo.mass = 0.15f;
            cuerpo.useGravity = true;
            cuerpo.isKinematic = false;
            cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
            TazaAgarrableQuest agarre = taza.AddComponent<TazaAgarrableQuest>();
            TazasAbrenCajon puzle = mesa.AddComponent<TazasAbrenCajon>();
            SerializedObject datos = new SerializedObject(puzle);
            datos.FindProperty("tazaFaltante").objectReferenceValue = taza.transform;
            datos.FindProperty("agarre").objectReferenceValue = agarre;
            datos.FindProperty("lugarCorrecto").objectReferenceValue = objetivo;
            datos.FindProperty("cajon").objectReferenceValue = cajon.transform;
            datos.ApplyModifiedPropertiesWithoutUndo();
        }

        if (!PrefabUtility.SaveAsPrefabAsset(mesa, PrefabDestino))
            throw new InvalidOperationException("No se pudo guardar el prefab de la mesa.");
        UnityEngine.Object.DestroyImmediate(mesa);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino);
        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
        instancia.transform.position = new Vector3(0f, 0f, 1.25f);
        if (!EditorSceneManager.SaveScene(escena, EscenaDestino))
            throw new InvalidOperationException("No se pudo guardar la escena de prueba.");
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("TAZAS_CAJON_CREADO: cuatro tazas, una fuera de sitio; cajón cerrado y vacío.");
    }

    [MenuItem("IRV/Validar puzle de tazas y cajón")]
    public static void Validar()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino);
        if (!prefab) throw new InvalidOperationException("Falta el prefab de la mesa.");
        Transform[] tazas = Array.FindAll(prefab.GetComponentsInChildren<Transform>(true),
            t => t.name.StartsWith("Taza_"));
        if (tazas.Length != 4) throw new InvalidOperationException("Se esperaban cuatro tazas.");
        Transform fuera = prefab.transform.Find("Taza_04_Fuera_de_sitio");
        Transform cajon = prefab.transform.Find("Cajon_automatico");
        if (!fuera || !fuera.GetComponent<Rigidbody>() || !fuera.GetComponent<TazaAgarrableQuest>() ||
            !cajon || !cajon.Find("Punto_Cabeza_Palo") || !prefab.GetComponent<TazasAbrenCajon>())
            throw new InvalidOperationException("Faltan componentes esenciales del puzle.");
        Debug.Log("TAZAS_CAJON_VALIDACION_OK: cuatro tazas, agarre, cajón y punto para la cabeza.");
    }

    [MenuItem("IRV/Simplificar forma de las tazas")]
    public static void SimplificarTazas()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Sal de Play antes de modificar las tazas.");
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino))
            throw new InvalidOperationException("Falta el prefab de la mesa de tazas.");
        Material porcelana = AssetDatabase.LoadAssetAtPath<Material>(Materiales + "Porcelana_blanca.mat");
        if (!porcelana) throw new InvalidOperationException("Falta el material de porcelana.");

        GameObject contenido = PrefabUtility.LoadPrefabContents(PrefabDestino);
        try
        {
            int modificadas = 0;
            foreach (Transform taza in contenido.transform)
            {
                if (!taza.name.StartsWith("Taza_")) continue;
                for (int i = taza.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(taza.GetChild(i).gameObject);
                TazaVisual(taza, porcelana);
                modificadas++;
            }
            if (modificadas != 4) throw new InvalidOperationException("Se esperaban cuatro tazas.");
            if (!PrefabUtility.SaveAsPrefabAsset(contenido, PrefabDestino))
                throw new InvalidOperationException("No se pudo guardar la nueva forma de las tazas.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contenido);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("TAZAS_FORMA_SIMPLE_OK: cuatro cilindros con asa curva, sin varillas decorativas.");
    }

    [MenuItem("IRV/Probar apertura de tazas en Play")]
    public static void ProbarEnPlay()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Entra en Play en MesaTazas_Prueba para probar la apertura.");
        TazasAbrenCajon puzle = UnityEngine.Object.FindFirstObjectByType<TazasAbrenCajon>();
        if (!puzle) throw new InvalidOperationException("No se encontró el puzle de las tazas.");
        puzle.SendMessage("ResolverParaPrueba");
        // El cajon tarda lo mismo que el efecto de sonido, que puede superar dos segundos.
        finPrueba = EditorApplication.timeSinceStartup + 8.0;
        EditorApplication.update -= ComprobarEnPlay;
        EditorApplication.update += ComprobarEnPlay;
    }

    private static void ComprobarEnPlay()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= ComprobarEnPlay;
            return;
        }
        TazasAbrenCajon puzle = UnityEngine.Object.FindFirstObjectByType<TazasAbrenCajon>();
        if (puzle && puzle.Resuelto && puzle.Apertura >= 0.32f)
        {
            EditorApplication.update -= ComprobarEnPlay;
            Debug.Log("TAZAS_CAJON_PRUEBA_OK: taza encajada y cajón abierto.");
        }
        else if (EditorApplication.timeSinceStartup >= finPrueba)
        {
            EditorApplication.update -= ComprobarEnPlay;
            Debug.LogError("TAZAS_CAJON_PRUEBA_ERROR: la taza no abrió el cajón.");
        }
    }

    private static void TazaVisual(Transform padre, Material porcelana)
    {
        Cilindro("Cuerpo", padre, Vector3.zero, new Vector3(0.048f, 0.045f, 0.048f), porcelana);
        GameObject asa = new GameObject("Asa_curva");
        asa.transform.SetParent(padre, false);
        LineRenderer curva = asa.AddComponent<LineRenderer>();
        curva.sharedMaterial = porcelana;
        curva.useWorldSpace = false;
        curva.positionCount = 13;
        curva.startWidth = 0.011f;
        curva.endWidth = 0.011f;
        curva.numCornerVertices = 4;
        curva.numCapVertices = 4;
        curva.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        for (int i = 0; i < curva.positionCount; i++)
        {
            float angulo = Mathf.PI * i / (curva.positionCount - 1);
            curva.SetPosition(i, new Vector3(0.041f + 0.040f * Mathf.Sin(angulo),
                0.029f * Mathf.Cos(angulo), 0f));
        }
    }

    private static GameObject Cubo(string nombre, Transform padre, Vector3 posicion, Vector3 escala,
        Material material, bool colision = true)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        if (!colision) UnityEngine.Object.DestroyImmediate(objeto.GetComponent<Collider>());
        return objeto;
    }

    private static GameObject Cilindro(string nombre, Transform padre, Vector3 posicion, Vector3 escala,
        Material material)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(objeto.GetComponent<Collider>());
        return objeto;
    }

    private static Material Material(string nombre, Color color, float metalico)
    {
        string ruta = Materiales + nombre + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (!shader) throw new InvalidOperationException("Falta un shader Lit para la mesa de tazas.");
        material = new Material(shader) { name = nombre, color = color };
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metalico);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.35f);
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }

    private static void AsegurarCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre)) AssetDatabase.CreateFolder(padre, nombre);
    }
}
