
using UnityEngine;
using UnityEditor;
using System;
using System.IO;

public class TextureCombiner : EditorWindow
{
    private Texture2D albedo;
    private Texture2D opacity;
    private Texture2D metallic;
    private Texture2D roughness;

    [MenuItem("Tools/Texture Combiner")]
    public static void OpenWindow()
    {
        GetWindow<TextureCombiner>("Texture Combiner");
    }

    private void OnGUI()
    {
        GUILayout.Label(
            "TEXTURE COMBINER - OPTIMIZED",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(10);

        GUILayout.Label(
            "Albedo + Opacity",
            EditorStyles.boldLabel
        );

        albedo = (Texture2D)EditorGUILayout.ObjectField(
            "Albedo", albedo, typeof(Texture2D), false
        );

        opacity = (Texture2D)EditorGUILayout.ObjectField(
            "Opacity", opacity, typeof(Texture2D), false
        );

        GUI.enabled = albedo != null && opacity != null;

        if (GUILayout.Button("Combine Albedo + Opacity"))
        {
            CombineTextures(albedo, opacity, false);
        }

        GUI.enabled = true;
        EditorGUILayout.Space(20);

        GUILayout.Label(
            "Metallic + Roughness",
            EditorStyles.boldLabel
        );

        metallic = (Texture2D)EditorGUILayout.ObjectField(
            "Metallic", metallic, typeof(Texture2D), false
        );

        roughness = (Texture2D)EditorGUILayout.ObjectField(
            "Roughness", roughness, typeof(Texture2D), false
        );

        GUI.enabled = metallic != null && roughness != null;

        if (GUILayout.Button("Combine Metallic + Roughness"))
        {
            CombineTextures(metallic, roughness, true);
        }

        GUI.enabled = true;
    }

    private void CombineTextures(
        Texture2D baseTexture,
        Texture2D maskTexture,
        bool invertMask)
    {
        Texture2D baseCopy = null;
        Texture2D maskCopy = null;
        Texture2D result = null;

        try
        {
            string sourcePath =
                AssetDatabase.GetAssetPath(baseTexture);

            if (string.IsNullOrEmpty(sourcePath))
                throw new Exception("Textura base no valida.");

            int width = baseTexture.width;
            int height = baseTexture.height;

            // Copias legibles sin cambiar import settings
            baseCopy = CreateReadableCopy(
                baseTexture, invertMask
            );

            maskCopy = CreateReadableCopy(
                maskTexture, true
            );

            Color32[] basePixels = baseCopy.GetPixels32();
            Color32[] maskPixels;

            if (maskCopy.width == width &&
                maskCopy.height == height)
            {
                maskPixels = maskCopy.GetPixels32();
            }
            else
            {
                // Redimensionar la mascara mediante GPU
                Texture2D resized = ResizeTexture(
                    maskCopy, width, height
                );

                maskPixels = resized.GetPixels32();
                DestroyImmediate(resized);
            }

            int total = basePixels.Length;
            const int chunkSize = 262144;

            for (int start = 0; start < total;
                 start += chunkSize)
            {
                int end = Mathf.Min(
                    start + chunkSize, total
                );

                for (int i = start; i < end; i++)
                {
                    Color32 pixel = basePixels[i];

                    byte alpha = maskPixels[i].r;

                    if (invertMask)
                    {
                        alpha = (byte)(255 - alpha);

                        // URP Metallic Map:
                        // R = Metallic, A = Smoothness
                        pixel.g = 0;
                        pixel.b = 0;
                    }

                    pixel.a = alpha;
                    basePixels[i] = pixel;
                }

                float progress = (float)end / total;

                EditorUtility.DisplayProgressBar(
                    "Combining Textures",
                    "Processing pixels...",
                    progress
                );
            }

            result = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false,
                invertMask
            );

            result.SetPixels32(basePixels);
            result.Apply(false, false);

            string suffix = invertMask
                ? "_MetallicSmoothness"
                : "_AlbedoOpacity";

            string directory =
                Path.GetDirectoryName(sourcePath);

            string filename =
                Path.GetFileNameWithoutExtension(sourcePath);

            string outputPath =
                AssetDatabase.GenerateUniqueAssetPath(
                    (directory + "/" + filename +
                    suffix + ".png").Replace("\\", "/")
                );

            File.WriteAllBytes(
                outputPath,
                result.EncodeToPNG()
            );

            AssetDatabase.Refresh();

            TextureImporter importer =
                AssetImporter.GetAtPath(outputPath)
                as TextureImporter;

            if (importer != null)
            {
                importer.sRGBTexture = !invertMask;
                importer.alphaSource =
                    TextureImporterAlphaSource.FromInput;

                importer.SaveAndReimport();
            }

            Debug.Log(
                "Texture created successfully: " +
                outputPath
            );

            EditorUtility.DisplayDialog(
                "Success",
                "Texture created:\n" + outputPath,
                "OK"
            );
        }
        catch (Exception e)
        {
            Debug.LogException(e);

            EditorUtility.DisplayDialog(
                "Error", e.Message, "OK"
            );
        }
        finally
        {
            EditorUtility.ClearProgressBar();

            if (baseCopy != null)
                DestroyImmediate(baseCopy);

            if (maskCopy != null)
                DestroyImmediate(maskCopy);

            if (result != null)
                DestroyImmediate(result);
        }
    }

    private static Texture2D CreateReadableCopy(
        Texture2D source,
        bool linear)
    {
        RenderTexture temporary =
            RenderTexture.GetTemporary(
                source.width,
                source.height,
                0,
                RenderTextureFormat.ARGB32,
                linear
                    ? RenderTextureReadWrite.Linear
                    : RenderTextureReadWrite.sRGB
            );

        RenderTexture previous = RenderTexture.active;

        try
        {
            Graphics.Blit(source, temporary);

            RenderTexture.active = temporary;

            Texture2D copy = new Texture2D(
                source.width,
                source.height,
                TextureFormat.RGBA32,
                false,
                linear
            );

            copy.ReadPixels(
                new Rect(
                    0, 0,
                    source.width,
                    source.height
                ),
                0, 0
            );

            copy.Apply(false, false);

            return copy;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
        }
    }

    private static Texture2D ResizeTexture(
        Texture2D source,
        int width,
        int height)
    {
        RenderTexture temporary =
            RenderTexture.GetTemporary(
                width,
                height,
                0,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Linear
            );

        RenderTexture previous = RenderTexture.active;

        try
        {
            Graphics.Blit(source, temporary);

            RenderTexture.active = temporary;

            Texture2D resized = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false,
                true
            );

            resized.ReadPixels(
                new Rect(0, 0, width, height),
                0, 0
            );

            resized.Apply(false, false);

            return resized;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
        }
    }
}
