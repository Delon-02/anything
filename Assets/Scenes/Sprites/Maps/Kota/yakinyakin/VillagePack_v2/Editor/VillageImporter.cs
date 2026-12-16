using System.IO;
using UnityEditor;
using UnityEngine;

// Letakkan seluruh folder di Assets/VillagePack/ SEBELUM script ini dikompilasi,
// atau klik kanan folder > Reimport setelahnya.
public class VillageImporter : AssetPostprocessor
{
    const string Root = "Assets/VillagePack/";
    const float PPU = 32f;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root) || assetPath.Contains("/Documentation/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = PPU;
        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.npotScale = TextureImporterNPOTScale.None;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;

        bool standing = assetPath.Contains("/Buildings/") || assetPath.Contains("/Props/") || assetPath.Contains("/Nature/");
        var s = new TextureImporterSettings();
        t.ReadTextureSettings(s);
        s.spriteAlignment = (int)(standing ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
        t.SetTextureSettings(s);
    }

    [System.Serializable] class Item { public string name, file, method; public int x, y, w, h; }
    [System.Serializable] class Manifest { public int[] source_size; public Item[] assets; }

    [MenuItem("Tools/Village/Susun Objek Sesuai Posisi Asli")]
    static void Build()
    {
        var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "Documentation/manifest.json"));
        var parent = new GameObject("Village").transform;
        foreach (var a in m.assets)
        {
            if (a.method == "rect-crop") continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + a.file);
            if (sprite == null) continue;
            var go = new GameObject(a.name);
            go.transform.SetParent(parent);
            bool standing = !a.file.StartsWith("Ground/");
            float py = standing ? m.source_size[1] - (a.y + a.h) : m.source_size[1] - (a.y + a.h / 2f);
            go.transform.position = new Vector3((a.x + a.w / 2f) / PPU, py / PPU, 0);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = standing ? a.y + a.h : -10000;
        }
    }
}
