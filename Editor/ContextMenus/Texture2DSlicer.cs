#if DEVELOPMENT_TOOLS_EDITOR_UNITY_2D_SPRITE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DevelopmentEssentials.Editor.Extensions.Unity;
using DevelopmentEssentials.Editor.Helpers.Unity;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.Helpers;
using DevelopmentTools.Editor.Settings;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using EngineSettings = DevelopmentTools.Settings.EngineSettings;

namespace DevelopmentTools.Editor.ContextMenus {

    public static class Texture2DSlicer {

        private const int    tilesetTileSize  = 16;
        private const int    maxSpritesPerRow = 10;

        [MenuItem(EngineSettings.MenuAssetsPath + "Slice/Set Pivots")]
        private static void SetPivotsOnSelectedTextures() {
            float x, y;

            GenericDialogEditorWindow.Show("Set Pivots", new() { new(nameof(x), 0f), new(nameof(y), 0f) }, dict => {
                x = (float) dict[nameof(x)];
                y = (float) dict[nameof(y)];

                AssetDatabaseHelper.BulkEditFilteredSelection<Texture2D>(t => {
                    foreach (Texture2D texture in t) {
                        SpriteDataProviderFactories factory = new();
                        factory.Init();
                        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(texture);
                        dataProvider.InitSpriteEditorDataProvider();

                        SpriteRect[] sprites = dataProvider.GetSpriteRects();

                        foreach (SpriteRect sprite in sprites) {
                            sprite.alignment = SpriteAlignment.Custom;
                            sprite.pivot = new(
                                x < 1f ? x : x / sprite.rect.width,
                                y < 1f ? y : y / sprite.rect.height);
                        }

                        dataProvider.SetSpriteRects(sprites);
                        dataProvider.Apply();

                        AssetImporter importer = (AssetImporter) dataProvider.targetObject;
                        importer.SaveAndReimport();
                    }
                }, SelectionMode.DeepAssets);
            });
        }

        [MenuItem(EngineSettings.MenuAssetsPath + "Slice/Slice by Count")]
        private static void SliceSelectedTexturesByCount() {
            const string slicesLabel      = "Slices";
            // const string fromBiggestLabel = "From Biggest";

            GenericDialogEditorWindow.Show("Set Pivots", new() {
                new(slicesLabel, Vector2Int.one, v2i => ((Vector2Int) v2i).x >= 1 && ((Vector2Int) v2i).y >= 1, _ => "Slices count must be greater than 0 on both axes")/*, new(fromBiggestLabel, false, "true = ", Selection.objects.OfType<Texture2D>().Count(o => o.Is<Texture2D>()) > 1)*/
            }, dict => {
                Vector2Int slices = (Vector2Int) dict[slicesLabel];
                // bool       fromBiggest = (bool) dict[fromBiggestLabel];

                SliceSelectedTextures(texture2D => CreateLeftToRightBottomToTopSlices(texture2D, slices));
            });
        }

        [MenuItem(EngineSettings.MenuAssetsPath + "Slice/Slice by Count", true)]
        private static bool SliceSelectedTexturesByCountValidation() => Selection.GetFiltered<Texture2D>(SelectionMode.DeepAssets).Any();

        [MenuItem(EngineSettings.MenuAssetsPath + "Slice/Tilesets x16")]
        private static void SliceSelectedTilesets16() {
            SliceSelectedTextures(texture2D => {
                if (texture2D.name.EndsWith("Tileset"))
                    return CreateTilesetSlices(texture2D);

                Debug.LogError($"{texture2D.name} does not end with \"Tileset\"");
                return null;
            });
        }

        [MenuItem(EngineSettings.MenuAssetsPath + "Slice/Textures 10 columns max")] // for sunnyside asset pack
        private static void SliceSelectedTextures10ColumnsMax() {
            SliceSelectedTextures(texture2D => {
                Match match = Regex.Match(texture2D.name, @"(\d+)(?!.*\d)");

                if (!match.Success || !int.TryParse(match.Value, out int sliceCount))
                    return null;

                return CreateLeftToRightBottomToTopSlices(texture2D, sliceCount);
            });
        }

        // HELPERS ------------

        private static void SliceSelectedTextures(Func<Texture2D, SpriteRect[]> slices) =>
            AssetDatabaseHelper.BulkEditFilteredSelectionIndividually<Texture2D>(t => ApplySpriteEngineSettings(t, slices.InvokeSafe(t)));

        private static void ApplySpriteEngineSettings(Texture2D texture, SpriteRect[] referenceSlices) {
            if (referenceSlices == null)
                return;

            TextureImporter importer = texture.LoadAssetImporter<TextureImporter>();

            if (!importer)
                return;

            importer.spriteImportMode = SpriteImportMode.Multiple;

            ISpriteEditorDataProvider dataProvider = new SpriteDataProviderFactories().GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                return;

            Undo.RegisterImporterUndo(importer.assetPath, $"Auto Slice {texture.name}");

            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(referenceSlices);
            dataProvider.Apply();

            AssetDatabase.ForceReserializeAssets(importer.assetPath.Array());
        }

        private static SpriteRect[] CreateTilesetSlices(Texture2D texture) {
            List<SpriteRect> newRects = new();

            int i = 0;

            for (int y = texture.height / tilesetTileSize - 1; y >= 0; y--)
            for (int x = 0; x < texture.width / tilesetTileSize; x++)
                newRects.Add(new() {
                    name = $"{i++}",
                    rect = new(x * tilesetTileSize, y * tilesetTileSize, tilesetTileSize, tilesetTileSize)
                });

            return newRects.ToArray();
        }

        private static SpriteRect[] CreateLeftToRightBottomToTopSlices(Texture2D texture, int sliceCount) =>
            CreateLeftToRightBottomToTopSlices(texture, new Vector2Int(maxSpritesPerRow, sliceCount));

        private static SpriteRect[] CreateLeftToRightBottomToTopSlices(Texture2D texture, Vector2Int slices) {
            List<SpriteRect> newRects = new();

            int w = texture.width / slices.x;
            int h = texture.height / slices.y;

            for (int x = 0; x < slices.x; x++)
            for (int y = 0; y < slices.y; y++) {
                newRects.Add(new() {
                    name = $"{x}{y}",
                    rect = new(x * w, y * h, w, h)
                });
            }

            return newRects.ToArray();
        }

    }

}
#endif