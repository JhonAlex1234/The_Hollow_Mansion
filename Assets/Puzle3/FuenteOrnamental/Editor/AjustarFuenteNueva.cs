using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AjustarFuenteNueva
{
    private const string MallaAgua = "Assets/Fuente_Ornamental/Adaptacion/Agua_Pila_Inferior.asset";

    [MenuItem("IRV/Ajustar agua de la fuente nueva")]
    public static void Ajustar()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Detén Play antes de ajustar la fuente.");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        Transform fuente = null;
        foreach (Transform candidato in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (candidato.gameObject.scene == escena && candidato.name == "FuenteOrnamental" && candidato.Find("fountain_4_light"))
            {
                fuente = candidato;
                break;
            }
        }
        if (!fuente)
        {
            Debug.LogError("No se encontró FuenteOrnamental con fountain_4_light en la escena activa.");
            return;
        }

        Transform agua = fuente.Find("Agua que se vacía");
        Transform modelo = fuente.Find("fountain_4_light");
        FuenteControlReferencias(fuente, agua, modelo, out MeshFilter mallaModelo, out IRV.Fuente.FuenteOrnamentalControl control);
        if (!agua || !mallaModelo || !control) return;

        Bounds limites = LimitesLocales(fuente, mallaModelo);
        float ancho = Mathf.Max(limites.size.x, limites.size.z);
        float alto = limites.size.y;
        if (ancho < 1f || ancho > 5f || alto < 1f || alto > 5f)
        {
            Debug.LogError($"Las medidas del modelo no son las esperadas: ancho {ancho:F2}, alto {alto:F2}. No se cambió la fuente.");
            return;
        }

        float radioExterior = ancho * 0.40f;
        float radioInterior = ancho * 0.14f;
        Vector3 posicionAgua = new Vector3(limites.center.x, limites.min.y + alto * 0.09f, limites.center.z);
        Vector3 escalaAgua = new Vector3(radioExterior, alto * 0.06f, radioExterior);
        // La bandeja superior oculta el centro de la pila inferior. Dejamos
        // la bola sobre su suelo visible, entre la bandeja y el borde exterior.
        Vector3 posicionBola = new Vector3(limites.center.x + ancho * 0.35f, limites.min.y + alto * 0.037f, limites.center.z - ancho * 0.05f);

        Mesh mallaAgua = AssetDatabase.LoadAssetAtPath<Mesh>(MallaAgua);
        if (!mallaAgua)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Fuente_Ornamental/Adaptacion"))
                AssetDatabase.CreateFolder("Assets/Fuente_Ornamental", "Adaptacion");
            mallaAgua = CrearMallaAnular(radioInterior / radioExterior);
            AssetDatabase.CreateAsset(mallaAgua, MallaAgua);
        }

        Undo.RecordObject(agua, "Ajustar agua de la fuente nueva");
        agua.localPosition = posicionAgua;
        agua.localScale = escalaAgua;
        PrefabUtility.RecordPrefabInstancePropertyModifications(agua);

        MeshFilter filtroAgua = agua.GetComponent<MeshFilter>();
        Undo.RecordObject(filtroAgua, "Adaptar malla del agua");
        filtroAgua.sharedMesh = mallaAgua;
        PrefabUtility.RecordPrefabInstancePropertyModifications(filtroAgua);

        SerializedObject serializado = new SerializedObject(control);
        SerializedProperty puntoBola = serializado.FindProperty("posicionBolaLocal");
        if (puntoBola == null)
        {
            Debug.LogError("Falta el campo posicionBolaLocal en FuenteOrnamentalControl.");
            return;
        }
        puntoBola.vector3Value = posicionBola;
        serializado.ApplyModifiedProperties();
        PrefabUtility.RecordPrefabInstancePropertyModifications(control);

        foreach (string nombre in new[] { "Pedestal", "Fondo sólido de la pila", "Pila_cilindrica" })
        {
            Transform piezaAntigua = fuente.Find(nombre);
            if (!piezaAntigua) continue;
            Undo.RecordObject(piezaAntigua.gameObject, "Ocultar pieza antigua de la fuente");
            piezaAntigua.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(piezaAntigua.gameObject);
        }

        MeshCollider colision = mallaModelo.GetComponent<MeshCollider>();
        if (!colision) colision = Undo.AddComponent<MeshCollider>(mallaModelo.gameObject);
        Undo.RecordObject(colision, "Añadir colisión a la fuente nueva");
        colision.sharedMesh = mallaModelo.sharedMesh;
        colision.convex = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(colision);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log($"FUENTE NUEVA AJUSTADA: agua {posicionAgua:F3}, escala {escalaAgua:F3}, bola {posicionBola:F3}, colisión añadida. Comprueba el resultado en Scene y Play.");
    }

    private static void FuenteControlReferencias(Transform fuente, Transform agua, Transform modelo,
        out MeshFilter mallaModelo, out IRV.Fuente.FuenteOrnamentalControl control)
    {
        mallaModelo = null;
        control = fuente.GetComponent<IRV.Fuente.FuenteOrnamentalControl>();
        if (!agua || !modelo || !control || !agua.GetComponent<MeshFilter>())
        {
            Debug.LogError("Faltan el agua, el modelo o el controlador de la fuente.");
            return;
        }
        foreach (MeshFilter candidato in modelo.GetComponentsInChildren<MeshFilter>(true))
            if (candidato.sharedMesh && (!mallaModelo || candidato.sharedMesh.vertexCount > mallaModelo.sharedMesh.vertexCount))
                mallaModelo = candidato;
    }

    private static Bounds LimitesLocales(Transform raiz, MeshFilter filtro)
    {
        Bounds b = filtro.sharedMesh.bounds;
        Matrix4x4 matriz = raiz.worldToLocalMatrix * filtro.transform.localToWorldMatrix;
        Vector3 primerPunto = matriz.MultiplyPoint3x4(b.min);
        Bounds resultado = new Bounds(primerPunto, Vector3.zero);
        for (int x = 0; x < 2; x++)
        for (int y = 0; y < 2; y++)
        for (int z = 0; z < 2; z++)
            resultado.Encapsulate(matriz.MultiplyPoint3x4(new Vector3(x == 0 ? b.min.x : b.max.x,
                y == 0 ? b.min.y : b.max.y, z == 0 ? b.min.z : b.max.z)));
        return resultado;
    }

    private static Mesh CrearMallaAnular(float radioInterior)
    {
        const int segmentos = 48;
        Vector3[] vertices = new Vector3[segmentos * 4];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangulos = new int[segmentos * 24];
        int t = 0;
        for (int i = 0; i < segmentos; i++)
        {
            float a = i * Mathf.PI * 2f / segmentos;
            float x = Mathf.Cos(a), z = Mathf.Sin(a);
            vertices[i * 4] = new Vector3(x * radioInterior, 1f, z * radioInterior);
            vertices[i * 4 + 1] = new Vector3(x, 1f, z);
            vertices[i * 4 + 2] = new Vector3(x * radioInterior, -1f, z * radioInterior);
            vertices[i * 4 + 3] = new Vector3(x, -1f, z);
            for (int j = 0; j < 4; j++)
                uv[i * 4 + j] = new Vector2(0.5f + vertices[i * 4 + j].x * 0.5f,
                    0.5f + vertices[i * 4 + j].z * 0.5f);
            int n = (i + 1) % segmentos;
            int a0 = i * 4, b0 = n * 4;
            Tri(triangulos, ref t, a0, b0, a0 + 1);
            Tri(triangulos, ref t, a0 + 1, b0, b0 + 1);
            Tri(triangulos, ref t, a0 + 1, b0 + 1, a0 + 3);
            Tri(triangulos, ref t, a0 + 3, b0 + 1, b0 + 3);
            Tri(triangulos, ref t, a0 + 2, b0 + 2, a0);
            Tri(triangulos, ref t, a0, b0 + 2, b0);
            Tri(triangulos, ref t, a0 + 2, a0 + 3, b0 + 2);
            Tri(triangulos, ref t, a0 + 3, b0 + 3, b0 + 2);
        }
        Mesh malla = new Mesh { name = "Agua anular de la pila inferior", vertices = vertices, uv = uv, triangles = triangulos };
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        return malla;
    }

    private static void Tri(int[] lista, ref int indice, int a, int b, int c)
    {
        lista[indice++] = a;
        lista[indice++] = b;
        lista[indice++] = c;
    }
}
