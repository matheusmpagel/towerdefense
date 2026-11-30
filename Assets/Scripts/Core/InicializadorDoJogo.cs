using UnityEngine;
using TowerDefense.Mapa;
using TowerDefense.Sistemas;
using TowerDefense.UI;

namespace TowerDefense.Core
{
    /// <summary>
    /// Monta automaticamente a arena completa do Tower Defense caso a cena ainda não esteja configurada,
    /// permitindo clicar em Play imediatamente em qualquer cena vazia/padrão.
    /// </summary>
    public static class InicializadorDoJogo
    {
        private static readonly Vector3[] PosicoesSlotsPadrao =
        {
            new Vector3(-5.0f,  1.1f, 0f),
            new Vector3(-4.0f,  3.8f, 0f),
            new Vector3(-1.1f,  1.2f, 0f),
            new Vector3(-4.0f, -1.2f, 0f),
            new Vector3(-1.1f, -1.2f, 0f),
            new Vector3( 0.0f, -3.8f, 0f),
            new Vector3( 1.1f, -0.8f, 0f),
            new Vector3( 4.0f, -1.4f, 0f),
            new Vector3( 4.0f,  0.6f, 0f),
            new Vector3( 5.0f,  3.3f, 0f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void GarantirCenaConfiguradaEmRuntime()
        {
            if (Object.FindFirstObjectByType<GerenciadorDeOndas>() != null)
                return;

            MontarCenaCompleta();
        }

        public static GameObject MontarCenaCompleta()
        {
            ConfigurarCamera();

            var raiz = new GameObject("TowerDefense_Jogo");

            // 1. Mapa (Caminho + Slots de Construção)
            var mapaObj = new GameObject("Mapa");
            mapaObj.transform.SetParent(raiz.transform, false);

            var caminhoObj = new GameObject("Caminho");
            caminhoObj.transform.SetParent(mapaObj.transform, false);
            var caminho = caminhoObj.AddComponent<Caminho>();

            var slotsRaiz = new GameObject("SlotsConstrucao");
            slotsRaiz.transform.SetParent(mapaObj.transform, false);
            for (int i = 0; i < PosicoesSlotsPadrao.Length; i++)
            {
                var slotObj = new GameObject($"Slot_{i + 1}");
                slotObj.transform.SetParent(slotsRaiz.transform, false);
                slotObj.transform.position = PosicoesSlotsPadrao[i];
                slotObj.AddComponent<SlotConstrucao>();
            }

            // 2. Sistemas orientados a eventos
            var sistemasObj = new GameObject("Sistemas");
            sistemasObj.transform.SetParent(raiz.transform, false);

            sistemasObj.AddComponent<GerenciadorDeEconomia>();
            sistemasObj.AddComponent<GerenciadorDeBase>();

            var ondas = sistemasObj.AddComponent<GerenciadorDeOndas>();
            ondas.Configurar(caminho);

            var construtor = sistemasObj.AddComponent<ConstrutorDeTorres>();
            construtor.Configurar(ondas);

            // 3. HUD reativo da Central de Avisos
            var hudObj = new GameObject("HudCentralDeAvisos");
            hudObj.transform.SetParent(raiz.transform, false);
            var hud = hudObj.AddComponent<HudCentralDeAvisos>();
            hud.Configurar(ondas, construtor);

            return raiz;
        }

        private static void ConfigurarCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.11f, 0.15f, 1f);
        }
    }
}
