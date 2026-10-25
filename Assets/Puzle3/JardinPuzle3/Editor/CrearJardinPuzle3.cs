using System;
using System.Collections.Generic;
using System.IO;
using IRV.CampanaArmario;
using IRV.Fuente;
using IRV.JardinPuzle3;
using IRV.TazasCajon;
using MiniGolf;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CrearJardinPuzle3
{
    private const string Prefab = "Assets/JardinPuzle3/Prefabs/Jardin_Puzle3.prefab";
    private const string Escena = "Assets/Scenes/Jardin_Puzle3_Integrado.unity";

    [MenuItem("IRV/Crear jardín completo del puzle 3")]
    public static void Crear()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de crear el jardín.");
        if (File.Exists(Escena) || AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))
            throw new InvalidOperationException("El jardín ya existe y se conserva.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        GameObject mesaAsset = Requerir("Assets/TazasCajon/Prefabs/MesaTazas_Cajon.prefab");
        GameObject campanaAsset = Requerir("Assets/CampanaArmario/Prefabs/CampanaArmario.prefab");
        GameObject hoyoAsset = Requerir("Assets/MiniGolf/Prefabs/MiniGolfHole01_Ensamblable.prefab");
        Scene escena = EditorSceneManager.OpenScene("Assets/Scenes/FuenteOrnamental_Prueba.unity", OpenSceneMode.Single);
        GameObject fuente = GameObject.Find("FuenteOrnamental");
        if (!fuente || !fuente.GetComponent<FuenteOrnamentalControl>())
            throw new InvalidOperationException("Falta la fuente en la escena base.");
        GameObject plano = GameObject.Find("Plane");
        if (plano) plano.SetActive(false);

        GameObject jardin = new GameObject("Jardin_Puzle3");
        Material hierba = Material("Hierba_jardin", new Color(0.19f, 0.40f, 0.18f));
        Material seto = Material("Seto_laberinto", new Color(0.10f, 0.31f, 0.15f));
        Material camino = Material("Piedra_camino", new Color(0.56f, 0.53f, 0.42f));
        Material cartel = Material("Cartel_final", new Color(0.28f, 0.24f, 0.15f));
        ConstruirSuelo(jardin.transform, hierba);
        ConstruirCaminos(jardin.transform, camino);
        ConstruirLaberinto(jardin.transform, seto);

        fuente.transform.SetParent(jardin.transform, false);
        fuente.transform.localPosition = new Vector3(2.3f, 0f, 0.3f);
        GameObject mesa = Instancia(mesaAsset, escena, jardin.transform, new Vector3(-0.8f, 0f, 1.5f));
        GameObject campana = Instancia(campanaAsset, escena, jardin.transform, Vector3.zero);
        GameObject hoyo = Instancia(hoyoAsset, escena, jardin.transform, new Vector3(5.8f, 0f, 3f));
        Recolocar(campana.transform, "Campana_sin_badajo", new Vector3(-4.2f, 0f, 0.8f));
        Recolocar(campana.transform, "Armario_con_compartimento", new Vector3(-1.2f, 0f, 6.4f));
        Recolocar(campana.transform, "Soporte_del_badajo", new Vector3(-12.9f, 0f, 7.4f));
        Recolocar(campana.transform, "Badajo_suelto", new Vector3(-12.9f, 1.07f, 7.4f));

        PutterAssemblyBootstrap ensamblaje = hoyo.GetComponent<PutterAssemblyBootstrap>();
        GolfBall bola = hoyo.GetComponentInChildren<GolfBall>(true);
        GolfPutter palo = hoyo.GetComponentInChildren<GolfPutter>(true);
        if (!ensamblaje || !bola || !palo || palo.ball != bola)
            throw new InvalidOperationException("El hoyo no conserva su bola, palo y ensamblaje.");
        ensamblaje.headSpawn = mesa.transform.Find("Cajon_automatico/Punto_Cabeza_Palo");
        ensamblaje.shaftSpawn = campana.transform.Find("Armario_con_compartimento/Punto_Varilla_Palo");
        if (!ensamblaje.headSpawn || !ensamblaje.shaftSpawn)
            throw new InvalidOperationException("Faltan los puntos de la cabeza o la varilla.");
        PrefabUtility.RecordPrefabInstancePropertyModifications(ensamblaje);

        var datosFuente = new SerializedObject(fuente.GetComponent<FuenteOrnamentalControl>());
        datosFuente.FindProperty("bolaDelMinigolf").objectReferenceValue = bola;
        datosFuente.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(fuente.GetComponent<FuenteOrnamentalControl>());
        AsegurarCabezaEnCajon(jardin);
        GameObject cartelFinal = CrearCartelFinal(jardin.transform, cartel);
        FinalJardinMinigolf final = jardin.AddComponent<FinalJardinMinigolf>();
        var datosFinal = new SerializedObject(final);
        datosFinal.FindProperty("bola").objectReferenceValue = bola;
        datosFinal.FindProperty("cartelFinal").objectReferenceValue = cartelFinal;
        datosFinal.ApplyModifiedPropertiesWithoutUndo();
        cartelFinal.SetActive(false);

        GameObject guardado = PrefabUtility.SaveAsPrefabAssetAndConnect(jardin, Prefab,
            InteractionMode.AutomatedAction, out bool correcto);
        if (!correcto || !guardado) throw new InvalidOperationException("No se pudo guardar el prefab del jardín.");
        if (!EditorSceneManager.SaveScene(escena, Escena))
            throw new InvalidOperationException("No se pudo guardar la escena completa.");
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("JARDIN_PUZLE3_LISTO: fuente, tazas, laberinto, campana, armario y minigolf conectados.");
    }

    [MenuItem("IRV/Validar jardín del puzle 3")]
    public static void Validar()
    {
        GameObject prefab = Requerir(Prefab);
        FuenteOrnamentalControl fuente = prefab.GetComponentInChildren<FuenteOrnamentalControl>(true);
        TazasAbrenCajon tazas = prefab.GetComponentInChildren<TazasAbrenCajon>(true);
        CampanaAbreArmario campana = prefab.GetComponentInChildren<CampanaAbreArmario>(true);
        PutterAssemblyBootstrap ensamblaje = prefab.GetComponentInChildren<PutterAssemblyBootstrap>(true);
        GolfBall bola = prefab.GetComponentInChildren<GolfBall>(true);
        GolfPutter palo = prefab.GetComponentInChildren<GolfPutter>(true);
        FinalJardinMinigolf final = prefab.GetComponent<FinalJardinMinigolf>();
        CabezaEnCajon cabezaCajon = prefab.GetComponent<CabezaEnCajon>();
        GolfBall bolaFuente = fuente ? new SerializedObject(fuente)
            .FindProperty("bolaDelMinigolf").objectReferenceValue as GolfBall : null;
        GolfBall bolaFinal = final ? new SerializedObject(final)
            .FindProperty("bola").objectReferenceValue as GolfBall : null;
        SerializedObject datosCabeza = cabezaCajon ? new SerializedObject(cabezaCajon) : null;
        Transform suelo = prefab.transform.Find("Suelo_oeste");
        if (!fuente || !tazas || !campana || !ensamblaje || !bola || !palo || !final || !cabezaCajon ||
            bolaFuente != bola || bolaFinal != bola || palo.ball != bola ||
            !bola.tee || !bola.scoreboard ||
            ensamblaje.headSpawn != tazas.transform.Find("Cajon_automatico/Punto_Cabeza_Palo") ||
            ensamblaje.shaftSpawn != campana.transform.Find("Armario_con_compartimento/Punto_Varilla_Palo") ||
            datosCabeza.FindProperty("tazas").objectReferenceValue != tazas ||
            datosCabeza.FindProperty("ensamblaje").objectReferenceValue != ensamblaje ||
            !prefab.transform.Find("Laberinto_de_setos/Seto_entrada") ||
            !suelo || !suelo.GetComponent<BoxCollider>() ||
            !prefab.transform.Find("Suelo_seguridad_minigolf"))
            throw new InvalidOperationException("Falta una pieza o un vínculo del jardín completo.");
        Debug.Log("JARDIN_PUZLE3_VALIDACION_OK: una GolfBall y un palo enlazados a fuente, cajón, armario y final.");
    }

    [MenuItem("IRV/Enfocar jardín completo")]
    public static void Enfocar()
    {
        GameObject jardin = GameObject.Find("Jardin_Puzle3");
        if (!jardin) throw new InvalidOperationException("Abre la escena del jardín primero.");
        Selection.activeGameObject = jardin;
        SceneView vista = SceneView.lastActiveSceneView;
        if (vista) vista.LookAt(new Vector3(-2f, 0f, 4f), Quaternion.Euler(55f, 0f, 0f), 24f);
    }

    [MenuItem("IRV/Corregir suelo del jardín bajo el hoyo")]
    public static void CorregirSueloExistente()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play primero.");
        GameObject contenido = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            Material hierba = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/JardinPuzle3/Materiales/Hierba_jardin.mat");
            if (!hierba) throw new InvalidOperationException("Falta el material del suelo.");
            ConstruirSuelo(contenido.transform, hierba);
            if (!PrefabUtility.SaveAsPrefabAsset(contenido, Prefab))
                throw new InvalidOperationException("No se pudo guardar el suelo corregido.");
        }
        finally { PrefabUtility.UnloadPrefabContents(contenido); }
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("JARDIN_SUELO_CORREGIDO: hueco real bajo la pista y suelo de seguridad inferior.");
    }

    [MenuItem("IRV/Conectar cabeza del palo al cajón")]
    public static void ConectarCabezaExistente()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play primero.");
        GameObject contenido = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            AsegurarCabezaEnCajon(contenido);
            if (!PrefabUtility.SaveAsPrefabAsset(contenido, Prefab))
                throw new InvalidOperationException("No se pudo guardar el enlace del cajón.");
        }
        finally { PrefabUtility.UnloadPrefabContents(contenido); }
        AssetDatabase.SaveAssets();
        Validar();
        Debug.Log("JARDIN_CABEZA_CONECTADA: la cabeza real seguirá el cajón y se soltará al abrirlo.");
    }

    private static void AsegurarCabezaEnCajon(GameObject jardin)
    {
        TazasAbrenCajon tazas = jardin.GetComponentInChildren<TazasAbrenCajon>(true);
        PutterAssemblyBootstrap ensamblaje = jardin.GetComponentInChildren<PutterAssemblyBootstrap>(true);
        Transform cajon = tazas ? tazas.transform.Find("Cajon_automatico") : null;
        if (!tazas || !cajon || !ensamblaje)
            throw new InvalidOperationException("Falta la mesa o el minigolf para conectar la cabeza.");
        CabezaEnCajon pieza = jardin.GetComponent<CabezaEnCajon>();
        if (!pieza) pieza = jardin.AddComponent<CabezaEnCajon>();
        var datos = new SerializedObject(pieza);
        datos.FindProperty("tazas").objectReferenceValue = tazas;
        datos.FindProperty("cajon").objectReferenceValue = cajon;
        datos.FindProperty("ensamblaje").objectReferenceValue = ensamblaje;
        datos.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("IRV/Probar final del jardín en Play")]
    public static void ProbarFinal()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Entra en Play en la escena del jardín.");
        FinalJardinMinigolf final = UnityEngine.Object.FindAnyObjectByType<FinalJardinMinigolf>();
        GolfBall bola = UnityEngine.Object.FindAnyObjectByType<GolfBall>();
        if (!final || !bola || !bola.gameObject.activeSelf)
            throw new InvalidOperationException("Revela primero la bola de la fuente.");
        bola.CompleteHole();
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlaying) return;
            if (!final || !final.FinalActivado)
                Debug.LogError("JARDIN_FINAL_PRUEBA_ERROR: no se activó el final.");
            else Debug.Log("JARDIN_FINAL_PRUEBA_OK: embocar activa el final.");
        };
    }

    [MenuItem("IRV/Probar montaje del palo del jardín en Play")]
    public static void ProbarMontaje()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Entra en Play en la escena del jardín.");
        CabezaEnCajon cajon = UnityEngine.Object.FindAnyObjectByType<CabezaEnCajon>();
        PutterAssembly union = UnityEngine.Object.FindAnyObjectByType<PutterAssembly>();
        if (!cajon || !cajon.CabezaLiberada || !union || !union.looseHead || !union.socket)
            throw new InvalidOperationException("Abre primero el cajón de la mesa para liberar la cabeza.");
        union.looseHead.transform.position = union.socket.position + Vector3.up * 0.04f;
        if (!union.TrySnap() || !union.IsAssembled || !union.putter.ReadyToPlay)
            throw new InvalidOperationException("No se completó el snap de la cabeza y la varilla.");
        Debug.Log("JARDIN_SNAP_PRUEBA_OK: cabeza y varilla reales se unen y el palo puede golpear.");
    }

    private static GameObject Requerir(string ruta)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (!asset) throw new InvalidOperationException("Falta el prefab " + ruta);
        return asset;
    }

    private static GameObject Instancia(GameObject asset, Scene escena, Transform padre, Vector3 posicion)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(asset, escena) as GameObject;
        if (!instancia) throw new InvalidOperationException("No se pudo instanciar " + asset.name);
        instancia.transform.SetParent(padre, false);
        instancia.transform.localPosition = posicion;
        instancia.transform.localRotation = Quaternion.identity;
        return instancia;
    }

    private static void Recolocar(Transform raiz, string ruta, Vector3 mundo)
    {
        Transform pieza = raiz.Find(ruta);
        if (!pieza) throw new InvalidOperationException("Falta " + ruta);
        pieza.position = mundo;
        PrefabUtility.RecordPrefabInstancePropertyModifications(pieza);
    }

    private static GameObject Caja(string nombre, Transform padre, Vector3 posicion,
        Vector3 escala, Material material, bool colision = true)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nombre;
        cubo.transform.SetParent(padre, false);
        cubo.transform.localPosition = posicion;
        cubo.transform.localScale = escala;
        cubo.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!colision) UnityEngine.Object.DestroyImmediate(cubo.GetComponent<Collider>());
        return cubo;
    }

    private static Material Material(string nombre, Color color)
    {
        string ruta = "Assets/JardinPuzle3/Materiales/" + nombre + ".mat";
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente) return existente;
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = nombre;
        material.color = color;
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }

    private static void ConstruirSuelo(Transform jardin, Material hierba)
    {
        Transform antiguo = jardin.Find("Suelo_continuo");
        if (antiguo) antiguo.gameObject.SetActive(false);
        if (jardin.Find("Suelo_oeste")) return;
        // La pista ocupa x 4.4..7.2 y z 2.0..8.4. El suelo general no debe
        // tapar la abertura del hoyo, que está en x 5.8, z 7.5.
        Caja("Suelo_oeste", jardin, new Vector3(-5.3f, -0.1f, 4f),
            new Vector3(19.4f, 0.2f, 24f), hierba);
        Caja("Suelo_este", jardin, new Vector3(11.1f, -0.1f, 4f),
            new Vector3(7.8f, 0.2f, 24f), hierba);
        Caja("Suelo_sur", jardin, new Vector3(5.8f, -0.1f, -3f),
            new Vector3(2.8f, 0.2f, 10f), hierba);
        Caja("Suelo_norte", jardin, new Vector3(5.8f, -0.1f, 12.2f),
            new Vector3(2.8f, 0.2f, 7.6f), hierba);
        Caja("Suelo_seguridad_minigolf", jardin, new Vector3(5.8f, -0.5f, 5.2f),
            new Vector3(2.8f, 0.2f, 6.4f), hierba);
    }

    private static void ConstruirCaminos(Transform jardin, Material piedra)
    {
        Transform caminos = new GameObject("Caminos_de_piedra").transform;
        caminos.SetParent(jardin, false);
        Caja("Paseo_principal", caminos, new Vector3(0f, 0.009f, 0.5f),
            new Vector3(9.4f, 0.018f, 1.25f), piedra, false);
        Caja("Paseo_a_la_mesa", caminos, new Vector3(-0.8f, 0.009f, 1.8f),
            new Vector3(1.25f, 0.018f, 2.5f), piedra, false);
        Caja("Paseo_al_armario", caminos, new Vector3(-1.2f, 0.009f, 4.7f),
            new Vector3(1.25f, 0.018f, 3.2f), piedra, false);
        Caja("Paseo_al_minigolf", caminos, new Vector3(5.8f, 0.009f, 1.0f),
            new Vector3(1.2f, 0.018f, 3.8f), piedra, false);
    }

    private static void ConstruirLaberinto(Transform jardin, Material seto)
    {
        const int columnas = 4;
        const int filas = 4;
        const float paso = 2.2f;
        const float oeste = -12.9f;
        const float sur = 0.8f;
        const float grosor = 0.25f;
        const float altura = 1.9f;
        Transform laberinto = new GameObject("Laberinto_de_setos").transform;
        laberinto.SetParent(jardin, false);
        int[,] rutas = {
            {3,0, 2,0}, {2,0, 2,1}, {2,1, 3,1}, {3,1, 3,2},
            {3,2, 2,2}, {2,2, 1,2}, {1,2, 1,1}, {1,1, 0,1},
            {0,1, 0,2}, {0,2, 0,3}, {2,0, 1,0}, {1,0, 0,0},
            {3,2, 3,3}, {3,3, 2,3}, {2,3, 1,3}
        };
        var abiertos = new HashSet<int>();
        for (int i = 0; i < rutas.GetLength(0); i++)
        {
            int a = rutas[i, 1] * columnas + rutas[i, 0];
            int b = rutas[i, 3] * columnas + rutas[i, 2];
            abiertos.Add(Math.Min(a, b) * 16 + Math.Max(a, b));
        }
        for (int fila = 0; fila < filas; fila++)
        for (int columna = 0; columna < columnas; columna++)
        {
            float x = oeste + columna * paso;
            float z = sur + fila * paso;
            int aqui = fila * columnas + columna;
            if (columna == 0)
                Caja("Seto_oeste_" + fila, laberinto, new Vector3(x - paso / 2f, altura / 2f, z),
                    new Vector3(grosor, altura, paso + grosor), seto);
            if (fila == 0)
                Caja("Seto_sur_" + columna, laberinto, new Vector3(x, altura / 2f, z - paso / 2f),
                    new Vector3(paso + grosor, altura, grosor), seto);
            bool esteAbierto = columna == columnas - 1
                ? fila == 0
                : abiertos.Contains(Math.Min(aqui, aqui + 1) * 16 + Math.Max(aqui, aqui + 1));
            if (!esteAbierto)
                Caja(columna == 3 && fila == 1 ? "Seto_entrada" : "Seto_este_" + columna + "_" + fila,
                    laberinto, new Vector3(x + paso / 2f, altura / 2f, z),
                    new Vector3(grosor, altura, paso + grosor), seto);
            bool norteAbierto = fila < filas - 1 &&
                abiertos.Contains(Math.Min(aqui, aqui + columnas) * 16 + Math.Max(aqui, aqui + columnas));
            if (!norteAbierto)
                Caja("Seto_norte_" + columna + "_" + fila, laberinto,
                    new Vector3(x, altura / 2f, z + paso / 2f),
                    new Vector3(paso + grosor, altura, grosor), seto);
        }
    }

    private static GameObject CrearCartelFinal(Transform jardin, Material madera)
    {
        GameObject raiz = new GameObject("Final_de_la_experiencia");
        raiz.transform.SetParent(jardin, false);
        raiz.transform.localPosition = new Vector3(5.8f, 1.85f, 8.7f);
        Caja("Fondo_cartel", raiz.transform, Vector3.zero,
            new Vector3(2.5f, 0.85f, 0.08f), madera, false);
        GameObject textoObjeto = new GameObject("Mensaje_final");
        textoObjeto.transform.SetParent(raiz.transform, false);
        textoObjeto.transform.localPosition = new Vector3(0f, 0f, -0.052f);
        TextMesh texto = textoObjeto.AddComponent<TextMesh>();
        texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.GetComponent<MeshRenderer>().sharedMaterial = texto.font.material;
        texto.text = "¡Experiencia\ncompletada!";
        texto.fontSize = 64;
        texto.characterSize = 0.04f;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.color = Color.white;
        return raiz;
    }
}
