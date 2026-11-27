using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IRV.Fuente;
using MiniGolf;
using Oculus.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Construye un prototipo autónomo sin modificar las escenas existentes.</summary>
public static class CrearFuenteOrnamental
{
    private const string EscenaBase = "Assets/Scenes/SampleScene.unity";
    private const string EscenaPlantillas = "Assets/Scenes/PruebasInteracciones.unity";
    private const string EscenaPrueba = "Assets/Scenes/FuenteOrnamental_Prueba.unity";
    private const string EscenaIntegracion = "Assets/Scenes/FuenteMinigolf_Integracion.unity";
    private const string Prefab = "Assets/FuenteOrnamental/Prefabs/FuenteOrnamental.prefab";
    private const string Materiales = "Assets/FuenteOrnamental/Materiales/";
    private const string Mallas = "Assets/FuenteOrnamental/Mallas/";
    private const string MallaPila = Mallas + "Pila_cilindrica.asset";
    private static double finPrueba;

    [MenuItem("IRV/Probar vaciado de fuente")]
    public static void ProbarVaciadoEnPlay()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("Entra en Play en FuenteOrnamental_Prueba antes de probar el vaciado.");
            return;
        }
        FuenteOrnamentalControl control = UnityEngine.Object.FindFirstObjectByType<FuenteOrnamentalControl>();
        if (!control) throw new InvalidOperationException("No se encuentra el control de la fuente.");
        control.AbrirGrifoParaPrueba();
        finPrueba = EditorApplication.timeSinceStartup + 4.5;
        EditorApplication.update -= ComprobarVaciado;
        EditorApplication.update += ComprobarVaciado;
        Debug.Log("FUENTE_PRUEBA_INICIADA: esperando al vaciado y a la aparición de la bola.");
    }

    private static void ComprobarVaciado()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= ComprobarVaciado;
            return;
        }
        if (EditorApplication.timeSinceStartup < finPrueba) return;
        FuenteOrnamentalControl control = UnityEngine.Object.FindFirstObjectByType<FuenteOrnamentalControl>();
        Transform agua = control ? control.transform.Find("Agua que se vacía") : null;
        Transform bola = control && control.BolaEnUso ? control.BolaEnUso.transform : null;
        Vector3 puntoBola = control ? control.transform.TransformPoint(
            new SerializedObject(control).FindProperty("posicionBolaLocal").vector3Value) : Vector3.zero;
        Vector3 desplazamiento = bola ? bola.position - puntoBola : Vector3.zero;
        float alturaSobreFondo = bola ? Vector3.Dot(desplazamiento, control.transform.up) : -1f;
        float distanciaHorizontal = bola ? Vector3.ProjectOnPlane(desplazamiento, control.transform.up).magnitude : float.PositiveInfinity;
        MeshRenderer aspectoBola = bola ? bola.GetComponentInChildren<MeshRenderer>() : null;
        float diametroVisible = aspectoBola ? aspectoBola.bounds.size.magnitude : 0f;
        bool tapadaDesdeArriba = false;
        Transform modelo = control ? control.transform.Find("fountain_4_light") : null;
        if (bola && modelo)
        {
            float alturaSuperiorBola = bola.position.y + 0.03f;
            foreach (RaycastHit impacto in Physics.RaycastAll(bola.position + Vector3.up * 3f, Vector3.down, 3f))
            {
                if (impacto.collider.transform.IsChildOf(modelo) && impacto.point.y > alturaSuperiorBola)
                {
                    tapadaDesdeArriba = true;
                    break;
                }
            }
        }
        if (control && control.Vaciada && agua && !agua.gameObject.activeSelf &&
            bola && bola.gameObject.activeSelf && alturaSobreFondo >= 0.01f &&
            distanciaHorizontal < 0.10f && !tapadaDesdeArriba &&
            aspectoBola && aspectoBola.enabled && diametroVisible > 0.06f &&
            !control.transform.Find("Bola_de_golf_oculta").gameObject.activeSelf ==
            (bola.GetComponent<GolfBall>() != null))
        {
            EditorApplication.update -= ComprobarVaciado;
            Debug.Log("FUENTE_PRUEBA_OK: agua vacía y bola en el fondo de la pica. Bola del minigolf: " +
                (bola.GetComponent<GolfBall>() != null));
        }
        else
        {
            EditorApplication.update -= ComprobarVaciado;
            Debug.LogError("FUENTE_PRUEBA_ERROR: bola fuera del fondo visible. Altura=" +
                alturaSobreFondo.ToString("F3") + ", distancia=" + distanciaHorizontal.ToString("F3") +
                ", tapada=" + tapadaDesdeArriba + ", diametroVisible=" + diametroVisible.ToString("F3"));
        }
    }

    [MenuItem("IRV/Vincular fuente con bola del minigolf")]
    public static void VincularFuenteConMinigolf()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Sal de Play antes de vincular la bola.");
        Scene escena = SceneManager.GetActiveScene();
        FuenteOrnamentalControl[] fuentes = UnityEngine.Object.FindObjectsByType<FuenteOrnamentalControl>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(x => x.gameObject.scene == escena).ToArray();
        GolfBall[] bolas = UnityEngine.Object.FindObjectsByType<GolfBall>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(x => x.gameObject.scene == escena).ToArray();
        if (fuentes.Length != 1 || bolas.Length != 1)
            throw new InvalidOperationException("La escena debe tener exactamente una fuente y un hoyo con su GolfBall. " +
                "Encontrados: " + fuentes.Length + " fuentes, " + bolas.Length + " bolas.");
        GolfPutter palo = UnityEngine.Object.FindObjectsByType<GolfPutter>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(x => x.gameObject.scene == escena && x.ball == bolas[0]);
        if (!palo || !bolas[0].tee || !bolas[0].scoreboard)
            throw new InvalidOperationException("La GolfBall no está conectada al palo, salida y marcador del hoyo.");
        if (!fuentes[0].transform.Find("Bola_de_golf_oculta"))
            throw new InvalidOperationException("Falta la posición de referencia de la bola en la pica.");
        Undo.RecordObject(fuentes[0], "Vincular bola del minigolf a la fuente");
        var datos = new SerializedObject(fuentes[0]);
        datos.FindProperty("bolaDelMinigolf").objectReferenceValue = bolas[0];
        datos.ApplyModifiedProperties();
        PrefabUtility.RecordPrefabInstancePropertyModifications(fuentes[0]);
        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("FUENTE_MINIGOLF_VINCULADOS: la fuente revelará la misma GolfBall del hoyo. " +
            "Guarda la escena con Ctrl+S.", fuentes[0]);
    }

    [MenuItem("IRV/Validar vínculo fuente y minigolf")]
    public static void ValidarVinculoFuenteMinigolf()
    {
        Scene escena = SceneManager.GetActiveScene();
        FuenteOrnamentalControl fuente = UnityEngine.Object.FindObjectsByType<FuenteOrnamentalControl>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .SingleOrDefault(x => x.gameObject.scene == escena);
        if (!fuente) throw new InvalidOperationException("Se esperaba una sola fuente en la escena.");
        var datos = new SerializedObject(fuente);
        GolfBall bola = datos.FindProperty("bolaDelMinigolf").objectReferenceValue as GolfBall;
        GolfPutter palo = UnityEngine.Object.FindObjectsByType<GolfPutter>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(x => x.gameObject.scene == escena && x.ball == bola);
        if (!bola || !palo || !bola.tee || !bola.scoreboard ||
            bola.gameObject.scene != escena || !fuente.transform.Find("Bola_de_golf_oculta"))
            throw new InvalidOperationException("La fuente y el minigolf no comparten la misma GolfBall.");
        Debug.Log("FUENTE_MINIGOLF_VALIDACION_OK: una sola GolfBall conectada a fuente, palo, marcador y salida.");
    }

    [MenuItem("IRV/Crear ejemplo fuente y minigolf")]
    public static void CrearEjemploFuenteMinigolf()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Sal de Play antes de crear la escena de ejemplo.");
        if (File.Exists(EscenaIntegracion))
            throw new InvalidOperationException("La escena de ejemplo ya existe y se conserva.");
        GameObject hoyoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/MiniGolf/Prefabs/MiniGolfHole01_Ensamblable.prefab");
        if (!hoyoPrefab) throw new InvalidOperationException("Falta el prefab ensamblable del minigolf.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene escena = EditorSceneManager.OpenScene(EscenaPrueba, OpenSceneMode.Single);
        GameObject hoyo = PrefabUtility.InstantiatePrefab(hoyoPrefab, escena) as GameObject;
        if (!hoyo) throw new InvalidOperationException("No se pudo añadir el hoyo.");
        hoyo.transform.position = new Vector3(3.5f, 0f, 0f);
        EditorSceneManager.SaveScene(escena, EscenaIntegracion);
        VincularFuenteConMinigolf();
        EditorSceneManager.SaveScene(escena);
        ValidarVinculoFuenteMinigolf();
        Debug.Log("FUENTE_MINIGOLF_EJEMPLO_LISTO: " + EscenaIntegracion);
    }

    [MenuItem("IRV/Crear fuente ornamental de prueba")]
    public static void Crear()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Sal de Play antes de crear la fuente.");
        if (File.Exists(EscenaPrueba) || AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))
            throw new InvalidOperationException("La fuente ya existe. Se conserva el trabajo realizado.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AsegurarCarpeta("Assets", "FuenteOrnamental");
        AsegurarCarpeta("Assets/FuenteOrnamental", "Materiales");
        AsegurarCarpeta("Assets/FuenteOrnamental", "Prefabs");

        Scene escena = EditorSceneManager.OpenScene(EscenaBase, OpenSceneMode.Single);
        GameObject cuboPlantilla = BuscarAgarrable(escena, "Cube");
        if (!cuboPlantilla)
            throw new InvalidOperationException("Falta el cubo agarrable de SampleScene.");

        Scene escenaPuzles = EditorSceneManager.OpenScene(EscenaPlantillas, OpenSceneMode.Additive);
        GameObject ejePlantilla = Buscar(escenaPuzles, "Eje_Horas");
        if (!ejePlantilla || !ejePlantilla.GetComponent<OneGrabRotateTransformer>())
            throw new InvalidOperationException("Falta Eje_Horas con el giro ya probado.");
        EditorSceneManager.SetActiveScene(escena);

        Material piedra = CrearMaterial("Piedra_caliza", new Color(0.57f, 0.54f, 0.48f), 0.2f);
        Material piedraClara = CrearMaterial("Piedra_borde", new Color(0.72f, 0.68f, 0.58f), 0.28f);
        Material aguaMaterial = CrearMaterial("Agua_azul", new Color(0.10f, 0.42f, 0.54f), 0.78f);
        Material laton = CrearMaterial("Laton_grifo", new Color(0.68f, 0.43f, 0.14f), 0.72f);
        Material blanco = CrearMaterial("Bola_blanca", new Color(0.96f, 0.95f, 0.87f), 0.45f);

        var fuente = new GameObject("FuenteOrnamental");
        fuente.transform.position = new Vector3(0f, 0f, 1.1f);
        SceneManager.MoveGameObjectToScene(fuente, escena);

        Cilindro("Zócalo", fuente.transform, new Vector3(0f, 0.10f, 0f),
            new Vector3(0.8f, 0.10f, 0.8f), piedra);
        Cilindro("Pedestal", fuente.transform, new Vector3(0f, 0.36f, 0f),
            new Vector3(0.35f, 0.17f, 0.35f), piedraClara);
        Cilindro("Fondo sólido de la pila", fuente.transform, new Vector3(0f, 0.59f, 0f),
            new Vector3(1.18f, 0.065f, 1.18f), piedra);

        for (int i = 0; i < 16; i++)
        {
            float grados = i * 360f / 16f;
            float radianes = grados * Mathf.Deg2Rad;
            Vector3 direccion = new Vector3(Mathf.Sin(radianes), 0f, Mathf.Cos(radianes));
            Caja("Pared de piedra " + (i + 1), fuente.transform,
                direccion * 0.54f + Vector3.up * 0.80f,
                new Vector3(0.24f, 0.32f, 0.085f), piedra, grados);
            Caja("Borde decorativo " + (i + 1), fuente.transform,
                direccion * 0.56f + Vector3.up * 0.97f,
                new Vector3(0.25f, 0.065f, 0.12f), piedraClara, grados);
        }

        GameObject agua = Cilindro("Agua que se vacía", fuente.transform,
            new Vector3(0f, 0.765f, 0f), new Vector3(1.0f, 0.10f, 1.0f), aguaMaterial);
        UnityEngine.Object.DestroyImmediate(agua.GetComponent<Collider>());

        // Tubería ornamental sobre el borde. El flujo se representa con el vaciado del depósito.
        Cilindro("Columna del caño", fuente.transform, new Vector3(0f, 1.12f, 0.43f),
            new Vector3(0.10f, 0.23f, 0.10f), laton);
        GameObject brazo = Cilindro("Brazo del caño", fuente.transform,
            new Vector3(0f, 1.35f, 0.22f), new Vector3(0.075f, 0.24f, 0.075f), laton);
        brazo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Cilindro("Boquilla", fuente.transform, new Vector3(0f, 1.28f, 0f),
            new Vector3(0.09f, 0.065f, 0.09f), laton);
        Caja("Placa del grifo", fuente.transform, new Vector3(0f, 1.10f, -0.585f),
            new Vector3(0.27f, 0.27f, 0.045f), laton);

        GameObject grifo = UnityEngine.Object.Instantiate(ejePlantilla);
        grifo.name = "Grifo_giratorio";
        SceneManager.MoveGameObjectToScene(grifo, escena);
        grifo.transform.SetParent(fuente.transform, false);
        grifo.transform.localPosition = new Vector3(0f, 1.10f, -0.65f);
        grifo.transform.localRotation = Quaternion.identity;
        grifo.transform.localScale = Vector3.one;
        Transform forma = grifo.transform.Find("Forma_Horas");
        if (!forma || !forma.GetComponent<BoxCollider>())
            throw new InvalidOperationException("La plantilla de giro perdió su zona de agarre.");
        forma.name = "Zona_de_agarre_del_grifo";
        forma.localPosition = Vector3.zero;
        forma.localRotation = Quaternion.identity;
        forma.localScale = new Vector3(0.28f, 0.28f, 0.08f);
        UnityEngine.Object.DestroyImmediate(forma.GetComponent<Renderer>());
        UnityEngine.Object.DestroyImmediate(forma.GetComponent<MeshFilter>());
        var rotador = grifo.GetComponent<OneGrabRotateTransformer>();
        rotador.Constraints.MinAngle.Constrain = true;
        rotador.Constraints.MinAngle.Value = -95f;
        rotador.Constraints.MaxAngle.Constrain = true;
        rotador.Constraints.MaxAngle.Value = 95f;
        grifo.GetComponent<Grabbable>().InjectOptionalThrowWhenUnselected(false);
        Cilindro("Centro del mando", grifo.transform, new Vector3(0f, 0f, -0.055f),
            new Vector3(0.115f, 0.035f, 0.115f), laton)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CajaVisual("Maneta horizontal", grifo.transform, new Vector3(0f, 0f, -0.06f),
            new Vector3(0.31f, 0.055f, 0.055f), laton);
        CajaVisual("Maneta vertical", grifo.transform, new Vector3(0f, 0f, -0.06f),
            new Vector3(0.055f, 0.31f, 0.055f), laton);

        GameObject bola = UnityEngine.Object.Instantiate(cuboPlantilla);
        bola.name = "Bola_de_golf_oculta";
        SceneManager.MoveGameObjectToScene(bola, escena);
        bola.transform.SetParent(fuente.transform, false);
        bola.transform.localPosition = new Vector3(0f, 0.70f, 0f);
        bola.transform.localRotation = Quaternion.identity;
        bola.transform.localScale = Vector3.one * 0.075f;
        foreach (Renderer renderer in bola.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;
        var cuboCollider = bola.GetComponent<BoxCollider>();
        if (cuboCollider) cuboCollider.isTrigger = true;
        var esferaCollider = bola.AddComponent<SphereCollider>();
        esferaCollider.radius = 0.48f;
        var cuerpoBola = bola.GetComponent<Rigidbody>();
        cuerpoBola.mass = 0.046f;
        cuerpoBola.useGravity = true;
        cuerpoBola.isKinematic = false;
        cuerpoBola.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var agarrableBola = bola.GetComponent<Grabbable>();
        agarrableBola.InjectOptionalThrowWhenUnselected(false);
        agarrableBola.MaxGrabPoints = 1;
        GameObject visualBola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visualBola.name = "Aspecto_bola_blanca";
        visualBola.transform.SetParent(bola.transform, false);
        visualBola.transform.localScale = Vector3.one * 0.96f;
        visualBola.GetComponent<Renderer>().sharedMaterial = blanco;
        UnityEngine.Object.DestroyImmediate(visualBola.GetComponent<Collider>());
        bola.SetActive(false);

        var control = fuente.AddComponent<FuenteOrnamentalControl>();
        var datos = new SerializedObject(control);
        datos.FindProperty("grifo").objectReferenceValue = grifo.transform;
        datos.FindProperty("agua").objectReferenceValue = agua.transform;
        datos.FindProperty("bolaOculta").objectReferenceValue = bola;
        datos.ApplyModifiedPropertiesWithoutUndo();

        AplicarDisenoSimple(fuente);

        EditorSceneManager.CloseScene(escenaPuzles, true);
        UnityEngine.Object.DestroyImmediate(cuboPlantilla);
        Vector3 posicionEnEscena = fuente.transform.position;
        fuente.transform.position = Vector3.zero;
        var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(fuente, Prefab,
            InteractionMode.AutomatedAction, out bool guardado);
        if (!guardado || !prefab) throw new InvalidOperationException("No se pudo guardar el prefab de la fuente.");
        fuente.transform.position = posicionEnEscena;
        PrefabUtility.RecordPrefabInstancePropertyModifications(fuente.transform);
        if (!EditorSceneManager.SaveScene(escena, EscenaPrueba))
            throw new InvalidOperationException("No se pudo guardar la escena de prueba.");
        AssetDatabase.SaveAssets();
        Debug.Log("FUENTE_CREADA: prefab y escena de prueba listos.");
    }

    [MenuItem("IRV/Simplificar fuente y recolocar bola")]
    public static void SimplificarFuenteExistente()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Sal de Play antes de modificar la fuente.");
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))
            throw new InvalidOperationException("No se encontró el prefab de la fuente.");
        GameObject contenido = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            AplicarDisenoSimple(contenido);
            if (!PrefabUtility.SaveAsPrefabAsset(contenido, Prefab))
                throw new InvalidOperationException("No se pudo guardar la fuente simplificada.");
        }
        finally { PrefabUtility.UnloadPrefabContents(contenido); }
        AssetDatabase.SaveAssets();
        ValidarFuenteSimple();
        Debug.Log("FUENTE_SIMPLE_LISTA: pica cilíndrica, bola en el fondo y llave de paso de 90 grados.");
    }

    [MenuItem("IRV/Validar fuente simplificada")]
    public static void ValidarFuenteSimple()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (!prefab) throw new InvalidOperationException("Falta el prefab de la fuente.");
        Transform pila = prefab.transform.Find("Pila_cilindrica");
        Transform fondo = prefab.transform.Find("Fondo sólido de la pila");
        Transform bola = prefab.transform.Find("Bola_de_golf_oculta");
        Transform agua = prefab.transform.Find("Agua que se vacía");
        Transform grifo = prefab.transform.Find("Grifo_giratorio");
        if (!pila || !pila.GetComponent<MeshCollider>() || !fondo ||
            !fondo.GetComponent<MeshCollider>() || fondo.GetComponent<CapsuleCollider>() ||
            !bola || !agua || !grifo ||
            prefab.transform.Find("Pared de piedra 1") || grifo.Find("Maneta vertical"))
            throw new InvalidOperationException("La geometría de la fuente aún no es la versión simple.");
        if (Mathf.Abs(bola.localPosition.x) < 0.15f ||
            Mathf.Abs(bola.localPosition.y - 0.676f) > 0.025f ||
            Mathf.Abs(agua.localScale.x - 0.49f) > 0.01f)
            throw new InvalidOperationException("La bola o el agua no están colocadas en la pica.");
        OneGrabRotateTransformer rotador = grifo.GetComponent<OneGrabRotateTransformer>();
        if (!rotador || !rotador.Constraints.MinAngle.Constrain ||
            !rotador.Constraints.MaxAngle.Constrain ||
            Mathf.Abs(rotador.Constraints.MinAngle.Value) > 0.01f ||
            Mathf.Abs(rotador.Constraints.MaxAngle.Value - 90f) > 0.01f)
            throw new InvalidOperationException("La llave de paso no está limitada a 90 grados.");
        Debug.Log("FUENTE_SIMPLE_VALIDACION_OK: bola sobre el fondo, agua dentro de la pica y grifo de 90 grados.");
    }

    private static void AplicarDisenoSimple(GameObject fuente)
    {
        Transform raiz = fuente.transform;
        Material piedra = AssetDatabase.LoadAssetAtPath<Material>(Materiales + "Piedra_caliza.mat");
        Material laton = AssetDatabase.LoadAssetAtPath<Material>(Materiales + "Laton_grifo.mat");
        if (!piedra || !laton) throw new InvalidOperationException("Faltan materiales de la fuente.");
        Transform antiguas = raiz.Find("Piezas_antiguas_ocultas");
        if (!antiguas)
        {
            antiguas = new GameObject("Piezas_antiguas_ocultas").transform;
            antiguas.SetParent(raiz, false);
        }
        antiguas.gameObject.SetActive(false);
        foreach (Transform hijo in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (hijo.parent != raiz) continue;
            if (hijo.name == "Zócalo" || hijo.name.StartsWith("Pared de piedra ") ||
                hijo.name.StartsWith("Borde decorativo ") || hijo.name == "Columna del caño" ||
                hijo.name == "Brazo del caño" || hijo.name == "Boquilla" ||
                hijo.name == "Placa del grifo")
                hijo.SetParent(antiguas, false);
        }
        Transform pedestal = raiz.Find("Pedestal");
        Transform fondo = raiz.Find("Fondo sólido de la pila");
        Transform agua = raiz.Find("Agua que se vacía");
        Transform bola = raiz.Find("Bola_de_golf_oculta");
        Transform grifo = raiz.Find("Grifo_giratorio");
        FuenteOrnamentalControl control = fuente.GetComponent<FuenteOrnamentalControl>();
        if (!pedestal || !fondo || !agua || !bola || !grifo || !control)
            throw new InvalidOperationException("Faltan piezas esenciales de la fuente original.");

        pedestal.localPosition = new Vector3(0f, 0.285f, 0f);
        pedestal.localScale = new Vector3(0.32f, 0.285f, 0.32f);
        fondo.localPosition = new Vector3(0f, 0.60f, 0f);
        fondo.localScale = new Vector3(0.60f, 0.04f, 0.60f);
        // El cilindro primitivo trae un CapsuleCollider. Su tapa se curva y deja
        // caer la bola cerca del borde; la malla conserva el fondo plano visible.
        CapsuleCollider capsulaFondo = fondo.GetComponent<CapsuleCollider>();
        if (capsulaFondo) UnityEngine.Object.DestroyImmediate(capsulaFondo);
        MeshCollider colisionFondo = fondo.GetComponent<MeshCollider>();
        if (!colisionFondo) colisionFondo = fondo.gameObject.AddComponent<MeshCollider>();
        colisionFondo.sharedMesh = fondo.GetComponent<MeshFilter>().sharedMesh;
        colisionFondo.convex = false;
        colisionFondo.isTrigger = false;
        colisionFondo.enabled = true;

        AsegurarCarpeta("Assets/FuenteOrnamental", "Mallas");
        Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(MallaPila);
        if (!malla)
        {
            malla = CrearMallaCilindrica();
            AssetDatabase.CreateAsset(malla, MallaPila);
        }
        Transform pilaExistente = raiz.Find("Pila_cilindrica");
        GameObject pila = pilaExistente ? pilaExistente.gameObject : new GameObject("Pila_cilindrica");
        if (!pilaExistente) pila.transform.SetParent(raiz, false);
        MeshFilter filtro = pila.GetComponent<MeshFilter>();
        if (!filtro) filtro = pila.AddComponent<MeshFilter>();
        filtro.sharedMesh = malla;
        MeshRenderer renderizador = pila.GetComponent<MeshRenderer>();
        if (!renderizador) renderizador = pila.AddComponent<MeshRenderer>();
        renderizador.sharedMaterial = piedra;
        MeshCollider colision = pila.GetComponent<MeshCollider>();
        if (!colision) colision = pila.AddComponent<MeshCollider>();
        colision.sharedMesh = malla;

        agua.localPosition = new Vector3(0f, 0.795f, 0f);
        agua.localScale = new Vector3(0.49f, 0.155f, 0.49f);
        bola.localPosition = new Vector3(0.24f, 0.676f, -0.10f);
        bola.localRotation = Quaternion.identity;

        Transform baseExistente = raiz.Find("Base_del_grifo");
        GameObject baseGrifo = baseExistente ? baseExistente.gameObject :
            Cilindro("Base_del_grifo", raiz, new Vector3(0f, 1.08f, -0.62f),
                new Vector3(0.075f, 0.07f, 0.075f), laton);
        baseGrifo.transform.localPosition = new Vector3(0f, 1.08f, -0.62f);
        baseGrifo.transform.localScale = new Vector3(0.075f, 0.07f, 0.075f);
        baseGrifo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        if (baseGrifo.GetComponent<Collider>()) baseGrifo.GetComponent<Collider>().enabled = false;
        grifo.localPosition = new Vector3(0f, 1.08f, -0.70f);
        grifo.localRotation = Quaternion.identity;
        Transform viejas = grifo.Find("Piezas_antiguas_ocultas");
        if (!viejas)
        {
            viejas = new GameObject("Piezas_antiguas_ocultas").transform;
            viejas.SetParent(grifo, false);
        }
        viejas.gameObject.SetActive(false);
        foreach (Transform pieza in grifo.GetComponentsInChildren<Transform>(true))
            if (pieza.parent == grifo &&
                (pieza.name == "Centro del mando" || pieza.name == "Maneta horizontal" ||
                 pieza.name == "Maneta vertical"))
                pieza.SetParent(viejas, false);
        Transform zona = grifo.Find("Zona_de_agarre_del_grifo");
        if (!zona) throw new InvalidOperationException("Falta la zona de agarre de la llave.");
        zona.localScale = new Vector3(0.25f, 0.25f, 0.07f);
        Transform pivoteExistente = grifo.Find("Pivote_de_la_llave");
        GameObject pivote = pivoteExistente ? pivoteExistente.gameObject :
            Cilindro("Pivote_de_la_llave", grifo, new Vector3(0f, 0f, -0.035f),
                new Vector3(0.07f, 0.025f, 0.07f), laton);
        pivote.transform.localPosition = new Vector3(0f, 0f, -0.035f);
        pivote.transform.localScale = new Vector3(0.07f, 0.025f, 0.07f);
        pivote.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        if (pivote.GetComponent<Collider>()) pivote.GetComponent<Collider>().enabled = false;
        if (!grifo.Find("Palanca_de_paso"))
            CajaVisual("Palanca_de_paso", grifo, new Vector3(0.11f, 0f, -0.07f),
                new Vector3(0.24f, 0.045f, 0.045f), laton);
        OneGrabRotateTransformer rotador = grifo.GetComponent<OneGrabRotateTransformer>();
        rotador.Constraints.MinAngle.Constrain = true;
        rotador.Constraints.MinAngle.Value = 0f;
        rotador.Constraints.MaxAngle.Constrain = true;
        rotador.Constraints.MaxAngle.Value = 90f;
        SerializedObject datos = new SerializedObject(control);
        datos.FindProperty("anguloParaAbrir").floatValue = 80f;
        datos.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Mesh CrearMallaCilindrica()
    {
        const int lados = 48;
        const float radioExterior = 0.60f;
        const float radioInterior = 0.50f;
        const float fondo = 0.60f;
        const float borde = 1.02f;
        var vertices = new List<Vector3>();
        var triangulos = new List<int>();
        for (int i = 0; i < lados; i++)
        {
            float a = i * Mathf.PI * 2f / lados;
            float b = (i + 1) * Mathf.PI * 2f / lados;
            Vector3 e0 = new Vector3(Mathf.Cos(a) * radioExterior, fondo, Mathf.Sin(a) * radioExterior);
            Vector3 e1 = new Vector3(Mathf.Cos(b) * radioExterior, fondo, Mathf.Sin(b) * radioExterior);
            Vector3 i0 = new Vector3(Mathf.Cos(a) * radioInterior, fondo, Mathf.Sin(a) * radioInterior);
            Vector3 i1 = new Vector3(Mathf.Cos(b) * radioInterior, fondo, Mathf.Sin(b) * radioInterior);
            Vector3 arriba = Vector3.up * (borde - fondo);
            AnadirCara(vertices, triangulos, e0, e0 + arriba, e1 + arriba, e1);
            AnadirCara(vertices, triangulos, i1, i1 + arriba, i0 + arriba, i0);
            AnadirCara(vertices, triangulos, e0 + arriba, i0 + arriba, i1 + arriba, e1 + arriba);
            AnadirCara(vertices, triangulos, i1, i0, e0, e1);
        }
        var malla = new Mesh { name = "Pila_cilindrica_abierta" };
        malla.SetVertices(vertices);
        malla.SetTriangles(triangulos, 0);
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        return malla;
    }

    private static void AnadirCara(List<Vector3> vertices, List<int> triangulos,
        Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int inicio = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        triangulos.Add(inicio);
        triangulos.Add(inicio + 1);
        triangulos.Add(inicio + 2);
        triangulos.Add(inicio);
        triangulos.Add(inicio + 2);
        triangulos.Add(inicio + 3);
    }

    private static void AsegurarCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre))
            AssetDatabase.CreateFolder(padre, nombre);
    }

    private static Material CrearMaterial(string nombre, Color color, float suavidad)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = nombre;
        material.color = color;
        material.SetFloat("_Smoothness", suavidad);
        AssetDatabase.CreateAsset(material, Materiales + nombre + ".mat");
        return material;
    }

    private static GameObject Buscar(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform item in raiz.GetComponentsInChildren<Transform>(true))
                if (item.name == nombre) return item.gameObject;
        }
        return null;
    }

    private static GameObject BuscarAgarrable(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Grabbable item in raiz.GetComponentsInChildren<Grabbable>(true))
                if (item.name == nombre) return item.gameObject;
        }
        return null;
    }

    private static GameObject Caja(string nombre, Transform padre, Vector3 posicion,
        Vector3 escala, Material material, float giroY = 0f)
    {
        var objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        return objeto;
    }

    private static GameObject CajaVisual(string nombre, Transform padre, Vector3 posicion,
        Vector3 escala, Material material)
    {
        GameObject objeto = Caja(nombre, padre, posicion, escala, material);
        UnityEngine.Object.DestroyImmediate(objeto.GetComponent<Collider>());
        return objeto;
    }

    private static GameObject Cilindro(string nombre, Transform padre, Vector3 posicion,
        Vector3 escala, Material material)
    {
        var objeto = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        return objeto;
    }
}
