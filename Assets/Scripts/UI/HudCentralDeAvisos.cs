using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TowerDefense.Core;
using TowerDefense.Sistemas;

namespace TowerDefense.UI
{
    /// <summary>
    /// Interface gráfica (HUD) 100% movida a eventos.
    /// NÃO possui Update(): atualiza ouro, vida, onda, feed da Central de Avisos e tela de fim
    /// exclusivamente em resposta aos eventos publicados na CentralDeAvisos.
    /// </summary>
    public class HudCentralDeAvisos : MonoBehaviour
    {
        private const int MaxMensagensLog = 6;

        [SerializeField] private GerenciadorDeOndas gerenciadorDeOndas;
        [SerializeField] private ConstrutorDeTorres construtorDeTorres;

        private readonly Queue<string> _ultimosAvisos = new Queue<string>();

        private Font _fonte;
        private Text _textoOuro;
        private Text _textoVida;
        private Text _textoOnda;
        private Text _textoFeedAvisos;
        private Button _botaoIniciarOnda;
        private Text _textoBotaoOnda;
        private GameObject _painelFimDeJogo;
        private Text _textoFimDeJogo;

        public void Configurar(GerenciadorDeOndas ondas, ConstrutorDeTorres construtor)
        {
            gerenciadorDeOndas = ondas;
            construtorDeTorres = construtor;
            AtualizarRotuloOnda(0, false);
        }

        private void Awake()
        {
            GarantirEventSystem();
            CarregarFonte();
            ConstruirInterface();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnOuroAlterado += AoOuroAlterado;
            CentralDeAvisos.OnVidaBaseAlterada += AoVidaBaseAlterada;
            CentralDeAvisos.OnOndaIniciada += AoOndaIniciada;
            CentralDeAvisos.OnOndaConcluida += AoOndaConcluida;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
            CentralDeAvisos.OnAvisoLogado += AoAvisoLogado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnOuroAlterado -= AoOuroAlterado;
            CentralDeAvisos.OnVidaBaseAlterada -= AoVidaBaseAlterada;
            CentralDeAvisos.OnOndaIniciada -= AoOndaIniciada;
            CentralDeAvisos.OnOndaConcluida -= AoOndaConcluida;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            CentralDeAvisos.OnAvisoLogado -= AoAvisoLogado;
        }

        private void Start()
        {
            if (gerenciadorDeOndas == null)
                gerenciadorDeOndas = FindFirstObjectByType<GerenciadorDeOndas>();
            if (construtorDeTorres == null)
                construtorDeTorres = FindFirstObjectByType<ConstrutorDeTorres>();

            AtualizarRotuloOnda(gerenciadorDeOndas != null ? gerenciadorDeOndas.OndaAtual : 0, false);
            AoAvisoLogado("[Sistema] Central de Avisos ativa. Construa torres e inicie a Onda 1!");
        }

        // --- Reações aos eventos ---

        private void AoOuroAlterado(int ouroAtual)
        {
            if (_textoOuro != null)
                _textoOuro.text = $"OURO: {ouroAtual}";
        }

        private void AoVidaBaseAlterada(int vidaAtual, int vidaMaxima)
        {
            if (_textoVida != null)
                _textoVida.text = $"BASE: {vidaAtual}/{vidaMaxima}";
        }

        private void AoOndaIniciada(int numeroOnda, int totalInimigos)
        {
            AtualizarRotuloOnda(numeroOnda, true);
        }

        private void AoOndaConcluida(int numeroOnda)
        {
            AtualizarRotuloOnda(numeroOnda, false);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            if (_botaoIniciarOnda != null)
                _botaoIniciarOnda.interactable = false;

            if (_painelFimDeJogo != null)
                _painelFimDeJogo.SetActive(true);

            if (_textoFimDeJogo != null)
            {
                _textoFimDeJogo.text = vitoria
                    ? "VITÓRIA!\nVocê defendeu todas as ondas."
                    : "DERROTA!\nA base foi destruída.";
                _textoFimDeJogo.color = vitoria
                    ? new Color(0.30f, 0.90f, 0.55f, 1f)
                    : new Color(0.95f, 0.35f, 0.35f, 1f);
            }
        }

        private void AoAvisoLogado(string mensagem)
        {
            if (_textoFeedAvisos == null) return;

            _ultimosAvisos.Enqueue(mensagem);
            while (_ultimosAvisos.Count > MaxMensagensLog)
                _ultimosAvisos.Dequeue();

            _textoFeedAvisos.text = "CENTRAL DE AVISOS (EVENTOS)\n" + string.Join("\n", _ultimosAvisos);
        }

