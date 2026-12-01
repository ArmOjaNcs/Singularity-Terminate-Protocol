using System.IO;
using UnityEditor;
using UnityEngine;

namespace EditorTools
{
    public class SpriteExporter
    {
        [MenuItem("Assets/Export Selected Sprite to PNG", false, 10)]
        public static void SaveSpriteToPNG()
        {
            if (Selection.activeObject is not Sprite sprite)
            {
                Debug.LogError("Выберите отдельный кадр в Sprite Sheet, раскрыв его в окне Project.");
                return;
            }

            Texture2D texture = sprite.texture;
            string assetPath = AssetDatabase.GetAssetPath(texture);
            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
            {
                Debug.LogError($"Импортёр текстуры не найден: {assetPath}", sprite);
                return;
            }

            string path = EditorUtility.SaveFilePanel("Сохранить спрайт", "", sprite.name + ".png", "png");
            if (string.IsNullOrEmpty(path))
                return;

            Rect rect = sprite.rect;
            bool restoreReadability = !importer.isReadable;
            try
            {
                if (restoreReadability)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                    texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                }

                File.WriteAllBytes(path, EncodeSprite(texture, rect));
                AssetDatabase.Refresh();
            }
            finally
            {
                if (restoreReadability)
                {
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }
            }
        }

        private static byte[] EncodeSprite(Texture2D texture, Rect rect)
        {
            int width = Mathf.RoundToInt(rect.width);
            int height = Mathf.RoundToInt(rect.height);
            int sourceX = Mathf.RoundToInt(rect.x);
            int sourceY = Mathf.RoundToInt(rect.y);

            var croppedTexture = new Texture2D(width, height);
            try
            {
                croppedTexture.SetPixels(texture.GetPixels(sourceX, sourceY, width, height));
                croppedTexture.Apply();
                return croppedTexture.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(croppedTexture);
            }
        }
    }
}
