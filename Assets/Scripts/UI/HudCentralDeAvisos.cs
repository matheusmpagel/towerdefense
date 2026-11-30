using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Sistemas;

namespace TowerDefense.UI
{
    /// <summary>
    /// Interface gráfica (HUD) 100% movida a eventos.
    /// Inclui: barra superior de status, feed da Central de Avisos,
    /// barra inferior de Personagens (estilo Roblox Anime TD) e painel de inspeção ao clicar na torre.
    /// NÃO possui Update().
    /// </summary>
    public class HudCentralDeAvisos : MonoBehaviour
    {
        private const int MaxMensagensLog = 5;
        private const int TotalSlotsHotbar = 5;

        [SerializeField] private GerenciadorDeOndas gerenciadorDeOndas;
        [SerializeField] private ConstrutorDeTorres construtorDeTorres;

        private readonly Queue<string> _ultimosAvisos = new Queue<string>();
        private readonly List<SlotPersonagemUI> _slotsHotbar = new List<SlotPersonagemUI>();

        private Font _fonte;
        private Text _textoOuro;
        private Text _textoVida;
        private Text _textoOnda;
        private Text _textoFeedAvisos;
        private Button _botaoIniciarOnda;
        private Text _textoBotaoOnda;
        private GameObject _painelFimDeJogo;
        private Text _textoFimDeJogo;
        private GameObject _painelTorreSelecionada;
        private Text _textoTorreSelecionada;
        private int _ouroAtual;

        private class SlotPersonagemUI
        {
            public Image Fundo;
            public Image Borda;
            public Text TextoCusto;
            public Torre Prefab;
        }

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
            CentralDeAvisos.OnPersonagemSelecionado += AoPersonagemSelecionado;
            CentralDeAvisos.OnTorreSelecionada += AoTorreSelecionada;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
            CentralDeAvisos.OnAvisoLogado += AoAvisoLogado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnOuroAlterado -= AoOuroAlterado;
            CentralDeAvisos.OnVidaBaseAlterada -= AoVidaBaseAlterada;
            CentralDeAvisos.OnOndaIniciada -= AoOndaIniciada;
            CentralDeAvisos.OnOndaConcluida -= AoOndaConcluida;
            CentralDeAvisos.OnPersonagemSelecionado -= AoPersonagemSelecionado;
            CentralDeAvisos.OnTorreSelecionada -= AoTorreSelecionada;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            CentralDeAvisos.OnAvisoLogado -= AoAvisoLogado;
        }

        private void Start()
        {
            if (gerenciadorDeOndas == null)
                gerenciadorDeOndas = FindFirstObjectByType<GerenciadorDeOndas>();
            if (construtorDeTorres == null)
                construtorDeTorres = FindFirstObjectByType<ConstrutorDeTorres>();

            PopularBarraPersonagens();
            AtualizarRotuloOnda(gerenciadorDeOndas != null ? gerenciadorDeOndas.OndaAtual : 0, false);
            AoAvisoLogado("[Sistema] Selecione um personagem na barra inferior [1] e clique em um slot.");
        }

        // --- Reações aos eventos ---

