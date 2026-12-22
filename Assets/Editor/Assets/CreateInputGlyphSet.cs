using TMPro;
using UnityEditor;
using UnityEngine;

public static class CreateInputGlyphSet
{
    [MenuItem("Assets/Create/Input Glyphs/Glyph Set")]
    private static void Create()
    {
        var asset = ScriptableObject.CreateInstance<InputGlyphSet>();
        var assetName = "InputGlyphSet";

        var selected = Selection.activeObject;
        if (selected is TMP_SpriteAsset spriteAsset)
        {
            asset.spriteAsset = spriteAsset;
            asset.spriteAssetName = spriteAsset.name;

            foreach (var character in spriteAsset.spriteCharacterTable)
            {
                asset.entries.Add(new InputGlyphSet.Entry
                {
                    glyphName = character.name,
                    sprite = spriteAsset.spriteGlyphTable[(int)character.glyphIndex].sprite,
                });
            }

            assetName = "InputGlyphSet_" + (spriteAsset.name.StartsWith("InputGlyphs_")
                ? spriteAsset.name["InputGlyphs_".Length..]
                : spriteAsset.name);
        }

        ProjectWindowUtil.CreateAsset(asset, $"{assetName}.asset");
    }
}
