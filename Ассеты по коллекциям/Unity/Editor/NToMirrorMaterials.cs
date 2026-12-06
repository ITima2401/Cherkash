using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class NToMirrorMaterials
{
    private const string Menu = "Tools/NTo/Apply Mirror Materials";

    [MenuItem(Menu, true)]
    private static bool CanApply()
    {
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        return AssetImporter.GetAtPath(path) is ModelImporter
            && Path.GetFileNameWithoutExtension(path) == "Зеркало";
    }

    [MenuItem(Menu)]
    private static void Apply()
    {
        string modelPath = AssetDatabase.GetAssetPath(Selection.activeObject);
        var model = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        string directory = Path.GetDirectoryName(modelPath).Replace('\\', '/');
        string maps = directory + "/Зеркало.fbm";
        RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
        string pipelineName = pipeline == null ? "" : pipeline.GetType().Name;
        bool hdrp = pipelineName.Contains("HDRenderPipeline");
        string shaderName = pipeline == null ? "Standard" : hdrp ? "HDRP/Lit" : "Universal Render Pipeline/Lit";
        Shader shader = Shader.Find(shaderName);
        if (shader == null || !shader.isSupported)
        {
            Debug.LogError("NTo: a supported mirror Lit shader was not found for this render pipeline.");
            return;
        }

        string[] names = { "Mirror_Stand", "Mirror_Frame", "Mirror_Glass" };
        string[] prefixes = { "01-01", "02-01", "02-02" };
        try
        {
            var baseMaps = new Texture2D[names.Length];
            var masks = new Texture2D[names.Length];
            var normals = new Texture2D[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string prefix = maps + "/" + prefixes[i];
                baseMaps[i] = LoadMap(prefix + "_BaseColor.png", false, true, false);
                masks[i] = LoadMap(prefix + "_MetallicSmoothness.png", false, false, true);
                if (i < 2)
                    normals[i] = LoadMap(prefix + "_Normal.png", true, false, false);
            }

            string materials = directory + "/Mirror Materials";
            if (!AssetDatabase.IsValidFolder(materials))
                AssetDatabase.CreateFolder(directory, "Mirror Materials");

            for (int i = 0; i < names.Length; i++)
            {
                string path = materials + "/" + names[i] + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader) { name = names[i] };
                    AssetDatabase.CreateAsset(material, path);
                }
                else
                    material.shader = shader;

                foreach (string field in new[] { "_BaseMap", "_BaseColorMap", "_MainTex" })
                    PutTexture(material, field, baseMaps[i]);
                foreach (string field in new[] { "_BaseColor", "_Color" })
                    if (material.HasProperty(field)) material.SetColor(field, Color.white);
                PutTexture(material, hdrp ? "_MaskMap" : "_MetallicGlossMap", masks[i]);
                PutTexture(material, hdrp ? "_NormalMap" : "_BumpMap", normals[i]);
                material.EnableKeyword(hdrp ? "_MASKMAP" : "_METALLICGLOSSMAP");
                if (!hdrp) material.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (normals[i] != null) material.EnableKeyword("_NORMALMAP");
                else material.DisableKeyword("_NORMALMAP");
                if (hdrp && normals[i] != null) material.EnableKeyword("_NORMALMAP_TANGENT_SPACE");

                PutFloat(material, "_WorkflowMode", 1f);
                PutFloat(material, "_Metallic", 1f);
                PutFloat(material, "_Smoothness", 1f);
                PutFloat(material, "_GlossMapScale", 1f);
                PutFloat(material, "_SmoothnessTextureChannel", 0f);
                PutFloat(material, "_EnvironmentReflections", 1f);
                PutFloat(material, "_GlossyReflections", 1f);
                PutFloat(material, "_MetallicRemapMin", 0f);
                PutFloat(material, "_MetallicRemapMax", 1f);
                PutFloat(material, "_SmoothnessRemapMin", 0f);
                PutFloat(material, "_SmoothnessRemapMax", 1f);
                material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                material.DisableKeyword("_GLOSSYREFLECTIONS_OFF");
                EditorUtility.SetDirty(material);
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), names[i]), material);
            }
            AssetDatabase.SaveAssets();
            model.importNormals = ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.CalculateMikk;
            model.SaveAndReimport();
            Debug.Log("NTo: the mirror glass, frame and stand now use their Unity textures.");
        }
        catch (InvalidOperationException failure)
        {
            Debug.LogError(failure.Message);
        }
    }

    private static Texture2D LoadMap(string path, bool normal, bool srgb, bool packed)
    {
        var asset = AssetImporter.GetAtPath(path) as TextureImporter;
        if (asset == null)
            throw new InvalidOperationException("NTo: texture not found at " + path);
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool changed = asset.textureType != type || asset.sRGBTexture != srgb;
        asset.textureType = type;
        asset.sRGBTexture = srgb;
        if (packed)
        {
            changed |= asset.alphaSource != TextureImporterAlphaSource.FromInput
                       || asset.alphaIsTransparency
                       || asset.textureCompression != TextureImporterCompression.Uncompressed;
            asset.alphaSource = TextureImporterAlphaSource.FromInput;
            asset.alphaIsTransparency = false;
            asset.textureCompression = TextureImporterCompression.Uncompressed;
        }
        if (changed) asset.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null)
            throw new InvalidOperationException("NTo: could not load texture at " + path);
        return texture;
    }

    private static void PutTexture(Material m, string key, Texture texture)
    {
        if (m.HasProperty(key)) m.SetTexture(key, texture);
    }

    private static void PutFloat(Material m, string key, float value)
    {
        if (m.HasProperty(key)) m.SetFloat(key, value);
    }
}
