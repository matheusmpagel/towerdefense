using UnityEngine;
using UnityEngine.SceneManagement;
using TowerDefense.Mapa;
using TowerDefense.Sistemas;
using TowerDefense.UI;
using TowerDefense.Visual;

namespace TowerDefense.Core
{
    /// <summary>
    /// Monta automaticamente a arena completa do Tower Defense caso a cena ainda não esteja configurada,
    /// inclusive após recarregar a cena com [R] ou "Jogar Novamente".
    /// </summary>
    public static class InicializadorDoJogo
    {
        private static bool _registrado;
        private static bool _iniciarDiretoNaPartida;
        private static readonly Vector3[] PosicoesSlotsPadrao =
        {
            new Vector3( -8.25f,  1.25f, 0f),
            new Vector3( -8.25f,  6.00f, 0f),
            new Vector3(-12.20f,  1.25f, 0f),
            new Vector3( -8.25f, -1.50f, 0f),
            new Vector3( -4.50f,  4.00f, 0f),
            new Vector3( -4.50f,  1.00f, 0f),
            new Vector3( -4.50f, -2.20f, 0f),
            new Vector3( -1.75f, -1.00f, 0f),
            new Vector3(  1.50f, -0.85f, 0f),
            new Vector3(  1.50f, -3.35f, 0f),
            new Vector3(  1.50f,  2.20f, 0f),
            new Vector3(  5.75f, -0.85f, 0f),
            new Vector3(  5.75f, -3.70f, 0f),
            new Vector3(  6.00f,  3.65f, 0f),
            new Vector3(  9.75f,  0.50f, 0f),
            new Vector3(  9.75f, -3.70f, 0f),
            new Vector3(  9.75f,  4.20f, 0f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarRegistro()
        {
            if (_registrado)
            {
                SceneManager.sceneLoaded -= AoCenaCarregada;
                _registrado = false;
            }
            _iniciarDiretoNaPartida = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegistrarEventoDeCena()
        {
            if (_registrado) return;
            SceneManager.sceneLoaded += AoCenaCarregada;
            _registrado = true;
        }

        private static void AoCenaCarregada(Scene cena, LoadSceneMode modo)
        {
            if (Object.FindAnyObjectByType<GerenciadorDeOndas>() != null)
                return;

            if (_iniciarDiretoNaPartida)
            {
                MontarCenaCompleta();
            }
            else
            {
                MostrarTelaInicial();
            }
        }

        public static void MostrarTelaInicial()
        {
            ConfigurarCamera();
            if (Object.FindAnyObjectByType<TelaInicialMenu>() != null)
                return;

            var menuObj = new GameObject("TelaInicialMenu");
            menuObj.AddComponent<TelaInicialMenu>();
        }

        public static void IniciarPartida()
        {
            _iniciarDiretoNaPartida = true;
            if (Object.FindAnyObjectByType<GerenciadorDeOndas>() == null)
                MontarCenaCompleta();
        }

        public static void VoltarParaTelaInicial()
        {
            Time.timeScale = 1f;
            _iniciarDiretoNaPartida = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static GameObject MontarCenaCompleta()
        {
            ConfigurarCamera();

            var raiz = new GameObject("TowerDefense_Jogo");

            // 1. Mapa (Caminho longo com loops + Slots de Construção)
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

            // Efeitos dos poderes: só escutam OnPoderAtivado e OnPoderAtingiu
            sistemasObj.AddComponent<EfeitosDePoder>();

            // 3. HUD reativo da Central de Avisos + Barra de Personagens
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
            cam.orthographicSize = 8.8f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.11f, 0.15f, 1f);
        }
    }
}
