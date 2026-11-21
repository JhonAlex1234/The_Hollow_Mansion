using System;
using MiniGolf;
using UnityEditor;
using UnityEngine;

/// <summary>Crea el mismo marcador en las dos versiones reutilizables del minigolf.</summary>
public static class BuildWoodenScoreboard
{
    const string Root = "Assets/Puzle3/MiniGolf/";
    const string Materials = Root + "Materiales marcador/";

    [MenuItem("MiniGolf/Crear marcador de madera")]
    public static void Apply()
    {
        if (!AssetDatabase.IsValidFolder(Materials.TrimEnd('/')))
            AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Materiales marcador");

        Material wood = Material("Madera marcador", new Color(0.48f, 0.30f, 0.18f), true);
        Material face = Material("Panel azul oscuro", new Color(0.055f, 0.10f, 0.13f), false);
        Material gold = Material("Laton marcador", new Color(0.70f, 0.49f, 0.21f), false);
        Material text = TextMaterial();

        foreach (string path in new[]
        {
            Root + "Prefabs/MiniGolfHole01.prefab",
            Root + "Prefabs/MiniGolfHole01_Ensamblable.prefab"
        })
            UpdatePrefab(path, wood, face, gold, text);

        AssetDatabase.SaveAssets();
        Debug.Log("MARCADOR_MADERA_OK: marcador instalado en las dos versiones del minigolf.");
    }

    static Material Material(string name, Color color, bool useWoodTexture)
    {
        string path = Materials + name + ".mat";
        Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (result) return result;

        if (useWoodTexture)
        {
            Material source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Floor_Wood.mat");
            if (!source) throw new InvalidOperationException("No se encontró la textura de madera del proyecto.");
            result = new Material(source);
            result.SetTextureScale("_BaseMap", Vector2.one);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("No se encontró el shader URP/Lit.");
            result = new Material(shader);
        }
        result.name = name;
        result.SetColor("_BaseColor", color);
        result.SetFloat("_Smoothness", useWoodTexture ? 0.20f : 0.35f);
        AssetDatabase.CreateAsset(result, path);
        return result;
    }

    static Material TextMaterial()
    {
        string path = Materials + "Texto con profundidad.mat";
        Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (result)
        {
            result.SetColor("_Color", new Color(0.82f, 0.67f, 0.39f));
            EditorUtility.SetDirty(result);
            return result;
        }
        Shader shader = Shader.Find("MiniGolf/Texto marcador con profundidad");
        if (!shader) throw new InvalidOperationException("No se encontró el shader del texto del marcador.");
        result = new Material(shader) { name = "Texto con profundidad" };
        result.SetColor("_Color", new Color(0.82f, 0.67f, 0.39f));
        AssetDatabase.CreateAsset(result, path);
        return result;
    }

    static void UpdatePrefab(string path, Material wood, Material face, Material gold, Material text)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform marker = root.transform.Find("Marcador");
            if (!marker) throw new InvalidOperationException("Falta Marcador en " + path);
            if (marker.Find("Tablero de madera"))
            {
                TuneText(marker, text);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return;
            }

            marker.localPosition = new Vector3(-1.10f, 1.30f, 4.95f);
            marker.localRotation = Quaternion.identity;

            TextMesh number = marker.GetComponent<TextMesh>();
            if (!number) throw new InvalidOperationException("Falta el texto de golpes en " + path);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            number.font = font;
            number.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            number.text = "00";
            number.fontSize = 96;
            number.characterSize = 0.035f;
            number.fontStyle = FontStyle.Bold;
            number.anchor = TextAnchor.MiddleCenter;
            number.alignment = TextAlignment.Center;
            number.color = new Color(0.98f, 0.94f, 0.81f);

            GameObject board = new GameObject("Tablero de madera");
            board.transform.SetParent(marker, false);
            board.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            Transform parent = board.transform;

            Box("Madera trasera", parent, new Vector3(0f, 0f, 0.11f), new Vector3(1.82f, 1.32f, 0.13f), wood);
            Box("Panel azul", parent, new Vector3(0f, 0f, 0.029f), new Vector3(1.64f, 1.14f, 0.025f), face);
            Box("Cabecera dorada", parent, new Vector3(0f, 0.48f, -0.002f), new Vector3(1.62f, 0.20f, 0.02f), gold);
            Box("Liston superior", parent, new Vector3(0f, 0.67f, -0.015f), new Vector3(1.90f, 0.07f, 0.09f), wood);
            Box("Liston inferior", parent, new Vector3(0f, -0.67f, -0.015f), new Vector3(1.90f, 0.07f, 0.09f), wood);
            Box("Liston izquierdo", parent, new Vector3(-0.91f, 0f, -0.015f), new Vector3(0.07f, 1.40f, 0.09f), wood);
            Box("Liston derecho", parent, new Vector3(0.91f, 0f, -0.015f), new Vector3(0.07f, 1.40f, 0.09f), wood);
            Box("Separador superior", parent, new Vector3(0f, 0.27f, -0.014f), new Vector3(1.52f, 0.012f, 0.02f), gold);
            Box("Separador inferior", parent, new Vector3(0f, -0.25f, -0.014f), new Vector3(1.52f, 0.012f, 0.02f), gold);
            Box("Placa de estado", parent, new Vector3(0f, -0.43f, -0.003f), new Vector3(1.52f, 0.25f, 0.020f), face);

