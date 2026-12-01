#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Visual;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Aplica automaticamente qualquer sprite em Assets/Sprites/Personagens/<Nome>.png
    /// ao prefab correspondente em Assets/Resources/Prefabs/<Nome>.prefab,
    /// ajustando o tamanho para 1x1 (mesmo tamanho do quadrado padrão) e adicionando
    /// a animação de ataque (AnimacaoIdlePersonagem com animarIdle = false).
    /// </summary>
    [InitializeOnLoad]
    public static class AplicadorSpritesPersonagensEditor
    {
        private const string PastaSprites = "Assets/Sprites/Personagens";
        private const string PastaPrefabs = "Assets/Resources/Prefabs";
        private const float PixelsPerUnitPadrao = 256f;

        static AplicadorSpritesPersonagensEditor()
        {
            EditorApplication.delayCall += AplicarTodosSilencioso;
        }

        [MenuItem("Tower Defense/Aplicar Sprites de Personagens")]
        public static void AplicarTodosMenu()
        {
            int atualizados = AplicarTodos();
            EditorUtility.DisplayDialog(
                "Tower Defense",
                $"Sprites de personagens verificados! {atualizados} prefab(s) atualizado(s).",
                "OK");
        }

        private static void AplicarTodosSilencioso()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            AplicarTodos();
        }

        public static int AplicarTodos()
        {
            if (!Directory.Exists(PastaSprites) || !Directory.Exists(PastaPrefabs))
                return 0;

            string[] arquivosPng = Directory.GetFiles(PastaSprites, "*.png", SearchOption.TopDirectoryOnly);
            int atualizados = 0;

            for (int i = 0; i < arquivosPng.Length; i++)
            {
                string caminhoSprite = arquivosPng[i].Replace('\\', '/');
                string nomeBase = Path.GetFileNameWithoutExtension(caminhoSprite);
                string caminhoPrefab = $"{PastaPrefabs}/{nomeBase}.prefab";

                if (!File.Exists(caminhoPrefab))
                    continue;

                ConfigurarImportacaoSprite(caminhoSprite);

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(caminhoSprite);
                if (sprite == null)
                    continue;

                if (AplicarNoPrefab(caminhoPrefab, sprite))
                    atualizados++;
            }

            if (atualizados > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            return atualizados;
        }

        private static void ConfigurarImportacaoSprite(string caminhoSprite)
        {
            var importer = AssetImporter.GetAtPath(caminhoSprite) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(caminhoSprite, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(caminhoSprite) as TextureImporter;
                if (importer == null)
                    return;
            }

            bool alterado = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                alterado = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                alterado = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnitPadrao))
            {
                importer.spritePixelsPerUnit = PixelsPerUnitPadrao;
                alterado = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                alterado = true;
            }

            if (alterado)
                importer.SaveAndReimport();
        }

        private static bool AplicarNoPrefab(string caminhoPrefab, Sprite sprite)
        {
            GameObject conteudo = PrefabUtility.LoadPrefabContents(caminhoPrefab);
            if (conteudo == null)
                return false;

            bool modificado = false;

            try
            {
                var sr = conteudo.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    if (sr.sprite != sprite)
                    {
                        sr.sprite = sprite;
                        modificado = true;
                    }
                    if (sr.color != Color.white)
                    {
                        sr.color = Color.white;
                        modificado = true;
                    }
                }

                var torre = conteudo.GetComponent<Torre>();
                if (torre != null)
                {
                    var soTorre = new SerializedObject(torre);
                    var propCorBase = soTorre.FindProperty("corBase");
                    if (propCorBase != null && propCorBase.colorValue != Color.white)
                    {
                        propCorBase.colorValue = Color.white;
                        soTorre.ApplyModifiedPropertiesWithoutUndo();
                        modificado = true;
                    }
                }

                var anim = conteudo.GetComponent<AnimacaoIdlePersonagem>();
                if (anim == null)
                {
                    anim = conteudo.AddComponent<AnimacaoIdlePersonagem>();
                    modificado = true;
                }

                var soAnim = new SerializedObject(anim);
                var propIdle = soAnim.FindProperty("animarIdle");
                if (propIdle != null && propIdle.boolValue)
                {
                    propIdle.boolValue = false;
                    soAnim.ApplyModifiedPropertiesWithoutUndo();
                    modificado = true;
                }

                if (modificado)
                    PrefabUtility.SaveAsPrefabAsset(conteudo, caminhoPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(conteudo);
            }

            return modificado;
        }
    }
}
#endif
