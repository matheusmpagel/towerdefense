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

            // Configurações ideais para rodar sem erro no GitHub Pages (1024x576 cabe em telas menores sem cortar)
            PlayerSettings.defaultWebScreenWidth = 1024;
            PlayerSettings.defaultWebScreenHeight = 576;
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

                // Aplica CSS responsivo para o canvas 16:9 sempre caber inteiro na janela do navegador
                AplicarEstiloResponsivoWeb(pastaDocs);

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

        private static void AplicarEstiloResponsivoWeb(string pastaDocs)
        {
            string caminhoCss = Path.Combine(pastaDocs, "TemplateData", "style.css");
            if (!File.Exists(caminhoCss))
                return;

            const string marcador = "/* TowerDefense Responsive Fit */";
            string cssAtual = File.ReadAllText(caminhoCss);
            if (cssAtual.Contains(marcador))
                return;

            const string blocoResponsivo = @"

/* TowerDefense Responsive Fit */
html, body { width: 100%; height: 100%; margin: 0; padding: 0; background: #0e1218; overflow: hidden; }
#unity-container.unity-desktop { position: fixed; inset: 0; left: auto; top: auto; transform: none; display: flex; flex-direction: column; align-items: center; justify-content: center; }
#unity-fullscreen-container { width: min(1024px, 96vw, calc((100vh - 52px) * 16 / 9)) !important; height: min(576px, calc(96vw * 9 / 16), calc(100vh - 52px)) !important; }
#unity-fullscreen-container:fullscreen, #unity-fullscreen-container:-webkit-full-screen { width: 100vw !important; height: 100vh !important; }
#unity-footer { width: min(1024px, 96vw, calc((100vh - 52px) * 16 / 9)); color: #cbd5e1; }
";
            File.WriteAllText(caminhoCss, cssAtual + blocoResponsivo);
        }
    }
}
#endif
