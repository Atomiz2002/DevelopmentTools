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
                        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(texture.LoadAssetImporter<TextureImporter>());
                        if (dataProvider == null)
                            continue;

                        dataProvider.InitSpriteEditorDataProvider();

                        SpriteRect[] sprites = dataProvider.GetSpriteRects();

                        foreach (SpriteRect sprite in sprites) {
                            sprite.alignment = SpriteAlignment.Custom;
                            sprite.pivot = new(
                                x <= 1f ? x : x / sprite.rect.width,
                                y <= 1f ? y : y / sprite.rect.height); // <= 1: normalized, otherwise pixels
                        }

                        dataProvider.SetSpriteRects(sprites);
                        dataProvider.Apply();

                        if (dataProvider.targetObject is AssetImporter importer)
                            importer.SaveAndReimport();
                    }
                }, SelectionMode.DeepAssets);
            });
        }

        [MenuItem(EngineSettings.MenuAssetsPath + "Slice/Slice by Count")]
        private static void SliceSelectedTexturesByCount() {
            const string slicesLabel      = "Slices";
            // const string fromBiggestLabel = "From Biggest";

            GenericDialogEditorWindow.Show("Slice by Count", new() {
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

            Undo.RegisterImporterUndo(importer.assetPath, $"Auto Slice {texture.name}");

            importer.spriteImportMode = SpriteImportMode.Multiple;

            SpriteDataProviderFactories factory = new();
            factory.Init();

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                return;

            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(referenceSlices);
            dataProvider.Apply();

            importer.SaveAndReimport();
        }

        private static SpriteRect[] CreateTilesetSlices(Texture2D texture) {
            List<SpriteRect> newRects = new();

            int i = 0;

            for (int y = texture.height / tilesetTileSize - 1; y >= 0; y--)
            for (int x = 0; x < texture.width / tilesetTileSize; x++)
                newRects.Add(new() {
                    name = $"{texture.name}_{i++}",
                    rect = new(x * tilesetTileSize, y * tilesetTileSize, tilesetTileSize, tilesetTileSize)
                });

            return newRects.ToArray();
        }

        /// <paramref name="sliceCount"/> frames, max <see cref="maxSpritesPerRow"/> per row, reading order (top-left first)
        private static SpriteRect[] CreateLeftToRightBottomToTopSlices(Texture2D texture, int sliceCount) {
            if (sliceCount < 1)
                return null;

            int columns = Mathf.Min(sliceCount, maxSpritesPerRow);
            int rows    = Mathf.CeilToInt(sliceCount / (float) columns);

            return CreateGridSlices(texture, new(columns, rows), sliceCount);
        }

        private static SpriteRect[] CreateLeftToRightBottomToTopSlices(Texture2D texture, Vector2Int slices) =>
            CreateGridSlices(texture, slices, slices.x * slices.y);

        private static SpriteRect[] CreateGridSlices(Texture2D texture, Vector2Int slices, int count) {
            if (!texture || slices.x < 1 || slices.y < 1)
                return null;

            int w = texture.width / slices.x;
            int h = texture.height / slices.y;

            if (w < 1 || h < 1) {
                Debug.LogError($"{texture.name}: too many slices for {texture.width}x{texture.height}");
                return null;
            }

            List<SpriteRect> newRects = new();
            int              i        = 0;

            for (int row = 0; row < slices.y && i < count; row++)
            for (int column = 0; column < slices.x && i < count; column++)
                newRects.Add(new() {
                    name = $"{texture.name}_{i++}", // unique (x,y concatenation collided: 1,11 vs 11,1)
                    rect = new(column * w, texture.height - (row + 1) * h, w, h)
                });

            return newRects.ToArray();
        }

    }

}
#endif