using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class InputGlyphSet : ScriptableObject
{
    [Tooltip("Which input device family these glyphs represent.")]
    public InputDeviceType deviceType;

    [Tooltip("TMP sprite asset used for inline <sprite> tags in rich text. Optional; if unset, inline prompts fall back to human-readable text.")]
    public TMP_SpriteAsset spriteAsset;

    [Tooltip("The name TMP uses to address the sprite asset in a tag, e.g. <sprite=\"InputGlyphs_Xbox\" name=\"...\">. Defaults to spriteAsset.name when empty.")]
    public string spriteAssetName;

    [Tooltip("Every glyph in this family, keyed by Kenney sprite name.")]
    public List<Entry> entries = new();

    [Serializable]
    public class Entry
    {
        public string glyphName;

        public Sprite sprite;
    }
}
