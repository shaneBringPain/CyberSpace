using UnityEngine;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using System.Collections.Generic;

/// <summary>
/// One-shot setup: slices Player1.png sprite sheet and assigns frame 0 to PlayerCharacter.
/// Run via CyberSpace/Setup Player Sprite menu.
/// </summary>
public static class PlayerSpriteSetup
{
    private const string SpritePath = "Assets/_Project/Art/Characters/Player1.png";
    private const int Cols = 3;
    private const int Rows = 2;

    [MenuItem("CyberSpace/Setup Player Sprite")]
    public static void Run()
    {
        // 1. Configure importer
        var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[PlayerSpriteSetup] Cannot find importer at {SpritePath}. Did you copy the file?");
            return;
        }

        importer.textureType         = TextureImporterType.Sprite;
        importer.spriteImportMode    = SpriteImportMode.Multiple;
        importer.filterMode          = FilterMode.Point;
        importer.textureCompression  = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled       = false;

        // Load texture to get actual pixel dimensions
        var tex  = AssetDatabase.LoadAssetAtPath<Texture2D>(SpritePath);
        int texW = (tex != null) ? tex.width  : 1024;
        int texH = (tex != null) ? tex.height : 1024;

        int cellW = texW / Cols;   // 341
        int cellH = texH / Rows;   // 512
        float ppu = cellH;         // 1 world unit = 1 cell height

        importer.spritePixelsPerUnit = ppu;

        // 2. Slice into grid via SpriteDataProvider API
        var factory  = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        string[] names = { "idle_front", "walk_side1", "walk_back",
                           "walk_side2",  "walk_side3", "laptop" };

        var rects = new List<SpriteRect>();
        for (int row = 0; row < Rows; row++)
        {
            for (int col = 0; col < Cols; col++)
            {
                int idx = row * Cols + col;
                int x   = col * cellW;
                int y   = texH - (row + 1) * cellH; // flip y (Unity y=0 at bottom)

                var sr = new SpriteRect
                {
                    name      = names[idx],
                    rect      = new Rect(x, y, cellW, cellH),
                    pivot     = new Vector2(0.5f, 0f),
                    border    = Vector4.zero,
                    alignment = SpriteAlignment.BottomCenter,
                    spriteID  = GUID.Generate(),
                };
                rects.Add(sr);
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
        AssetDatabase.Refresh();
        Debug.Log($"[PlayerSpriteSetup] Sliced {rects.Count} sprites ({cellW}x{cellH}px, PPU={ppu}).");

        // 3. Assign idle_front to PlayerCharacter
        ApplyToScene();
    }

    private static void ApplyToScene()
    {
        // Find the idle_front sub-sprite
        var allAssets = AssetDatabase.LoadAllAssetsAtPath(SpritePath);
        Sprite idleSprite = null;
        foreach (var obj in allAssets)
        {
            if (obj is Sprite s && s.name == "idle_front")
            {
                idleSprite = s;
                break;
            }
        }

        if (idleSprite == null)
        {
            Debug.LogError("[PlayerSpriteSetup] 'idle_front' sub-sprite not found after import.");
            return;
        }

        var go = GameObject.Find("PlayerCharacter");
        if (go == null)
        {
            Debug.LogError("[PlayerSpriteSetup] PlayerCharacter not found. Open Tutorial scene first.");
            return;
        }

        // Load all 6 sprites in sheet order
        string[] frameNames = { "idle_front", "walk_side1", "walk_back",
                                "walk_side2",  "walk_side3", "laptop" };
        var spriteList = new Sprite[frameNames.Length];
        foreach (var obj in allAssets)
        {
            if (obj is Sprite s)
            {
                int idx = System.Array.IndexOf(frameNames, s.name);
                if (idx >= 0) spriteList[idx] = s;
            }
        }

        // Apply sprite
        var renderer = go.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = go.AddComponent<SpriteRenderer>();

        renderer.sprite       = idleSprite;
        renderer.color        = Color.white;
        renderer.sortingOrder = 10;

        // Remove PlaceholderSprites
        var placeholder = go.GetComponent<PlaceholderSprites>();
        if (placeholder != null)
        {
            Object.DestroyImmediate(placeholder);
            Debug.Log("[PlayerSpriteSetup] Removed PlaceholderSprites.");
        }

        // Wire ShipInteriorController fields
        var ctrl = go.GetComponent<ShipInteriorController>();
        if (ctrl != null)
        {
            var so = new SerializedObject(ctrl);

            var rendProp = so.FindProperty("characterRenderer");
            if (rendProp != null) rendProp.objectReferenceValue = renderer;

            var spriteProp = so.FindProperty("sprites");
            if (spriteProp != null)
            {
                spriteProp.arraySize = spriteList.Length;
                for (int i = 0; i < spriteList.Length; i++)
                    spriteProp.GetArrayElementAtIndex(i).objectReferenceValue = spriteList[i];
            }

            so.ApplyModifiedProperties();
            Debug.Log($"[PlayerSpriteSetup] Wired {spriteList.Length} animation frames.");
        }

        // Scale character to ~2.0 world units tall
        float targetHeight = 2.0f;
        float scale = targetHeight * idleSprite.pixelsPerUnit / idleSprite.rect.height;
        go.transform.localScale = new Vector3(scale, scale, 1f);

        EditorUtility.SetDirty(go);
        Debug.Log($"[PlayerSpriteSetup] Applied idle_front to PlayerCharacter (scale={scale:F3}).");
    }
}