        private void AoOuroAlterado(int ouroAtual)
        {
            _ouroAtual = ouroAtual;
            if (_textoOuro != null)
                _textoOuro.text = $"OURO: {ouroAtual}";

            AtualizarCoresCustoHotbar();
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

        private void AoPersonagemSelecionado(Torre prefabSelecionado)
        {
            for (int i = 0; i < _slotsHotbar.Count; i++)
            {
                var slot = _slotsHotbar[i];
                bool selecionado = slot.Prefab != null && slot.Prefab == prefabSelecionado;
                if (slot.Borda != null)
                    slot.Borda.color = selecionado
                        ? new Color(0.32f, 0.88f, 1.0f, 1f)
                        : new Color(0.24f, 0.28f, 0.36f, 0.9f);
                if (slot.Fundo != null)
                    slot.Fundo.color = selecionado
                        ? new Color(0.16f, 0.28f, 0.42f, 0.96f)
                        : new Color(0.10f, 0.13f, 0.19f, 0.92f);
            }
        }

        private void AoTorreSelecionada(Torre torre)
        {
            if (_painelTorreSelecionada == null || _textoTorreSelecionada == null)
                return;

            if (torre == null)
            {
                _painelTorreSelecionada.SetActive(false);
                return;
            }

            _painelTorreSelecionada.SetActive(true);
            _textoTorreSelecionada.text =
                $"{torre.NomePersonagem}\n" +
                $"Dano: {torre.DanoPorTiro}  |  Alcance: {torre.Alcance:0.0}\n" +
                $"Cadência: {torre.IntervaloDisparo:0.00}s";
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

            _textoFeedAvisos.text = "CENTRAL DE AVISOS\n" + string.Join("\n", _ultimosAvisos);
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

        private void AtualizarCoresCustoHotbar()
        {
            for (int i = 0; i < _slotsHotbar.Count; i++)
            {
                var slot = _slotsHotbar[i];
                if (slot.Prefab == null || slot.TextoCusto == null) continue;

                slot.TextoCusto.color = _ouroAtual >= slot.Prefab.CustoOuro
                    ? new Color(1.0f, 0.85f, 0.30f, 1f)
                    : new Color(0.95f, 0.36f, 0.36f, 1f);
            }
        }

        // --- Construção da UI ---

        private Transform _containerHotbar;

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
                Vector2.zero, new Vector2(0f, 84f), new Color(0.08f, 0.10f, 0.14f, 0.88f));

            _textoOuro = CriarTexto(barraTopo.transform, "TextoOuro", "OURO: 100", 28, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.84f, 0.28f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(28f, 0f), new Vector2(240f, 0f));

            _textoVida = CriarTexto(barraTopo.transform, "TextoVida", "BASE: 10/10", 28, TextAnchor.MiddleLeft,
                new Color(0.32f, 0.88f, 0.58f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(275f, 0f), new Vector2(260f, 0f));

            _textoOnda = CriarTexto(barraTopo.transform, "TextoOnda", "ONDA: 0/5", 28, TextAnchor.MiddleLeft,
                new Color(0.75f, 0.86f, 1.0f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(540f, 0f), new Vector2(230f, 0f));

            CriarTexto(barraTopo.transform, "TextoDica",
                "Clique na torre para ver Range | [1-5] Personagem | [Botão Dir/ESC] Cancelar | [R] Reiniciar",
                19, TextAnchor.MiddleCenter, new Color(0.78f, 0.82f, 0.88f, 0.9f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(125f, 0f), new Vector2(780f, 0f));

            (_botaoIniciarOnda, _textoBotaoOnda) = CriarBotao(barraTopo.transform, "BotaoIniciarOnda",
                "Iniciar Onda 1 [Espaço]", new Color(0.18f, 0.52f, 0.86f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-24f, 0f), new Vector2(330f, 54f),
                () => gerenciadorDeOndas?.IniciarProximaOnda());

            // Painel de Feed da Central de Avisos (canto inferior esquerdo)
            var painelLog = CriarPainel(canvasObj.transform, "PainelCentralAvisos",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 16f), new Vector2(520f, 148f), new Color(0.07f, 0.09f, 0.13f, 0.78f));

            _textoFeedAvisos = CriarTexto(painelLog.transform, "TextoFeedAvisos",
                "CENTRAL DE AVISOS", 17, TextAnchor.UpperLeft,
                new Color(0.82f, 0.90f, 0.96f, 0.95f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-20f, -16f));

            // Barra inferior de Personagens (estilo Roblox Anime TD, centralizada)
            var barraPersonagens = CriarPainel(canvasObj.transform, "BarraPersonagens",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 16f), new Vector2(740f, 136f), new Color(0.07f, 0.09f, 0.14f, 0.90f));

            CriarTexto(barraPersonagens.transform, "TituloPersonagens", "PERSONAGENS", 15, TextAnchor.UpperCenter,
                new Color(0.65f, 0.75f, 0.88f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -4f), new Vector2(0f, 22f));

            var containerObj = new GameObject("SlotsHotbar");
            containerObj.transform.SetParent(barraPersonagens.transform, false);
            var containerRect = containerObj.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0f, 0f);
            containerRect.anchorMax = new Vector2(1f, 1f);
            containerRect.offsetMin = new Vector2(14f, 10f);
            containerRect.offsetMax = new Vector2(-14f, -24f);

            var layout = containerObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            _containerHotbar = containerObj.transform;

            // Painel de Inspeção da Torre Selecionada (canto inferior direito, oculto inicialmente)
            _painelTorreSelecionada = CriarPainel(canvasObj.transform, "PainelTorreSelecionada",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-18f, 16f), new Vector2(360f, 120f), new Color(0.08f, 0.12f, 0.18f, 0.90f));

