#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Sistemas;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Gera automaticamente os prefabs dos 3 personagens secretos (Fernanda, SkullKid e TungTungTungSahur)
    /// em Assets/Resources/Prefabs/ com a série "PERSONAGEM SECRETA" e configura a Lua em Resources/Sprites/.
    /// </summary>
    [InitializeOnLoad]
    public static class GeradorPersonagensSecretosEditor
    {
        private const string PastaPrefabs = "Assets/Resources/Prefabs";
        private const string PastaSprites = "Assets/Sprites/Personagens";
        private const string CaminhoLuaResources = "Assets/Resources/Sprites/LuaMajora.png";

        static GeradorPersonagensSecretosEditor()
        {
            EditorApplication.delayCall += GarantirPersonagensSecretos;
        }

        [MenuItem("Tower Defense/Gerar Personagens Secretos")]
        public static void GerarPersonagensSecretosMenu()
        {
            GarantirPersonagensSecretos();
            EditorUtility.DisplayDialog(
                "Tower Defense",
                "Personagens secretos (Fernanda, SkullKid e TungTungTungSahur) criados/atualizados em Assets/Resources/Prefabs/.",
                "OK");
        }

        public static void GarantirPersonagensSecretos()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            ConfigurarSprite(CaminhoLuaResources, 256f, FilterMode.Bilinear);

            CriarOuAtualizarSecreto("Fernanda", "Fernanda", Elemento.Luz, 100, TipoPoderSecreto.Fernanda, FilterMode.Point);
            CriarOuAtualizarSecreto("SkullKid", "Skull Kid", Elemento.Escuridao, 100, TipoPoderSecreto.SkullKid, FilterMode.Bilinear);
            CriarOuAtualizarSecreto("TungTungTungSahur", "Tung Tung Tung Sahur", Elemento.Neutro, 100, TipoPoderSecreto.TungTungTungSahur, FilterMode.Bilinear);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ConfigurarSprite(string caminho, float ppu, FilterMode filterMode)
        {
            if (!File.Exists(caminho))
                return;

            var importer = AssetImporter.GetAtPath(caminho) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(caminho) as TextureImporter;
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
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, ppu))
            {
                importer.spritePixelsPerUnit = ppu;
                alterado = true;
            }
            if (importer.filterMode != filterMode)
            {
                importer.filterMode = filterMode;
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

        private static void CriarOuAtualizarSecreto(string nomeArquivo, string nomeExibicao,
            Elemento elemento, int custoOuro, TipoPoderSecreto poder, FilterMode filterMode)
        {
            string caminhoSprite = $"{PastaSprites}/{nomeArquivo}.png";
            string caminhoPrefab = $"{PastaPrefabs}/{nomeArquivo}.prefab";

            ConfigurarSprite(caminhoSprite, 256f, filterMode);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(caminhoSprite);

            GameObject temp;
            bool jaExistia = File.Exists(caminhoPrefab);
            if (jaExistia)
            {
                temp = PrefabUtility.LoadPrefabContents(caminhoPrefab);
            }
            else
            {
                temp = new GameObject(nomeArquivo);
                temp.AddComponent<Torre>();
            }

            try
            {
                var sr = temp.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    if (sprite != null)
                        sr.sprite = sprite;
                    sr.color = Color.white;
                }

                var torre = temp.GetComponent<Torre>();
                if (torre != null)
                {
                    var so = new SerializedObject(torre);
                    so.FindProperty("nomePersonagem").stringValue = nomeExibicao;
                    var propSerie = so.FindProperty("serie");
                    if (propSerie != null)
                        propSerie.stringValue = GerenciadorDeEquipe.SeriePersonagemSecreta;
                    so.FindProperty("elemento").enumValueIndex = (int)elemento;
                    so.FindProperty("custoOuro").intValue = custoOuro;
                    so.FindProperty("corBase").colorValue = Color.white;
                    so.FindProperty("corAtirando").colorValue = Color.white;
                    // Personagens secretos não fazem ataque comum de torre
                    so.FindProperty("alcance").floatValue = 0.01f;
                    so.FindProperty("intervaloDisparo").floatValue = 999f;
                    so.FindProperty("danoPorTiro").intValue = 0;
                    var propLimite = so.FindProperty("limitePorMapa");
                    if (propLimite != null)
                        propLimite.intValue = 1;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var compPoder = temp.GetComponent<PoderPersonagemSecreto>();
                if (compPoder == null)
                    compPoder = temp.AddComponent<PoderPersonagemSecreto>();

                var soPoder = new SerializedObject(compPoder);
                soPoder.FindProperty("tipoPoder").enumValueIndex = (int)poder;
                soPoder.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(temp, caminhoPrefab);
            }
            finally
            {
                if (jaExistia)
                    PrefabUtility.UnloadPrefabContents(temp);
                else
                    Object.DestroyImmediate(temp);
            }
        }
    }
}
#endif
