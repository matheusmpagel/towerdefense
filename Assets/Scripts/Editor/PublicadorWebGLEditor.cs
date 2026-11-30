#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Atalho de 1 clique no Unity Editor para gerar a build WebGL diretamente na pasta docs/
    /// pronta para publicação no GitHub Pages (main / docs).
    /// </summary>
    public static class PublicadorWebGLEditor
    {
        [MenuItem("Tower Defense/Gerar Build Web (docs/ para GitHub Pages)")]
        public static void GerarBuildWebParaGitHubPages()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog(
                    "Web Build Support não instalado",
                    "O módulo 'Web Build Support' ainda não está instalado nesta versão do Unity.\n\n" +
                    $"Abra o Unity Hub → Installs → clique na engrenagem da versão {Application.unityVersion} → Add Modules → marque 'Web Build Support' e instale.\n" +
                    "Depois reinicie o Unity Editor e clique neste menu novamente.",
                    "Entendi");
                return;
            }

            // Garante que todos os Prefabs padrão em Assets/Resources/Prefabs existam
            GeradorDePrefabsEditor.GerarPrefabs(sobrescreverExistentes: false);

            // Configurações ideais para rodar sem erro no GitHub Pages
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            string[] cenas = EditorBuildSettings.scenes
                .Where(c => c.enabled && !string.IsNullOrEmpty(c.path))
                .Select(c => c.path)
                .ToArray();

            if (cenas.Length == 0)
                cenas = new[] { "Assets/Scenes/SampleScene.unity" };

            string raizProjeto = Directory.GetParent(Application.dataPath).FullName;
            string pastaDocs = Path.Combine(raizProjeto, "docs");
            Directory.CreateDirectory(pastaDocs);

            var opcoes = new BuildPlayerOptions
            {
                scenes = cenas,
                locationPathName = pastaDocs,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport relatorio = BuildPipeline.BuildPlayer(opcoes);

            if (relatorio.summary.result == BuildResult.Succeeded)
            {
                // Garante .nojekyll para o GitHub Pages servir arquivos da pasta Build/ sem filtrar
                string caminhoNoJekyll = Path.Combine(pastaDocs, ".nojekyll");
                if (!File.Exists(caminhoNoJekyll))
                    File.WriteAllText(caminhoNoJekyll, string.Empty);

                EditorUtility.DisplayDialog(
                    "Build Web concluída!",
                    "A build WebGL foi gerada com sucesso na pasta docs/.\n\n" +
                    "Para atualizar o site no GitHub Pages, basta fazer commit e push da pasta docs/:\n" +
                    "git add docs\n" +
                    "git commit -m \"Atualiza build web\"\n" +
                    "git push",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Falha na Build Web",
                    $"A build WebGL terminou com status: {relatorio.summary.result}.\nVerifique o Console do Unity para detalhes.",
                    "OK");
            }
        }
    }
}
#endif
