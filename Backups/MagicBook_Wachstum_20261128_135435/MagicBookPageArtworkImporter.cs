using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Places the four supplied illustrations on the first two physical leaves.</summary>
public sealed class MagicBookPageArtworkImporter : AssetPostprocessor
{
    public const string ModelPath = "Assets/GameObjects/Environment/Study_Room/Magic_Book_Pages.fbx";
    public const string AtlasPath = "Assets/Art/Textures/MagicBook_Pages_01_04.png";
    public const string ArtworkMaterialPath = "Assets/Art/Materials/MagicBook_PageArtwork.mat";
    public const string EdgeMaterialPath = "Assets/Art/Materials/MagicBook_PaperEdges.mat";

    // Pixel rectangles in the original 738 x 260 reference. The captions below
    // the parchment panels are intentionally outside these UV rectangles.
    static readonly Rect[] Panels =
    {
        new Rect(8, 5, 172, 214),
        new Rect(197, 5, 170, 214),
        new Rect(385, 5, 163, 214),
        new Rect(565, 5, 163, 214)
    };

    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (assetPath != AtlasPath) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 1024;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 4;
    }

    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != ModelPath) return;
        var artwork = AssetDatabase.LoadAssetAtPath<Material>(ArtworkMaterialPath);
        var edges = AssetDatabase.LoadAssetAtPath<Material>(EdgeMaterialPath);
        if (!artwork || !edges) return;

        foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            int firstPanel;
            if (renderer.name == "Page_01") firstPanel = 0;
            else if (renderer.name == "Page_02") firstPanel = 2;
            else continue;
            ApplyArtwork(renderer.sharedMesh, firstPanel);
            renderer.sharedMaterials = new[] { artwork, edges };
        }
    }

    static void ApplyArtwork(Mesh mesh, int firstPanel)
    {
        var sourceUV = mesh.uv;
        if (sourceUV.Length != mesh.vertexCount)
            throw new InvalidOperationException("The magic book page needs its original leaf UVs.");
        var uv = (Vector2[])sourceUV.Clone();
        var artworkTriangles = new List<int>();
        var edgeTriangles = new List<int>();
        var sides = new int[mesh.vertexCount];
        var triangles = mesh.triangles;
        int rectoCount = 0, versoCount = 0;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            Vector2 ab = sourceUV[b] - sourceUV[a], ac = sourceUV[c] - sourceUV[a];
            float area = ab.x * ac.y - ab.y * ac.x;
            // The existing UVs run from the hinge to the fore edge and from
            // foot to head. Thin edge faces have zero UV area. The two shells
            // have opposite UV winding and distinct vertices.
            if (Mathf.Abs(area) < 0.00001f)
            {
                edgeTriangles.AddRange(new[] { a, b, c });
                continue;
            }
            bool verso = area > 0f;
            if (verso) versoCount++; else rectoCount++;
            Rect panel = Panels[firstPanel + (verso ? 1 : 0)];
            foreach (int index in new[] { a, b, c })
            {
                int side = verso ? 2 : 1;
                if (sides[index] != 0 && sides[index] != side)
                    throw new InvalidOperationException("The two page faces must have separate UV vertices.");
                sides[index] = side;
                Vector2 original = sourceUV[index];
                float u = verso ? 1f - original.x : original.x;
                uv[index] = new Vector2((panel.x + u * panel.width) / 738f,
                    1f - (panel.y + (1f - original.y) * panel.height) / 260f);
            }
            artworkTriangles.AddRange(new[] { a, b, c });
        }
        if (rectoCount != 24 || versoCount != 24 || edgeTriangles.Count != 156)
            throw new InvalidOperationException("The magic book leaf topology changed; check artwork mapping before importing.");

        // Keep all positions, normals, skinning and blend-shape frames intact.
        mesh.uv = uv;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(artworkTriangles, 0, false);
        mesh.SetTriangles(edgeTriangles, 1, false);
    }
}