            _textoTorreSelecionada = CriarTexto(_painelTorreSelecionada.transform, "TextoTorreSelecionada",
                "", 20, TextAnchor.MiddleLeft, new Color(0.90f, 0.95f, 1f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-28f, -16f));

            _painelTorreSelecionada.SetActive(false);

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

        private void PopularBarraPersonagens()
        {
            if (_containerHotbar == null) return;

            for (int i = _containerHotbar.childCount - 1; i >= 0; i--)
                Destroy(_containerHotbar.GetChild(i).gameObject);
            _slotsHotbar.Clear();

            var lista = construtorDeTorres != null ? construtorDeTorres.PersonagensDisponiveis : null;
            int quantidadeSlots = Mathf.Max(TotalSlotsHotbar, lista != null ? lista.Count : 0);

            for (int i = 0; i < quantidadeSlots; i++)
            {
                Torre prefab = (lista != null && i < lista.Count) ? lista[i] : null;
                CriarSlotHotbar(i, prefab);
            }

            AtualizarCoresCustoHotbar();
        }

        private void CriarSlotHotbar(int indice, Torre prefab)
        {
            // Borda externa
            var bordaObj = new GameObject($"SlotPersonagem_{indice + 1}");
            bordaObj.transform.SetParent(_containerHotbar, false);
            var bordaImg = bordaObj.AddComponent<Image>();
            bordaImg.color = new Color(0.24f, 0.28f, 0.36f, 0.9f);

            // Fundo interno
            var fundoObj = new GameObject("Fundo");
            fundoObj.transform.SetParent(bordaObj.transform, false);
            var fundoRect = fundoObj.AddComponent<RectTransform>();
            fundoRect.anchorMin = Vector2.zero;
            fundoRect.anchorMax = Vector2.one;
            fundoRect.offsetMin = new Vector2(3f, 3f);
            fundoRect.offsetMax = new Vector2(-3f, -3f);
            var fundoImg = fundoObj.AddComponent<Image>();
            fundoImg.color = new Color(0.10f, 0.13f, 0.19f, 0.92f);

            // Número da tecla no canto superior esquerdo
            CriarTexto(fundoObj.transform, "Atalho", $"{indice + 1}", 16, TextAnchor.UpperLeft,
                new Color(0.70f, 0.76f, 0.86f, 0.85f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(6f, -4f), new Vector2(24f, 22f));

            Text textoCusto = null;

            if (prefab != null)
            {
                // Ícone quadrado representando o personagem/torre
                var iconeObj = new GameObject("Icone");
                iconeObj.transform.SetParent(fundoObj.transform, false);
                var iconeRect = iconeObj.AddComponent<RectTransform>();
                iconeRect.anchorMin = new Vector2(0.5f, 0.62f);
                iconeRect.anchorMax = new Vector2(0.5f, 0.62f);
                iconeRect.pivot = new Vector2(0.5f, 0.5f);
                iconeRect.anchoredPosition = Vector2.zero;
                iconeRect.sizeDelta = new Vector2(36f, 36f);
                var iconeImg = iconeObj.AddComponent<Image>();
                iconeImg.color = prefab.CorBase;

                // Nome
                CriarTexto(fundoObj.transform, "Nome", prefab.NomePersonagem, 15, TextAnchor.MiddleCenter,
                    Color.white,
                    new Vector2(0f, 0.22f), new Vector2(1f, 0.44f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(-8f, 0f));

                // Custo
                textoCusto = CriarTexto(fundoObj.transform, "Custo", $"${prefab.CustoOuro}", 16, TextAnchor.MiddleCenter,
                    new Color(1.0f, 0.85f, 0.30f, 1f),
                    new Vector2(0f, 0f), new Vector2(1f, 0.24f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);

                int indiceLocal = indice;
                var botao = bordaObj.AddComponent<Button>();
                botao.targetGraphic = fundoImg;
                botao.onClick.AddListener(() => construtorDeTorres?.AlternarSelecaoPersonagem(indiceLocal));
            }
            else
            {
                CriarTexto(fundoObj.transform, "Vazio", "Vazio", 16, TextAnchor.MiddleCenter,
                    new Color(0.42f, 0.46f, 0.54f, 0.7f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
            }

            _slotsHotbar.Add(new SlotPersonagemUI
            {
                Borda = bordaImg,
                Fundo = fundoImg,
                TextoCusto = textoCusto,
                Prefab = prefab
            });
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

            var txt = CriarTexto(obj.transform, "Rotulo", rotulo, 22, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            return (botao, txt);
        }
    }
}