            Box("Poste izquierdo", parent, new Vector3(-0.70f, -1.07f, 0.12f), new Vector3(0.13f, 0.75f, 0.13f), wood);
            Box("Poste derecho", parent, new Vector3(0.70f, -1.07f, 0.12f), new Vector3(0.13f, 0.75f, 0.13f), wood);
            Box("Pie izquierdo", parent, new Vector3(-0.70f, -1.44f, 0.12f), new Vector3(0.26f, 0.04f, 0.25f), wood);
            Box("Pie derecho", parent, new Vector3(0.70f, -1.44f, 0.12f), new Vector3(0.26f, 0.04f, 0.25f), wood);

            Label("Titulo", parent, "MINIGOLF DEL JARDIN", new Vector3(0f, 0.48f, -0.05f), 0.016f,
                new Color(0.09f, 0.15f, 0.17f), FontStyle.Bold);
            Label("Hoyo y par", parent, "HOYO 01       PAR 02", new Vector3(0f, 0.36f, -0.05f), 0.016f,
                new Color(0.96f, 0.91f, 0.78f), FontStyle.Bold);
            Label("Etiqueta golpes", parent, "GOLPES", new Vector3(0f, 0.19f, -0.05f), 0.020f,
                new Color(0.78f, 0.62f, 0.34f), FontStyle.Bold);
            TextMesh status = Label("Estado", parent, "EN JUEGO", new Vector3(0f, -0.40f, -0.05f), 0.019f,
                new Color(0.94f, 0.91f, 0.81f), FontStyle.Bold);
            Label("Instruccion", parent, "A: REINICIAR BOLA", new Vector3(0f, -0.49f, -0.05f), 0.011f,
                new Color(0.85f, 0.82f, 0.73f), FontStyle.Normal);

            GolfScoreboard display = marker.gameObject.AddComponent<GolfScoreboard>();
            display.strokes = number;
            display.status = status;
            TuneText(marker, text);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void TuneText(Transform marker, Material textMaterial)
    {
        marker.localPosition = new Vector3(-1.10f, 1.30f, 4.95f);
        TextMesh number = marker.GetComponent<TextMesh>();
        number.characterSize = 0.035f;
        FitWidth(number, 0.90f);

        Transform board = marker.Find("Tablero de madera");
        board.localPosition = new Vector3(0f, 0.12f, 0f);
        TuneLabel(board, "Titulo", 0.016f, 0.48f, 1.20f);
        TuneLabel(board, "Hoyo y par", 0.016f, 0.36f, 1.20f);
        TuneLabel(board, "Etiqueta golpes", 0.020f, 0.19f, 1.20f);
        TuneLabel(board, "Estado", 0.019f, -0.40f, 1.42f);
        TuneLabel(board, "Instruccion", 0.011f, -0.49f, 1.42f);
        board.Find("Separador superior").localPosition = new Vector3(0f, 0.27f, -0.014f);

        GolfScoreboard display = marker.GetComponent<GolfScoreboard>();
        if (!display) throw new InvalidOperationException("Falta GolfScoreboard en el marcador.");
        display.depthTextMaterial = textMaterial;
        foreach (TextMesh label in marker.GetComponentsInChildren<TextMesh>(true))
            label.GetComponent<MeshRenderer>().sharedMaterial = textMaterial;
    }

    static void TuneLabel(Transform board, string name, float size, float y, float width)
    {
        Transform item = board.Find(name);
        if (!item) throw new InvalidOperationException("Falta el texto " + name);
        item.localPosition = new Vector3(0f, y, -0.05f);
        TextMesh text = item.GetComponent<TextMesh>();
        text.characterSize = size;
        FitWidth(text, width);
    }

    static void FitWidth(TextMesh text, float maxWidth)
    {
        float width = text.GetComponent<Renderer>().bounds.size.x;
        if (width > maxWidth && width > 0f)
            text.characterSize *= maxWidth / width;
    }

    static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        return box;
    }

    static TextMesh Label(string name, Transform parent, string value, Vector3 position,
        float size, Color color, FontStyle style)
    {
        GameObject item = new GameObject(name);
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        TextMesh label = item.AddComponent<TextMesh>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.text = value;
        label.fontSize = 96;
        label.characterSize = size;
        label.fontStyle = style;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = color;
        return label;
    }
}
