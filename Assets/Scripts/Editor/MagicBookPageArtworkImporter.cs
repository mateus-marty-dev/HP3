using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Maps reading pages 1-5 to the faces of the first three physical leaves.</summary>
public sealed class MagicBookPageArtworkImporter : AssetPostprocessor
{
    public const string ModelPath = "Assets/GameObjects/Environment/Study_Room/Magic_Book_Pages.fbx";
    public const string AtlasPath = "Assets/Art/Textures/MagicBook_Pages_01_04.png";
    public const string ArtworkMaterialPath = "Assets/Art/Materials/MagicBook_PageArtwork.mat";
    public const string EdgeMaterialPath = "Assets/Art/Materials/MagicBook_PaperEdges.mat";
    public const string GrowthTexturePath = "Assets/Art/Textures/MagicBook_Page03_Wachstum.png";
    public const string SpellTexturePath = "Assets/Art/Textures/MagicBook_Page04_Zauberspruch.png";
    public const string GrowthMaterialPath = "Assets/Art/Materials/MagicBook_Page03_Wachstum.mat";
    public const string SpellMaterialPath = "Assets/Art/Materials/MagicBook_Page04_Zauberspruch.mat";
    public const string BlankMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat";

    // Title, foreword and rules in the reference, without the overview captions.
    static readonly Rect[] Panels =
    {
        new Rect(8, 5, 172, 214),
        new Rect(197, 5, 170, 214),
        new Rect(385, 5, 163, 214)
    };

    public override uint GetVersion() => 3;

    void OnPreprocessTexture()
    {
        bool fullPage = assetPath == GrowthTexturePath || assetPath == SpellTexturePath;
        if (assetPath != AtlasPath && !fullPage) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = fullPage ? 2048 : 1024;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 4;
    }

    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != ModelPath) return;
        // Record dependencies before loading, including assets not yet imported.
        // This keeps a clean import and a later reimport of the book consistent.
        foreach (string path in new[] { ArtworkMaterialPath, EdgeMaterialPath, GrowthMaterialPath, SpellMaterialPath, BlankMaterialPath })
            context.DependsOnArtifact(path);
        var artwork = AssetDatabase.LoadAssetAtPath<Material>(ArtworkMaterialPath);
        var edges = AssetDatabase.LoadAssetAtPath<Material>(EdgeMaterialPath);
        if (!artwork || !edges) return;
        var growth = AssetDatabase.LoadAssetAtPath<Material>(GrowthMaterialPath);
        var spell = AssetDatabase.LoadAssetAtPath<Material>(SpellMaterialPath);
        var blank = AssetDatabase.LoadAssetAtPath<Material>(BlankMaterialPath);

        foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name == "Page_01")
            {
                ApplyArtwork(renderer.sharedMesh, 0, 1, false);
                renderer.sharedMaterials = new[] { artwork, edges };
            }
            else if (renderer.name == "Page_02" && growth)
            {
                // Reading pages 3 and 4: rules on the front, growth on the back.
                ApplyArtwork(renderer.sharedMesh, 2, -1, true);
                renderer.sharedMaterials = new[] { artwork, growth, edges };
            }
            else if (renderer.name == "Page_03" && spell && blank)
            {
                // Reading page 5 faces page 4 after the second page turn.
                ApplyArtwork(renderer.sharedMesh, -1, -1, true);
                renderer.sharedMaterials = new[] { spell, blank, edges };
            }
        }
    }

    static void ApplyArtwork(Mesh mesh, int rectoPanel, int versoPanel, bool splitFaces)
    {
        var sourceUV = mesh.uv;
        if (sourceUV.Length != mesh.vertexCount)
            throw new InvalidOperationException("The magic book page needs its original leaf UVs.");
        var uv = (Vector2[])sourceUV.Clone();
        var artworkTriangles = new List<int>();
        var versoTriangles = new List<int>();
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
            int panelIndex = verso ? versoPanel : rectoPanel;
            bool fullPage = panelIndex < 0;
            Rect panel = fullPage ? new Rect(0, 0, 1, 1) : Panels[panelIndex];
            foreach (int index in new[] { a, b, c })
            {
                int side = verso ? 2 : 1;
                if (sides[index] != 0 && sides[index] != side)
                    throw new InvalidOperationException("The two page faces must have separate UV vertices.");
                sides[index] = side;
                Vector2 original = sourceUV[index];
                float u = verso ? 1f - original.x : original.x;
                uv[index] = fullPage ? new Vector2(u, original.y)
                    : new Vector2((panel.x + u * panel.width) / 738f,
                        1f - (panel.y + (1f - original.y) * panel.height) / 260f);
            }
            (splitFaces && verso ? versoTriangles : artworkTriangles).AddRange(new[] { a, b, c });
        }
        if (rectoCount != 24 || versoCount != 24 || edgeTriangles.Count != 156)
            throw new InvalidOperationException("The magic book leaf topology changed; check artwork mapping before importing.");

        // Keep all positions, normals, skinning and blend-shape frames intact.
        mesh.uv = uv;
        mesh.subMeshCount = splitFaces ? 3 : 2;
        mesh.SetTriangles(artworkTriangles, 0, false);
        if (splitFaces) mesh.SetTriangles(versoTriangles, 1, false);
        mesh.SetTriangles(edgeTriangles, splitFaces ? 2 : 1, false);
    }
}
