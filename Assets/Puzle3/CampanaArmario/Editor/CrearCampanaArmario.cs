using System;
using System.IO;
using IRV.CampanaArmario;
using MiniGolf;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Construye la campana, el badajo y el armario como un prefab independiente.</summary>
public static class CrearCampanaArmario
{
    private const string EscenaBase = "Assets/Scenes/MesaTazas_Prueba.unity";
    private const string EscenaDestino = "Assets/Scenes/CampanaArmario_Prueba.unity";
    private const string PrefabDestino = "Assets/CampanaArmario/Prefabs/CampanaArmario.prefab";
    private const string EscenaMinigolf = "Assets/Scenes/MiniGolfHole01_Ensamblable.unity";
    private const string EscenaIntegrada = "Assets/Scenes/CampanaArmario_ConMinigolf.unity";
    private const string CarpetaMateriales = "Assets/CampanaArmario/Materiales/";
    private static double limitePrueba;

    [MenuItem("IRV/Crear campana y armario")]
    public static void Crear()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de crear el puzle.");
        if (File.Exists(EscenaDestino) || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino))
            throw new InvalidOperationException("La escena o el prefab ya existe; se conserva para no borrar tus cambios.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AsegurarCarpeta("Assets/CampanaArmario", "Prefabs");
        AsegurarCarpeta("Assets/CampanaArmario", "Materiales");
        Material madera = CrearMaterial("Madera_armario", new Color(0.28f, 0.13f, 0.065f), 0f);
        Material interior = CrearMaterial("Interior_armario", new Color(0.49f, 0.30f, 0.16f), 0f);
        Material bronce = CrearMaterial("Bronce_campana", new Color(0.77f, 0.52f, 0.13f), 0.7f);
        Material oscuro = CrearMaterial("Metal_oscuro", new Color(0.14f, 0.13f, 0.12f), 0.6f);

        Scene escena = EditorSceneManager.OpenScene(EscenaBase, OpenSceneMode.Single);
        foreach (GameObject raiz in escena.GetRootGameObjects())
            if (raiz.name == "MesaTazas_Cajon") UnityEngine.Object.DestroyImmediate(raiz);

        GameObject conjunto = new GameObject("Campana_y_Armario");
        ConstruirArmario(conjunto.transform, madera, interior, bronce, out Transform puerta, out Transform puntoVarilla);
        ConstruirCampana(conjunto.transform, madera, bronce, out Transform centroCampana);
        ConstruirBadajo(conjunto.transform, madera, bronce, oscuro, out Transform puntaBadajo,
            out BadajoAgarrableQuest agarre);

        CampanaAbreArmario puzle = conjunto.AddComponent<CampanaAbreArmario>();
        SerializedObject datos = new SerializedObject(puzle);
        datos.FindProperty("centroCampana").objectReferenceValue = centroCampana;
        datos.FindProperty("puntaBadajo").objectReferenceValue = puntaBadajo;
        datos.FindProperty("agarreBadajo").objectReferenceValue = agarre;
        datos.FindProperty("puerta").objectReferenceValue = puerta;
        datos.ApplyModifiedPropertiesWithoutUndo();

        if (!PrefabUtility.SaveAsPrefabAsset(conjunto, PrefabDestino))
            throw new InvalidOperationException("No se pudo guardar el prefab de la campana y el armario.");
        UnityEngine.Object.DestroyImmediate(conjunto);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino);
        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
        instancia.transform.position = new Vector3(0f, 0f, 1.35f);
        if (!EditorSceneManager.SaveScene(escena, EscenaDestino))
            throw new InvalidOperationException("No se pudo guardar la escena de prueba.");
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("CAMPANA_ARMARIO_CREADO: badajo agarrable, campana y armario con punto para la varilla existente.");
    }

    private static void ConstruirArmario(Transform raiz, Material madera, Material interior, Material bronce,
        out Transform puerta, out Transform puntoVarilla)
    {
        Transform armario = new GameObject("Armario_con_compartimento").transform;
        armario.SetParent(raiz, false);
        Cubo("Base", armario, new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.10f, 0.62f), madera);
        Cubo("Lateral_izquierdo", armario, new Vector3(-0.48f, 0.84f, 0f), new Vector3(0.045f, 1.57f, 0.62f), madera);
        Cubo("Lateral_derecho", armario, new Vector3(0.48f, 0.84f, 0f), new Vector3(0.045f, 1.57f, 0.62f), madera);
        Cubo("Trasera", armario, new Vector3(0f, 0.84f, 0.30f), new Vector3(0.98f, 1.57f, 0.035f), madera);
        Cubo("Tapa", armario, new Vector3(0f, 1.65f, 0f), new Vector3(1.05f, 0.08f, 0.67f), madera);
        Cubo("Zocalo", armario, new Vector3(0f, 0.25f, -0.29f), new Vector3(0.96f, 0.30f, 0.035f), madera);
        Cubo("Suelo_del_compartimento", armario, new Vector3(0f, 0.43f, 0f),
            new Vector3(0.91f, 0.035f, 0.55f), interior);
        puerta = new GameObject("Bisagra_Puerta").transform;
        puerta.SetParent(armario, false);
        puerta.localPosition = new Vector3(-0.455f, 1.03f, -0.315f);
        Cubo("Puerta", puerta, new Vector3(0.455f, 0f, 0f), new Vector3(0.91f, 1.16f, 0.04f), madera);
        Cubo("Marco_ornamental", puerta, new Vector3(0.455f, 0f, -0.026f),
            new Vector3(0.78f, 1.02f, 0.012f), interior, false);
        Cubo("Tirador", puerta, new Vector3(0.81f, 0f, -0.058f),
            new Vector3(0.055f, 0.17f, 0.035f), bronce, false);
        puntoVarilla = new GameObject("Punto_Varilla_Palo").transform;
        puntoVarilla.SetParent(armario, false);
        puntoVarilla.localPosition = new Vector3(0f, 1.34f, 0.04f);
    }

    private static void ConstruirCampana(Transform raiz, Material madera, Material bronce, out Transform centro)
    {
        Transform soporte = new GameObject("Campana_sin_badajo").transform;
        soporte.SetParent(raiz, false);
        soporte.localPosition = new Vector3(-0.76f, 0f, -0.53f);
        Cilindro("Pedestal", soporte, new Vector3(0f, 0.47f, 0f), new Vector3(0.14f, 0.46f, 0.14f), madera);
        Cilindro("Columna", soporte, new Vector3(0f, 1.04f, 0f), new Vector3(0.025f, 0.12f, 0.025f), bronce);
        Esfera("Cupula", soporte, new Vector3(0f, 1.27f, 0f), new Vector3(0.28f, 0.19f, 0.28f), bronce);
        Cilindro("Boca", soporte, new Vector3(0f, 1.16f, 0f), new Vector3(0.18f, 0.018f, 0.18f), bronce);
        centro = new GameObject("Centro_de_toque").transform;
        centro.SetParent(soporte, false);
        centro.localPosition = new Vector3(0f, 1.18f, -0.05f);
        AudioSource audio = centro.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 0.4f;
        audio.maxDistance = 5f;
    }

    private static void ConstruirBadajo(Transform raiz, Material madera, Material bronce, Material oscuro,
        out Transform punta, out BadajoAgarrableQuest agarre)
    {
        Transform soporte = new GameObject("Soporte_del_badajo").transform;
        soporte.SetParent(raiz, false);
        soporte.localPosition = new Vector3(0.32f, 0f, -0.90f);
        GameObject pedestal = Cilindro("Pedestal", soporte, new Vector3(0f, 0.48f, 0f),
            new Vector3(0.14f, 0.47f, 0.14f), madera);
        pedestal.AddComponent<BoxCollider>().size = new Vector3(2f, 2f, 2f);
        GameObject badajo = new GameObject("Badajo_suelto");
        badajo.transform.SetParent(raiz, false);
        badajo.transform.localPosition = new Vector3(0.32f, 1.07f, -0.90f);
        Cilindro("Mango", badajo.transform, new Vector3(0f, 0.02f, 0f),
            new Vector3(0.018f, 0.13f, 0.018f), oscuro);
        Esfera("Cabeza_metalica", badajo.transform, new Vector3(0f, -0.13f, 0f),
            new Vector3(0.055f, 0.055f, 0.055f), bronce);
        CapsuleCollider superficie = badajo.AddComponent<CapsuleCollider>();
        superficie.radius = 0.048f;
        superficie.height = 0.32f;
        Rigidbody cuerpo = badajo.AddComponent<Rigidbody>();
        cuerpo.mass = 0.28f;
        cuerpo.useGravity = false;
        cuerpo.isKinematic = true;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        agarre = badajo.AddComponent<BadajoAgarrableQuest>();
        punta = new GameObject("Punta_de_golpe").transform;
        punta.SetParent(badajo.transform, false);
        punta.localPosition = new Vector3(0f, -0.13f, 0f);
    }

    [MenuItem("IRV/Validar campana y armario")]
    public static void Validar()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino);
        if (!prefab) throw new InvalidOperationException("Falta el prefab de la campana y el armario.");
        Transform armario = prefab.transform.Find("Armario_con_compartimento");
        Transform badajo = prefab.transform.Find("Badajo_suelto");
        Transform campana = prefab.transform.Find("Campana_sin_badajo");
        Transform soporteBadajo = prefab.transform.Find("Soporte_del_badajo/Pedestal");
        if (!armario || !armario.Find("Bisagra_Puerta") || !armario.Find("Punto_Varilla_Palo") ||
            !badajo || !badajo.GetComponent<Rigidbody>() || !badajo.GetComponent<BadajoAgarrableQuest>() ||
            !campana || !soporteBadajo || !soporteBadajo.GetComponent<BoxCollider>() ||
            !prefab.GetComponent<CampanaAbreArmario>())
            throw new InvalidOperationException("Faltan piezas o componentes esenciales de la campana.");
        Rigidbody cuerpo = badajo.GetComponent<Rigidbody>();
        if (!cuerpo.isKinematic || cuerpo.useGravity)
            throw new InvalidOperationException("El badajo debe permanecer sobre el soporte al iniciar Play.");
        if (!armario.Find("Bisagra_Puerta/Puerta").GetComponent<BoxCollider>())
            throw new InvalidOperationException("La puerta necesita un Box Collider para retener la varilla.");
        Debug.Log("CAMPANA_ARMARIO_VALIDACION_OK: badajo, campana, puerta y punto de varilla presentes.");
    }

    [MenuItem("IRV/Colocar badajo delante del armario")]
    public static void ColocarBadajoDelante()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de mover el badajo.");
        GameObject contenido = PrefabUtility.LoadPrefabContents(PrefabDestino);
        try
        {
            Transform soporte = contenido.transform.Find("Soporte_del_badajo");
            Transform badajo = contenido.transform.Find("Badajo_suelto");
            if (!soporte || !badajo) throw new InvalidOperationException("No se encontró el badajo o su soporte.");
            soporte.localPosition = new Vector3(0.32f, 0f, -0.90f);
            badajo.localPosition = new Vector3(0.32f, 1.07f, -0.90f);
            if (!PrefabUtility.SaveAsPrefabAsset(contenido, PrefabDestino))
                throw new InvalidOperationException("No se pudo guardar la nueva posición del badajo.");
        }
        finally { PrefabUtility.UnloadPrefabContents(contenido); }
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("CAMPANA_BADAJO_DELANTE_OK: badajo y soporte colocados ante el armario.");
    }

    [MenuItem("IRV/Reparar soporte del badajo")]
    public static void RepararSoporteBadajo()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de reparar el soporte.");
        GameObject contenido = PrefabUtility.LoadPrefabContents(PrefabDestino);
        try
        {
            Transform pedestal = contenido.transform.Find("Soporte_del_badajo/Pedestal");
            Transform badajo = contenido.transform.Find("Badajo_suelto");
            if (!pedestal || !badajo) throw new InvalidOperationException("Falta el soporte o el badajo.");
            BoxCollider baseFisica = pedestal.GetComponent<BoxCollider>();
            if (!baseFisica) baseFisica = pedestal.gameObject.AddComponent<BoxCollider>();
            baseFisica.size = new Vector3(2f, 2f, 2f);
            Rigidbody cuerpo = badajo.GetComponent<Rigidbody>();
            if (!cuerpo) throw new InvalidOperationException("El badajo no tiene Rigidbody.");
            cuerpo.useGravity = false;
            cuerpo.isKinematic = true;
            if (!PrefabUtility.SaveAsPrefabAsset(contenido, PrefabDestino))
                throw new InvalidOperationException("No se pudo guardar el soporte reparado.");
        }
        finally { PrefabUtility.UnloadPrefabContents(contenido); }
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("CAMPANA_SOPORTE_REPARADO_OK: el badajo inicia estable sobre el soporte y cae al soltarlo.");
    }

    [MenuItem("IRV/Completar campana y escena con minigolf")]
    public static void CompletarIntegracion()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de preparar la integración.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino);
        if (!prefab) throw new InvalidOperationException("Crea primero la campana y el armario.");
        GameObject contenido = PrefabUtility.LoadPrefabContents(PrefabDestino);
        try
        {
            Transform panel = contenido.transform.Find("Armario_con_compartimento/Bisagra_Puerta/Puerta");
            if (!panel) throw new InvalidOperationException("No se encontró la puerta del armario.");
            if (!panel.GetComponent<BoxCollider>()) panel.gameObject.AddComponent<BoxCollider>();
            if (!PrefabUtility.SaveAsPrefabAsset(contenido, PrefabDestino))
                throw new InvalidOperationException("No se pudo guardar el collider de la puerta.");
        }
        finally { PrefabUtility.UnloadPrefabContents(contenido); }
        if (File.Exists(EscenaIntegrada))
        {
            Validar();
            Debug.Log("CAMPANA_MINIGOLF_EXISTE: se conserva la escena integrada anterior.");
            return;
        }

        Scene escena = EditorSceneManager.OpenScene(EscenaMinigolf, OpenSceneMode.Single);
        GameObject conjunto = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDestino), escena);
        conjunto.transform.position = new Vector3(-2f, 0f, 0.6f);
        Transform punto = conjunto.transform.Find("Armario_con_compartimento/Punto_Varilla_Palo");
        PutterAssemblyBootstrap ensamblaje = UnityEngine.Object.FindFirstObjectByType<PutterAssemblyBootstrap>();
        if (!ensamblaje || !punto)
            throw new InvalidOperationException("No se encontró el ensamblaje del palo o el punto de varilla.");
        ensamblaje.shaftSpawn = punto;
        EditorUtility.SetDirty(ensamblaje);
        if (!EditorSceneManager.SaveScene(escena, EscenaIntegrada))
            throw new InvalidOperationException("No se pudo guardar la escena integrada.");
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("CAMPANA_MINIGOLF_INTEGRADO: la varilla original aparece dentro del armario en Play.");
    }

    [MenuItem("IRV/Validar varilla en armario durante Play")]
    public static void ValidarVarillaEnPlay()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Entra en Play en la escena integrada.");
        PutterAssemblyBootstrap ensamblaje = UnityEngine.Object.FindFirstObjectByType<PutterAssemblyBootstrap>();
        if (!ensamblaje || !ensamblaje.shaftSpawn)
            throw new InvalidOperationException("Falta el enlace Shaft Spawn al armario.");
        Transform varilla = ensamblaje.transform.Find("Varilla_y_grip");
        Debug.Log("CAMPANA_VARILLA_DIAGNOSTICO: existe=" + (varilla != null) +
            ", cuerpo=" + (varilla && varilla.GetComponent<Rigidbody>()) +
            ", posición=" + (varilla ? varilla.position.ToString("F2") : "sin varilla") +
            ", punto=" + ensamblaje.shaftSpawn.position.ToString("F2") +
            ", distancia=" + (varilla ? Vector3.Distance(varilla.position, ensamblaje.shaftSpawn.position).ToString("F2") : "n/a"));
        if (!varilla || !varilla.GetComponent<Rigidbody>() ||
            Vector3.Distance(varilla.position, ensamblaje.shaftSpawn.position) > 0.7f)
            throw new InvalidOperationException("La varilla no apareció dentro del armario.");
        Debug.Log("CAMPANA_VARILLA_PRUEBA_OK: la varilla física original está en el compartimento.");
    }

    [MenuItem("IRV/Probar apertura de campana en Play")]
    public static void ProbarEnPlay()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Entra en Play para probar la campana.");
        CampanaAbreArmario puzle = UnityEngine.Object.FindFirstObjectByType<CampanaAbreArmario>();
        if (!puzle) throw new InvalidOperationException("No se encontró el puzle de la campana.");
        puzle.SendMessage("ResolverParaPrueba");
        limitePrueba = EditorApplication.timeSinceStartup + 2.5;
        EditorApplication.update -= ComprobarPrueba;
        EditorApplication.update += ComprobarPrueba;
    }

    private static void ComprobarPrueba()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= ComprobarPrueba;
            return;
        }
        CampanaAbreArmario puzle = UnityEngine.Object.FindFirstObjectByType<CampanaAbreArmario>();
        if (puzle && puzle.Resuelto && puzle.AnguloActual >= 100f)
        {
            EditorApplication.update -= ComprobarPrueba;
            Debug.Log("CAMPANA_ARMARIO_PRUEBA_OK: toque y apertura de la puerta comprobados.");
        }
        else if (EditorApplication.timeSinceStartup >= limitePrueba)
        {
            EditorApplication.update -= ComprobarPrueba;
            Debug.LogError("CAMPANA_ARMARIO_PRUEBA_ERROR: la puerta no se abrió.");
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

    private static GameObject Cilindro(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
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

    private static GameObject Esfera(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(objeto.GetComponent<Collider>());
        return objeto;
    }

    private static Material CrearMaterial(string nombre, Color color, float metalico)
    {
        string ruta = CarpetaMateriales + nombre + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (!shader) throw new InvalidOperationException("Falta un shader Lit para la campana.");
        material = new Material(shader) { name = nombre, color = color };
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metalico);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.38f);
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }

    private static void AsegurarCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre)) AssetDatabase.CreateFolder(padre, nombre);
    }
}