        private void AtualizarRotuloOnda(int numeroOnda, bool emAndamento)
        {
            int total = gerenciadorDeOndas != null ? gerenciadorDeOndas.TotalOndas : 5;
            if (_textoOnda != null)
                _textoOnda.text = $"ONDA: {numeroOnda}/{total}";

            if (_botaoIniciarOnda != null)
                _botaoIniciarOnda.interactable = !emAndamento && numeroOnda < total;

            if (_textoBotaoOnda != null)
                _textoBotaoOnda.text = emAndamento
                    ? $"Onda {numeroOnda} em andamento..."
                    : (numeroOnda < total ? $"Iniciar Onda {numeroOnda + 1} [Espaço]" : "Ondas concluídas");
        }

        // --- Construção da UI ---

        private void GarantirEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
                return;

            var esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private void CarregarFonte()
        {
            _fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_fonte == null)
                _fonte = Font.CreateDynamicFontFromOSFont("Arial", 22);
        }

        private void ConstruirInterface()
        {
            var canvasObj = new GameObject("HudCanvas");
            canvasObj.transform.SetParent(transform, false);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Barra superior
            var barraTopo = CriarPainel(canvasObj.transform, "BarraSuperior",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 92f), new Color(0.08f, 0.10f, 0.14f, 0.88f));

            _textoOuro = CriarTexto(barraTopo.transform, "TextoOuro", "OURO: 100", 30, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.84f, 0.28f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(32f, 0f), new Vector2(260f, 0f));

            _textoVida = CriarTexto(barraTopo.transform, "TextoVida", "BASE: 10/10", 30, TextAnchor.MiddleLeft,
                new Color(0.32f, 0.88f, 0.58f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(300f, 0f), new Vector2(280f, 0f));

            _textoOnda = CriarTexto(barraTopo.transform, "TextoOnda", "ONDA: 0/5", 30, TextAnchor.MiddleLeft,
                new Color(0.75f, 0.86f, 1.0f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(590f, 0f), new Vector2(260f, 0f));

            int custo = construtorDeTorres != null ? construtorDeTorres.CustoTorre : 50;
            CriarTexto(barraTopo.transform, "TextoDica",
                $"Clique nos quadrados cinzas para construir torre ({custo} ouro) | [R] Reiniciar",
                22, TextAnchor.MiddleCenter, new Color(0.78f, 0.82f, 0.88f, 0.9f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(120f, 0f), new Vector2(760f, 0f));

            (_botaoIniciarOnda, _textoBotaoOnda) = CriarBotao(barraTopo.transform, "BotaoIniciarOnda",
                "Iniciar Onda 1 [Espaço]", new Color(0.18f, 0.52f, 0.86f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-28f, 0f), new Vector2(340f, 58f),
                () => gerenciadorDeOndas?.IniciarProximaOnda());

            // Painel de Feed da Central de Avisos (canto inferior esquerdo)
            var painelLog = CriarPainel(canvasObj.transform, "PainelCentralAvisos",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 20f), new Vector2(640f, 185f), new Color(0.07f, 0.09f, 0.13f, 0.78f));

            _textoFeedAvisos = CriarTexto(painelLog.transform, "TextoFeedAvisos",
                "CENTRAL DE AVISOS (EVENTOS)", 20, TextAnchor.UpperLeft,
                new Color(0.82f, 0.90f, 0.96f, 0.95f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-24f, -20f));

            // Painel de Fim de Jogo (oculto inicialmente)
            _painelFimDeJogo = CriarPainel(canvasObj.transform, "PainelFimDeJogo",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 300f), new Color(0.06f, 0.08f, 0.12f, 0.94f));

            _textoFimDeJogo = CriarTexto(_painelFimDeJogo.transform, "TextoFimDeJogo", "",
                42, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0f, 0.38f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-40f, -20f));

            CriarBotao(_painelFimDeJogo.transform, "BotaoReiniciar", "Jogar Novamente [R]",
                new Color(0.22f, 0.65f, 0.45f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 36f), new Vector2(320f, 64f),
                () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));

            _painelFimDeJogo.SetActive(false);
        }

        private GameObject CriarPainel(Transform pai, string nome, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color cor)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var img = obj.AddComponent<Image>();
            img.color = cor;
            return obj;
        }

        private Text CriarTexto(Transform pai, string nome, string conteudo, int tamanhoFonte,
            TextAnchor alinhamento, Color cor, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var txt = obj.AddComponent<Text>();
            txt.font = _fonte;
            txt.text = conteudo;
            txt.fontSize = tamanhoFonte;
            txt.alignment = alinhamento;
            txt.color = cor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private (Button, Text) CriarBotao(Transform pai, string nome, string rotulo, Color corFundo,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            UnityEngine.Events.UnityAction aoClicar)
        {
            var obj = CriarPainel(pai, nome, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, corFundo);
            var botao = obj.AddComponent<Button>();
            botao.onClick.AddListener(aoClicar);

            var txt = CriarTexto(obj.transform, "Rotulo", rotulo, 24, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            return (botao, txt);
        }
    }
}
