using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
#if UNITY_EDITOR
using UnityEditor;

public static class FontSettingsToTMP
{
    [MenuItem("Assets/Convertir fontsettings a TMP")]
    static void Convert()
    {
        var font = Selection.activeObject as Font;
        if (font == null || font.material == null || font.characterInfo.Length == 0)
        {
            Debug.LogError("Selecciona un .fontsettings con material y caracteres.");
            return;
        }

        var tex = (Texture2D)font.material.mainTexture;
        var chars = font.characterInfo;

        int baseline = chars.Min(c => c.minY);
        int ascender = chars.Max(c => c.maxY) - baseline;

        var asset = ScriptableObject.CreateInstance<TMP_FontAsset>();

        // Sin versión, TMP intenta "actualizar" el asset y lo rompe
        /*var so = new SerializedObject(asset);
        so.FindProperty("m_Version").stringValue = "1.1.0";
        so.FindProperty("m_AtlasWidth").intValue = tex.width;
        so.FindProperty("m_AtlasHeight").intValue = tex.height;
        so.ApplyModifiedPropertiesWithoutUndo();*/

        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        asset.atlasTextures = new[] { tex };

        var face = new FaceInfo();
        face.pointSize = ascender;
        face.scale = 1f;
        face.lineHeight = Mathf.Max(font.lineHeight, ascender);
        face.ascentLine = ascender;
        face.capLine = ascender;
        face.meanLine = ascender / 2f;
        face.baseline = 0;
        face.descentLine = 0;
        face.tabWidth = ascender;
        asset.faceInfo = face;

        uint index = 1;
        foreach (var c in chars)
        {
            Vector2 a = c.uvBottomLeft, b = c.uvTopRight;
            var rect = new GlyphRect(
                Mathf.RoundToInt(Mathf.Min(a.x, b.x) * tex.width),
                Mathf.RoundToInt(Mathf.Min(a.y, b.y) * tex.height),
                Mathf.RoundToInt(Mathf.Abs(b.x - a.x) * tex.width),
                Mathf.RoundToInt(Mathf.Abs(b.y - a.y) * tex.height));

            var metrics = new GlyphMetrics(
                c.maxX - c.minX, c.maxY - c.minY,
                c.minX, c.maxY - baseline, c.advance);

            var glyph = new Glyph(index++, metrics, rect, 1f, 0);
            asset.glyphTable.Add(glyph);
            asset.characterTable.Add(new TMP_Character((uint)c.index, glyph));
        }

        // Añade el espacio si la fuente no lo tiene
        if (!chars.Any(c => c.index == 32))
        {
            var space = new Glyph(index, new GlyphMetrics(0, 0, 0, 0, ascender / 2f),
                                  new GlyphRect(0, 0, 0, 0), 1f, 0);
            asset.glyphTable.Add(space);
            asset.characterTable.Add(new TMP_Character(32, space));
        }

        var mat = new Material(Shader.Find("TextMeshPro/Sprite"));
        mat.name = font.name + " Material";
        mat.mainTexture = tex;
        asset.material = mat;

        // Sin versión, TMP intenta "actualizar" el asset y lo rompe.
        // Va aquí porque al aplicar se valida el asset y necesita el material.
        var so = new SerializedObject(asset);
        so.FindProperty("m_Version").stringValue = "1.1.0";
        so.FindProperty("m_AtlasWidth").intValue = tex.width;
        so.FindProperty("m_AtlasHeight").intValue = tex.height;
        so.ApplyModifiedPropertiesWithoutUndo();

        string path = AssetDatabase.GetAssetPath(font);
        path = path.Substring(0, path.LastIndexOf('.')) + " TMP.asset";
        path = AssetDatabase.GenerateUniqueAssetPath(path);

        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.AddObjectToAsset(mat, asset);
        asset.ReadFontAssetDefinition();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        Debug.Log("Creado: " + path);
    }
}
#endif
