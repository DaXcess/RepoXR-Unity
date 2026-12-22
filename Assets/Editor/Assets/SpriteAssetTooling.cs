using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.TextCore;
using Object = UnityEngine.Object;

public static class SpriteAssetTooling
{
    private const int MaxSize = 4096;
    private const int Padding = 2;

    [MenuItem("Tools/TextMesh Pro/Create Sprite Asset")]
    private static void BuildFromSprites()
    {
        var folder = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder))
        {
            EditorUtility.DisplayDialog("Select a folder", "Select a folder containing PNG files.", "OK");
            return;
        }

        var paths = Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly)
            .Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
        if (paths.Length == 0)
        {
            Debug.LogError("No PNG files found inside directory");
            return;
        }

        var names = paths.Select(Path.GetFileNameWithoutExtension).ToArray();
        if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Length)
        {
            Debug.LogError("Duplicate image files found in directory");
            return;
        }

        var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        var baseName = Path.GetFileName(folder) + "_TMP";
        var sheetPath = parent + "/" + baseName + ".png";
        var assetPath = parent + "/" + baseName + ".asset";

        var inputs = new List<Texture2D>();
        Texture2D packed = null;
        var previousSelection = Selection.activeObject;

        try
        {
            foreach (var path in paths)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(File.ReadAllBytes(path), false))
                    throw new Exception($"Cannot decode {path}");

                inputs.Add(tex);
            }

            packed = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var uvRects = packed.PackTextures(inputs.ToArray(), Padding, MaxSize, false);
            if (uvRects.Length != inputs.Count) throw new Exception("Texture packing failed");

            var spriteRects = new SpriteRect[inputs.Count];
            var oldImporter = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            var oldRects = new Dictionary<string, GUID>(StringComparer.Ordinal);
            if (oldImporter != null)
            {
                var oldFactory = new SpriteDataProviderFactories();
                oldFactory.Init();
                var oldProvider = oldFactory.GetSpriteEditorDataProviderFromObject(oldImporter);
                if (oldProvider != null)
                    foreach (var r in oldProvider.GetSpriteRects())
                        oldRects[r.name] = r.spriteID;
            }

            for (var i = 0; i < inputs.Count; i++)
            {
                var uv = uvRects[i];
                var rect = new Rect(Mathf.RoundToInt(uv.x * packed.width), Mathf.RoundToInt(uv.y * packed.height),
                    Mathf.RoundToInt(uv.width * packed.width), Mathf.RoundToInt(uv.height * packed.height));
                if (rect.width < inputs[i].width || rect.height < inputs[i].height)
                    throw new Exception("Inputs do not fit max size");
                spriteRects[i] = new SpriteRect
                {
                    name = names[i],
                    spriteID = oldRects.TryGetValue(names[i], out var id) ? id : GUID.Generate(),
                    rect = rect,
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                };
            }

            File.WriteAllBytes(sheetPath, packed.EncodeToPNG());
            AssetDatabase.ImportAsset(sheetPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(sheetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = MaxSize;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null)
                throw new Exception("2D Sprite data provider unavailable");

            provider.InitSpriteEditorDataProvider();
            provider.SetSpriteRects(spriteRects);

            var ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (ids != null)
                ids.SetNameFileIdPairs(spriteRects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));

            provider.Apply();
            importer.SaveAndReimport();

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>()
                .ToDictionary(s => s.name, StringComparer.Ordinal);
            foreach (var name in names)
                if (!sprites.ContainsKey(name))
                    throw new Exception($"Sprite subasset missing: {name}");

            var asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(assetPath);
            if (asset == null)
            {
                var before = new HashSet<string>(AssetDatabase.FindAssets("t:TMP_SpriteAsset"));
                Selection.activeObject = texture;
                if (!EditorApplication.ExecuteMenuItem("Assets/Create/TextMeshPro/Sprite Asset"))
                    throw new Exception("TMP's Sprite Asset creation menu is unavailable");
                var created = AssetDatabase.FindAssets("t:TMP_SpriteAsset").Where(g => !before.Contains(g))
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.StartsWith(parent + "/", StringComparison.Ordinal))
                    .ToArray();
                if (created.Length != 1)
                    throw new Exception("Could not locate newly created TMP asset.");
                if (!string.Equals(created[0], assetPath, StringComparison.Ordinal))
                {
                    var error = AssetDatabase.MoveAsset(created[0], assetPath);
                    if (!string.IsNullOrEmpty(error)) throw new Exception(error);
                }

                asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(assetPath);
            }

            if (asset == null || string.IsNullOrEmpty(asset.version))
                throw new Exception("Missing valid TMP Sprite Asset");

            asset.spriteSheet = texture;
            asset.spriteGlyphTable.Clear();
            asset.spriteCharacterTable.Clear();

            for (var i = 0; i < names.Length; i++)
            {
                var s = sprites[names[i]];
                var rect = s.rect;
                var glyph = new TMP_SpriteGlyph
                {
                    index = (uint)i,
                    glyphRect = new GlyphRect(rect),
                    metrics =
                        new GlyphMetrics(rect.width, rect.height, -s.pivot.x, rect.height - s.pivot.y, rect.width),
                    scale = 1,
                    sprite = s
                };
                asset.spriteGlyphTable.Add(glyph);
                asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, glyph)
                {
                    name = names[i],
                    scale = 1
                });
            }

            if (asset.material != null)
            {
                asset.material.SetTexture("_MainTex", texture);
                EditorUtility.SetDirty(asset.material);
            }

            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            foreach (var t in inputs)
                Object.DestroyImmediate(t);
            if (packed != null)
                Object.DestroyImmediate(packed);

            if (Selection.activeObject is not TMP_SpriteAsset) Selection.activeObject = previousSelection;
        }
    }
}
