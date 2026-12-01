using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TowerDefense.Combate;
using TowerDefense.Combate.Poderes;
using TowerDefense.Core;
using TowerDefense.Mapa;
using TowerDefense.Sistemas;
using TowerDefense.Visual;

namespace TowerDefense.UI
{
    /// <summary>
    /// Tela Inicial (Menu Principal) + Tela de Seleção de Personagens em estilo 2D pixelado.
    /// 100% movida a eventos (sem Update()): reage a CentralDeAvisos.OnEquipeAlterada.
    /// </summary>
    public class TelaInicialMenu : MonoBehaviour
    {
        private static readonly Color CorBotaoEquipar = new Color(0.15f, 0.66f, 0.30f, 1f);
        private static readonly Color CorBotaoDesequipar = new Color(0.80f, 0.18f, 0.22f, 1f);
        private static readonly Color CorBotaoDesabilitado = new Color(0.28f, 0.30f, 0.36f, 0.9f);

        private Font _fonteRetro;
        private GameObject _telaMenuPrincipal;
        private GameObject _telaPersonagens;
        private GameObject _telaMapas;

        private Text _textoAvisoMenu;
        private Text _textoContadorEquipados;
        private Transform _listaCardsContainer;

        // Painel de detalhes do personagem selecionado
        private Image _detalheSprite;
        private Text _detalheNome;
        private Text _detalheStatus;
        private BadgeElementoUI _badgeElementoDetalhe;
        private Text _detalheCusto;
        private Text _detalheDano;
        private Text _detalheAlcance;
        private Text _detalheCadencia;
        private Text _detalheLimite;
        private Text _detalheNomePoder;
        private Text _detalheDescricaoPoder;
        private Button _botaoEquiparDesequipar;
        private Image _fundoBotaoEquipar;
        private Text _textoBotaoEquipar;
        private PainelGuiaDoJogo _painelGuia;

        private Torre _personagemEmFoco;
        private readonly List<CardPersonagemUI> _cards = new List<CardPersonagemUI>();

        private class CardPersonagemUI
        {
            public Torre Prefab;
            public Image Borda;
            public Image Fundo;
            public Text Badge;
        }

        private void Awake()
        {
            GarantirEventSystem();
            _fonteRetro = FabricaFontePixel.ObterFonteRetro();
            GerenciadorDeEquipe.GarantirInicializado();
            ConstruirInterface();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnEquipeAlterada += AoEquipeAlterada;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnEquipeAlterada -= AoEquipeAlterada;
        }

        private void Start()
        {
            PopularListaPersonagens();
            AtualizarEstadoPersonagens();
        }

        private void AoEquipeAlterada()
        {
            AtualizarEstadoPersonagens();
        }

        // --- Navegação e Ações ---

        private void AoClicarJogar()
        {
            if (GerenciadorDeEquipe.Equipados.Count == 0)
            {
                if (_textoAvisoMenu != null)
                    _textoAvisoMenu.text = "EQUIPE PELO MENOS 1 PERSONAGEM ANTES DE JOGAR!";
                return;
            }

            if (_textoAvisoMenu != null)
                _textoAvisoMenu.text = "";
            _telaMenuPrincipal.SetActive(false);
            _telaMapas.SetActive(true);
        }

        private void IniciarNoMapa(Elemento? elemento)
        {
            if (elemento.HasValue)
                SelecaoDeMapa.Escolher(elemento.Value);
            else
                SelecaoDeMapa.EscolherAleatorio();

            Destroy(gameObject);
            InicializadorDoJogo.IniciarPartida();
        }

        private void VoltarDosMapas()
        {
            _telaMapas.SetActive(false);
            _telaMenuPrincipal.SetActive(true);
        }

        private void AbrirTelaPersonagens()
        {
            if (_textoAvisoMenu != null)
                _textoAvisoMenu.text = "";

            _telaMenuPrincipal.SetActive(false);
            _telaPersonagens.SetActive(true);
            AtualizarEstadoPersonagens();
        }

        private void VoltarAoMenuPrincipal()
        {
            _telaPersonagens.SetActive(false);
            _telaMenuPrincipal.SetActive(true);
            AtualizarResumoEquipeMenu();
        }

        private void AoClicarSair()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SelecionarPersonagem(Torre prefab)
        {
            _personagemEmFoco = prefab;
            AtualizarEstadoPersonagens();
        }

        private void AoClicarEquiparOuDesequipar()
        {
            if (_personagemEmFoco == null)
                return;

            GerenciadorDeEquipe.AlternarEquipamento(_personagemEmFoco);
        }

        // --- Construção da UI ---

        private void GarantirEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private void ConstruirInterface()
        {
            var canvasObj = new GameObject("MenuCanvas");
            canvasObj.transform.SetParent(transform, false);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Fundo principal 2D retrô
            CriarPainel(canvasObj.transform, "FundoTelaInicial",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.07f, 0.09f, 0.14f, 1f));

            ConstruirMenuPrincipal(canvasObj.transform);
            ConstruirTelaPersonagens(canvasObj.transform);
            ConstruirTelaMapas(canvasObj.transform);

            // Botão "?" (Guia do Jogo) acessível em qualquer tela do menu
            CriarBotaoRetro(canvasObj.transform, "BotaoGuiaMenu", "?",
                new Color(0.18f, 0.44f, 0.74f, 1f), new Color(0.45f, 0.82f, 1.0f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(60f, 60f), 32,
                () => _painelGuia?.Alternar());

            _painelGuia = gameObject.AddComponent<PainelGuiaDoJogo>();
            _painelGuia.Construir(canvasObj.transform, _fonteRetro);

            _telaMenuPrincipal.SetActive(true);
            _telaPersonagens.SetActive(false);
            _telaMapas.SetActive(false);
        }

        // --- Tela de seleção de mapas ---

        private static readonly Elemento[] OrdemMapas =
        {
            Elemento.Fogo, Elemento.Agua, Elemento.Gelo, Elemento.Raio, Elemento.Luz,
            Elemento.Escuridao, Elemento.Terra, Elemento.Vento, Elemento.Neutro
        };

        private void ConstruirTelaMapas(Transform pai)
        {
            _telaMapas = new GameObject("TelaMapas");
            _telaMapas.transform.SetParent(pai, false);
            var rect = _telaMapas.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var moldura = CriarPainelComBorda(_telaMapas.transform, "MolduraMapas",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1380f, 820f),
                new Color(0.28f, 0.72f, 1.0f, 0.9f), new Color(0.09f, 0.12f, 0.18f, 0.97f), 6f);

            var tituloObj = new GameObject("TituloMapasPixel");
            tituloObj.transform.SetParent(moldura.transform, false);
            var tituloRect = tituloObj.AddComponent<RectTransform>();
            tituloRect.anchorMin = new Vector2(0f, 1f);
            tituloRect.anchorMax = new Vector2(0f, 1f);
            tituloRect.pivot = new Vector2(0f, 1f);
            tituloRect.anchoredPosition = new Vector2(36f, -28f);
            tituloRect.sizeDelta = new Vector2(620f, 76f);
            var tituloImg = tituloObj.AddComponent<Image>();
            tituloImg.sprite = FabricaFontePixel.CriarSpriteTextoPixel(
                "ESCOLHA O MAPA",
                new Color(1.0f, 0.86f, 0.28f, 1f),
                new Color(0.18f, 0.10f, 0.04f, 1f));
            tituloImg.preserveAspect = true;

            CriarTextoRetro(moldura.transform, "DicaMapas",
                "O ELEMENTO DO MAPA E O ELEMENTO DOS INIMIGOS. LEVE PERSONAGENS COM VANTAGEM!", 18,
                TextAnchor.MiddleLeft, new Color(0.72f, 0.80f, 0.92f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(38f, -110f), new Vector2(-260f, 30f));

            CriarBotaoRetro(moldura.transform, "BotaoVoltarMapas", "VOLTAR",
                new Color(0.24f, 0.28f, 0.38f, 1f), new Color(0.52f, 0.60f, 0.74f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-34f, -34f), new Vector2(170f, 60f), 22,
                VoltarDosMapas);

            var gridObj = new GameObject("GridMapas");
            gridObj.transform.SetParent(moldura.transform, false);
            var gridRect = gridObj.AddComponent<RectTransform>();
            gridRect.anchorMin = Vector2.zero;
            gridRect.anchorMax = Vector2.one;
            gridRect.offsetMin = new Vector2(30f, 30f);
            gridRect.offsetMax = new Vector2(-30f, -160f);

            var grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(250f, 290f);
            grid.spacing = new Vector2(16f, 24f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;

            foreach (var elemento in OrdemMapas)
                CriarCardMapa(gridObj.transform, elemento);
            CriarCardMapa(gridObj.transform, null);
        }

        private void CriarCardMapa(Transform pai, Elemento? elemento)
        {
            bool aleatorio = !elemento.HasValue;
            Color corBorda = aleatorio ? new Color(1.0f, 0.86f, 0.28f, 1f) : elemento.Value.ObterCor();
            string nome = aleatorio ? "ALEATÓRIO" : FabricaMapa.ObterTema(elemento.Value).Nome.ToUpperInvariant();
            string subtitulo = aleatorio ? "SORTEIA A CADA PARTIDA"
                : elemento.Value == Elemento.Neutro ? "INIMIGOS SEM ELEMENTO"
                : $"INIMIGOS DE {elemento.Value.ObterNome().ToUpperInvariant()}";

            var (botao, _, textoBotao) = CriarBotaoRetroDetalhado(pai, $"CardMapa_{nome}", "",
                new Color(0.12f, 0.15f, 0.22f, 1f), corBorda,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(250f, 290f), 18,
                () => IniciarNoMapa(elemento));
            if (textoBotao != null) textoBotao.text = "";

            // Miniatura do cenário (gerada em baixa resolução para abrir rápido)
            var miniObj = new GameObject("Miniatura");
            miniObj.transform.SetParent(botao.transform, false);
            var miniRect = miniObj.AddComponent<RectTransform>();
            miniRect.anchorMin = new Vector2(0.5f, 1f);
            miniRect.anchorMax = new Vector2(0.5f, 1f);
            miniRect.pivot = new Vector2(0.5f, 1f);
            miniRect.anchoredPosition = new Vector2(0f, -12f);
            miniRect.sizeDelta = new Vector2(226f, 134f);
            var miniImg = miniObj.AddComponent<Image>();
            miniImg.raycastTarget = false;
            if (aleatorio)
            {
                miniImg.color = new Color(0.07f, 0.09f, 0.14f, 1f);
                CriarTextoRetro(miniObj.transform, "Interrogacao", "?", 96, TextAnchor.MiddleCenter,
                    corBorda, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            }
            else
            {
                miniImg.sprite = FabricaMapa.CriarChao(Caminho.PontosPadrao, elemento.Value, 5);
                miniImg.preserveAspect = true;
            }

            var nomeTxt = CriarTextoRetro(botao.transform, "NomeMapa", nome, 20, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 70f), new Vector2(-16f, 60f));
            nomeTxt.raycastTarget = false;

            var subTxt = CriarTextoRetro(botao.transform, "ElementoMapa", subtitulo, 15, TextAnchor.MiddleCenter,
                corBorda, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(-16f, 44f));
            subTxt.raycastTarget = false;
        }

        private void ConstruirMenuPrincipal(Transform pai)
        {
            _telaMenuPrincipal = new GameObject("MenuPrincipal");
            _telaMenuPrincipal.transform.SetParent(pai, false);
            var rect = _telaMenuPrincipal.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Moldura retrô central
            var moldura = CriarPainelComBorda(_telaMenuPrincipal.transform, "MolduraMenu",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(940f, 690f),
                new Color(0.28f, 0.72f, 1.0f, 0.9f), new Color(0.10f, 0.13f, 0.20f, 0.96f), 6f);

            // Título pixel-art "TOWER DEFENSE"
            var tituloObj = new GameObject("TituloPixel");
            tituloObj.transform.SetParent(moldura.transform, false);
            var tituloRect = tituloObj.AddComponent<RectTransform>();
            tituloRect.anchorMin = new Vector2(0.5f, 1f);
            tituloRect.anchorMax = new Vector2(0.5f, 1f);
            tituloRect.pivot = new Vector2(0.5f, 1f);
            tituloRect.anchoredPosition = new Vector2(0f, -58f);
            tituloRect.sizeDelta = new Vector2(820f, 130f);

            var tituloImg = tituloObj.AddComponent<Image>();
            tituloImg.sprite = FabricaFontePixel.CriarSpriteTextoPixel(
                "TOWER DEFENSE",
                new Color(1.0f, 0.86f, 0.28f, 1f),
                new Color(0.18f, 0.10f, 0.04f, 1f));
            tituloImg.preserveAspect = true;

            // Linha decorativa pixelada abaixo do título
            CriarPainel(moldura.transform, "DivisorTitulo",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -202f), new Vector2(640f, 6f), new Color(0.28f, 0.72f, 1.0f, 0.75f));

            // 3 Botões principais: Jogar, Personagens, Sair
            CriarBotaoRetro(moldura.transform, "BotaoJogar", "JOGAR",
                new Color(0.16f, 0.64f, 0.34f, 1f), new Color(0.32f, 0.92f, 0.52f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(420f, 84f), 32,
                AoClicarJogar);

            CriarBotaoRetro(moldura.transform, "BotaoPersonagens", "PERSONAGENS",
                new Color(0.18f, 0.48f, 0.82f, 1f), new Color(0.42f, 0.78f, 1.0f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -68f), new Vector2(420f, 84f), 30,
                AbrirTelaPersonagens);

#if !UNITY_WEBGL
            CriarBotaoRetro(moldura.transform, "BotaoSair", "SAIR",
                new Color(0.72f, 0.20f, 0.24f, 1f), new Color(1.0f, 0.42f, 0.45f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -176f), new Vector2(420f, 84f), 30,
                AoClicarSair);
#endif

            // Aviso / status da equipe na base do menu
            _textoAvisoMenu = CriarTextoRetro(moldura.transform, "AvisoMenu", "", 20, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.42f, 0.42f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(-40f, 42f));

            AtualizarResumoEquipeMenu();
        }

        private void ConstruirTelaPersonagens(Transform pai)
        {
            _telaPersonagens = new GameObject("TelaPersonagens");
            _telaPersonagens.transform.SetParent(pai, false);
            var rect = _telaPersonagens.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var moldura = CriarPainelComBorda(_telaPersonagens.transform, "MolduraPersonagens",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1380f, 820f),
                new Color(0.28f, 0.72f, 1.0f, 0.9f), new Color(0.09f, 0.12f, 0.18f, 0.97f), 6f);

            // Cabeçalho pixel-art "PERSONAGENS"
            var tituloObj = new GameObject("TituloPersonagensPixel");
            tituloObj.transform.SetParent(moldura.transform, false);
            var tituloRect = tituloObj.AddComponent<RectTransform>();
            tituloRect.anchorMin = new Vector2(0f, 1f);
            tituloRect.anchorMax = new Vector2(0f, 1f);
            tituloRect.pivot = new Vector2(0f, 1f);
            tituloRect.anchoredPosition = new Vector2(36f, -28f);
            tituloRect.sizeDelta = new Vector2(520f, 76f);

            var tituloImg = tituloObj.AddComponent<Image>();
            tituloImg.sprite = FabricaFontePixel.CriarSpriteTextoPixel(
                "PERSONAGENS",
                new Color(0.45f, 0.85f, 1.0f, 1f),
                new Color(0.06f, 0.12f, 0.22f, 1f));
            tituloImg.preserveAspect = true;

            _textoContadorEquipados = CriarTextoRetro(moldura.transform, "ContadorEquipados",
                "EQUIPADOS: 1 / 5", 24, TextAnchor.MiddleRight,
                new Color(1.0f, 0.86f, 0.30f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-230f, -44f), new Vector2(320f, 44f));

            // Botão Voltar
            CriarBotaoRetro(moldura.transform, "BotaoVoltar", "VOLTAR",
                new Color(0.24f, 0.28f, 0.38f, 1f), new Color(0.52f, 0.60f, 0.74f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-34f, -34f), new Vector2(170f, 60f), 22,
                VoltarAoMenuPrincipal);

            // Divisor horizontal
            CriarPainel(moldura.transform, "DivisorCabecalho",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -120f), new Vector2(-60f, 4f), new Color(0.26f, 0.36f, 0.52f, 0.9f));

            // Coluna Esquerda: Lista rolável (ScrollRect) de Personagens
            var painelLista = CriarPainel(moldura.transform, "PainelListaPersonagens",
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(36f, -52f), new Vector2(620f, -180f), new Color(0.07f, 0.09f, 0.14f, 0.95f));

            CriarTextoRetro(painelLista.transform, "SubtituloLista", "ESCOLHA UM PERSONAGEM (ROLE A LISTA):", 19,
                TextAnchor.UpperLeft, new Color(0.72f, 0.80f, 0.92f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-32f, 30f));

            // Viewport com RectMask2D
            var viewportObj = new GameObject("ViewportPersonagens");
            viewportObj.transform.SetParent(painelLista.transform, false);
            var viewportRect = viewportObj.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(14f, 14f);
            viewportRect.offsetMax = new Vector2(-30f, -50f);
            var viewportImg = viewportObj.AddComponent<Image>();
            viewportImg.color = new Color(0f, 0f, 0f, 0f);
            viewportObj.AddComponent<RectMask2D>();

            var gridObj = new GameObject("GridPersonagens");
            gridObj.transform.SetParent(viewportObj.transform, false);
            var gridRect = gridObj.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0f, 1f);
            gridRect.anchorMax = new Vector2(1f, 1f);
            gridRect.pivot = new Vector2(0.5f, 1f);
            gridRect.anchoredPosition = Vector2.zero;
            gridRect.sizeDelta = Vector2.zero;

            var grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(176f, 192f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(4, 4, 4, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            var fitter = gridObj.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Barra de rolagem vertical
            var sbTrack = CriarPainel(painelLista.transform, "ScrollbarLista",
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-8f, -18f), new Vector2(14f, -64f), new Color(0.14f, 0.18f, 0.26f, 0.9f));
            var sbArea = new GameObject("SlidingArea");
            sbArea.transform.SetParent(sbTrack.transform, false);
            var sbAreaRect = sbArea.AddComponent<RectTransform>();
            sbAreaRect.anchorMin = Vector2.zero;
            sbAreaRect.anchorMax = Vector2.one;
            sbAreaRect.offsetMin = new Vector2(2f, 2f);
            sbAreaRect.offsetMax = new Vector2(-2f, -2f);
            var sbHandleObj = CriarPainel(sbArea.transform, "Handle",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.36f, 0.72f, 1.0f, 0.92f));
            var scrollbar = sbTrack.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = sbHandleObj.GetComponent<RectTransform>();
            scrollbar.targetGraphic = sbHandleObj.GetComponent<Image>();

            var scrollRect = painelLista.AddComponent<ScrollRect>();
            scrollRect.content = gridRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 45f;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            _listaCardsContainer = gridObj.transform;

            // Coluna Direita: Ficha detalhada (Atributos, Limite, Poder) + Botão Equipar / Desequipar
            var painelDetalhes = CriarPainel(moldura.transform, "PainelDetalhesPersonagem",
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-36f, -52f), new Vector2(660f, -180f), new Color(0.07f, 0.09f, 0.14f, 0.95f));

            // Quadro do sprite
            var molduraSprite = CriarPainelComBorda(painelDetalhes.transform, "MolduraSpriteDetalhe",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -18f), new Vector2(114f, 114f),
                new Color(0.32f, 0.64f, 0.92f, 0.9f), new Color(0.12f, 0.16f, 0.24f, 1f), 4f);

            var spriteObj = new GameObject("SpritePersonagem");
            spriteObj.transform.SetParent(molduraSprite.transform, false);
            var spRect = spriteObj.AddComponent<RectTransform>();
            spRect.anchorMin = new Vector2(0.5f, 0.5f);
            spRect.anchorMax = new Vector2(0.5f, 0.5f);
            spRect.sizeDelta = new Vector2(82f, 82f);
            _detalheSprite = spriteObj.AddComponent<Image>();
            _detalheSprite.preserveAspect = true;

            _detalheNome = CriarTextoRetro(painelDetalhes.transform, "NomeDetalhe", "PERSONAGEM", 28,
                TextAnchor.MiddleLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(154f, -22f), new Vector2(-254f, 38f));

            _detalheStatus = CriarTextoRetro(painelDetalhes.transform, "StatusDetalhe", "EQUIPADO", 20,
                TextAnchor.MiddleLeft, new Color(0.32f, 0.92f, 0.52f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(154f, -66f), new Vector2(-254f, 30f));

            // Círculo colorido com o símbolo do respectivo elemento do personagem
            _badgeElementoDetalhe = PainelGuiaDoJogo.CriarBadgeElemento(
                painelDetalhes.transform, "BadgeElementoDetalhe",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -26f), 62f, Elemento.Raio);

            // Categorias de atributos do personagem (inclui Limite por mapa)
            float y = -146f;
            float passo = 40f;
            _detalheCusto = CriarLinhaInfo(painelDetalhes.transform, "CUSTO", new Color(1.0f, 0.85f, 0.30f, 1f), y);
            _detalheDano = CriarLinhaInfo(painelDetalhes.transform, "DANO", new Color(1.0f, 0.48f, 0.38f, 1f), y - passo * 1);
            _detalheAlcance = CriarLinhaInfo(painelDetalhes.transform, "ALCANCE", new Color(0.45f, 0.84f, 1.0f, 1f), y - passo * 2);
            _detalheCadencia = CriarLinhaInfo(painelDetalhes.transform, "CADÊNCIA", new Color(1.0f, 0.86f, 0.42f, 1f), y - passo * 3);
            _detalheLimite = CriarLinhaInfo(painelDetalhes.transform, "LIMITE NO MAPA", new Color(0.84f, 0.66f, 1.0f, 1f), y - passo * 4);

            // Caixa do Poder Passivo na ficha
            var painelPoder = CriarPainel(painelDetalhes.transform, "PainelPoderDetalhe",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -352f), new Vector2(604f, 168f), new Color(0.10f, 0.14f, 0.22f, 0.96f));

            CriarPainel(painelPoder.transform, "FaixaPoder",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 4f), new Color(0.32f, 0.78f, 1.0f, 0.9f));

            _detalheNomePoder = CriarTextoRetro(painelPoder.transform, "NomePoderDetalhe", "PODER", 19,
                TextAnchor.MiddleLeft, new Color(1.0f, 0.86f, 0.34f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -10f), new Vector2(-32f, 28f));

            _detalheDescricaoPoder = CriarTextoRetro(painelPoder.transform, "DescricaoPoderDetalhe", "-", 16,
                TextAnchor.UpperLeft, new Color(0.86f, 0.91f, 0.98f, 0.96f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -42f), new Vector2(-32f, -50f));

            // Botão EQUIPAR (verde) / DESEQUIPAR (vermelho)
            (_botaoEquiparDesequipar, _fundoBotaoEquipar, _textoBotaoEquipar) = CriarBotaoRetroDetalhado(
                painelDetalhes.transform, "BotaoEquiparDesequipar", "EQUIPAR",
                CorBotaoEquipar, new Color(0.85f, 0.95f, 0.88f, 0.85f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(560f, 74f), 28,
                AoClicarEquiparOuDesequipar);
        }

        private void PopularListaPersonagens()
        {
            if (_listaCardsContainer == null) return;

            for (int i = _listaCardsContainer.childCount - 1; i >= 0; i--)
                Destroy(_listaCardsContainer.GetChild(i).gameObject);
            _cards.Clear();

            var disponiveis = GerenciadorDeEquipe.Disponiveis;
            for (int i = 0; i < disponiveis.Count; i++)
            {
                Torre prefab = disponiveis[i];
                CriarCardPersonagem(prefab);
            }

            if (_personagemEmFoco == null && disponiveis.Count > 0)
                _personagemEmFoco = disponiveis[0];
        }

        private void CriarCardPersonagem(Torre prefab)
        {
            var bordaObj = new GameObject($"Card_{prefab.NomePersonagem}");
            bordaObj.transform.SetParent(_listaCardsContainer, false);
            var bordaImg = bordaObj.AddComponent<Image>();
            bordaImg.color = new Color(0.28f, 0.34f, 0.44f, 1f);

            var fundoObj = new GameObject("Fundo");
            fundoObj.transform.SetParent(bordaObj.transform, false);
            var fundoRect = fundoObj.AddComponent<RectTransform>();
            fundoRect.anchorMin = Vector2.zero;
            fundoRect.anchorMax = Vector2.one;
            fundoRect.offsetMin = new Vector2(4f, 4f);
            fundoRect.offsetMax = new Vector2(-4f, -4f);
            var fundoImg = fundoObj.AddComponent<Image>();
            fundoImg.color = new Color(0.12f, 0.15f, 0.22f, 1f);

            // Ícone quadrado
            var iconeObj = new GameObject("Icone");
            iconeObj.transform.SetParent(fundoObj.transform, false);
            var iconeRect = iconeObj.AddComponent<RectTransform>();
            iconeRect.anchorMin = new Vector2(0.5f, 0.65f);
            iconeRect.anchorMax = new Vector2(0.5f, 0.65f);
            iconeRect.sizeDelta = new Vector2(64f, 64f);
            var iconeImg = iconeObj.AddComponent<Image>();
            iconeImg.sprite = prefab.SpriteVisual;
            iconeImg.color = prefab.CorBase;
            iconeImg.preserveAspect = true;

            // Mini círculo com o símbolo do elemento no canto superior direito do card
            PainelGuiaDoJogo.CriarBadgeElemento(fundoObj.transform, "BadgeElementoCard",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-8f, -8f), 28f, prefab.Elemento);

            CriarTextoRetro(fundoObj.transform, "Nome", prefab.NomePersonagem, 18, TextAnchor.MiddleCenter,
                Color.white,
                new Vector2(0f, 0.24f), new Vector2(1f, 0.44f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-10f, 0f));

            var badge = CriarTextoRetro(fundoObj.transform, "Badge", "", 15, TextAnchor.MiddleCenter,
                new Color(0.32f, 0.92f, 0.52f, 1f),
                new Vector2(0f, 0.04f), new Vector2(1f, 0.24f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            var botao = bordaObj.AddComponent<Button>();
            botao.targetGraphic = fundoImg;
            Torre capturado = prefab;
            botao.onClick.AddListener(() => SelecionarPersonagem(capturado));

            _cards.Add(new CardPersonagemUI
            {
                Prefab = prefab,
                Borda = bordaImg,
                Fundo = fundoImg,
                Badge = badge
            });
        }

        private void AtualizarEstadoPersonagens()
        {
            if (_textoContadorEquipados != null)
                _textoContadorEquipados.text = $"EQUIPADOS: {GerenciadorDeEquipe.Equipados.Count} / {GerenciadorDeEquipe.MaxEquipados}";

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool selecionado = card.Prefab == _personagemEmFoco;
                bool equipado = GerenciadorDeEquipe.EstaEquipado(card.Prefab);

                card.Borda.color = selecionado
                    ? new Color(1.0f, 0.86f, 0.30f, 1f)
                    : (equipado ? new Color(0.24f, 0.78f, 0.42f, 1f) : new Color(0.26f, 0.32f, 0.42f, 1f));

                card.Fundo.color = selecionado
                    ? new Color(0.16f, 0.24f, 0.36f, 1f)
                    : new Color(0.11f, 0.14f, 0.21f, 1f);

                card.Badge.text = equipado ? "[EQUIPADO]" : $"${card.Prefab.CustoOuro}";
                card.Badge.color = equipado
                    ? new Color(0.32f, 0.92f, 0.52f, 1f)
                    : new Color(1.0f, 0.84f, 0.30f, 1f);
            }

            AtualizarPainelDetalhes();
            AtualizarResumoEquipeMenu();
        }

        private void AtualizarPainelDetalhes()
        {
            if (_personagemEmFoco == null)
            {
                _detalheNome.text = "NENHUM PERSONAGEM";
                _detalheStatus.text = "Crie Prefabs em Resources/Prefabs";
                _badgeElementoDetalhe.DefinirVisivel(false);
                _detalheLimite.text = "-";
                _detalheNomePoder.text = "PODER";
                _detalheDescricaoPoder.text = "-";
                _botaoEquiparDesequipar.interactable = false;
                _fundoBotaoEquipar.color = CorBotaoDesabilitado;
                return;
            }

            bool equipado = GerenciadorDeEquipe.EstaEquipado(_personagemEmFoco);
            bool equipeCheia = !equipado && GerenciadorDeEquipe.Equipados.Count >= GerenciadorDeEquipe.MaxEquipados;

            _detalheSprite.sprite = _personagemEmFoco.SpriteVisual;
            _detalheSprite.color = _personagemEmFoco.CorBase;
            _detalheNome.text = _personagemEmFoco.NomePersonagem.ToUpperInvariant();
            _detalheStatus.text = equipado ? "STATUS: EQUIPADO" : "STATUS: DISPONÍVEL";
            _detalheStatus.color = equipado
                ? new Color(0.32f, 0.92f, 0.52f, 1f)
                : new Color(0.70f, 0.78f, 0.88f, 1f);

            _badgeElementoDetalhe.DefinirVisivel(true);
            _badgeElementoDetalhe.DefinirElemento(_personagemEmFoco.Elemento);
            _detalheCusto.text = $"${_personagemEmFoco.CustoOuro}";
            _detalheDano.text = $"{_personagemEmFoco.DanoPorTiro}";
            _detalheAlcance.text = $"{_personagemEmFoco.Alcance:0.0}";
            float tps = _personagemEmFoco.IntervaloDisparo > 0f ? 1f / _personagemEmFoco.IntervaloDisparo : 0f;
            _detalheCadencia.text = $"{_personagemEmFoco.IntervaloDisparo:0.00}s ({tps:0.0}/s)";
            int limite = _personagemEmFoco.LimitePorMapa;
            _detalheLimite.text = limite == 1 ? "MÁX. 1 NO MAPA" : $"MÁX. {limite} NO MAPA";

            var poder = _personagemEmFoco.GetComponent<PoderPersonagem>();
            if (poder != null)
            {
                string req = poder.TemSegundoPoder
                    ? $"UPG {poder.NivelDesbloqueio} / UPG {poder.NivelSegundoPoder}"
                    : $"UPG {poder.NivelDesbloqueio}";
                _detalheNomePoder.text = $"PODER: {poder.NomePoder.ToUpperInvariant()} ({req})";
                _detalheDescricaoPoder.text = string.IsNullOrEmpty(poder.Descricao) ? "Habilidade passiva ativa em combate." : poder.Descricao;
            }
            else
            {
                _detalheNomePoder.text = "PODER: NENHUM";
                _detalheDescricaoPoder.text = "Personagem sem habilidade passiva adicional.";
            }

            if (equipado)
            {
                _botaoEquiparDesequipar.interactable = true;
                _fundoBotaoEquipar.color = CorBotaoDesequipar;
                _textoBotaoEquipar.text = "DESEQUIPAR";
            }
            else if (equipeCheia)
            {
                _botaoEquiparDesequipar.interactable = false;
                _fundoBotaoEquipar.color = CorBotaoDesabilitado;
                _textoBotaoEquipar.text = "EQUIPE CHEIA (5/5)";
            }
            else
            {
                _botaoEquiparDesequipar.interactable = true;
                _fundoBotaoEquipar.color = CorBotaoEquipar;
                _textoBotaoEquipar.text = "EQUIPAR";
            }
        }

        private void AtualizarResumoEquipeMenu()
        {
            if (_textoAvisoMenu == null) return;

            int qtd = GerenciadorDeEquipe.Equipados.Count;
            if (qtd > 0)
            {
                _textoAvisoMenu.color = new Color(0.68f, 0.80f, 0.94f, 0.95f);
                _textoAvisoMenu.text = $"EQUIPE PRONTA: {qtd} / {GerenciadorDeEquipe.MaxEquipados} PERSONAGEM(NS) EQUIPADO(S)";
            }
            else
            {
                _textoAvisoMenu.color = new Color(1.0f, 0.42f, 0.42f, 1f);
                _textoAvisoMenu.text = "NENHUM PERSONAGEM EQUIPADO — ABRA 'PERSONAGENS' PARA EQUIPAR!";
            }
        }

        // --- Auxiliares de UI retrô ---

        private Text CriarLinhaInfo(Transform pai, string rotulo, Color corValor, float posY)
        {
            var linha = CriarPainel(pai, $"Linha_{rotulo}",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, posY), new Vector2(604f, 36f), new Color(0.11f, 0.15f, 0.22f, 0.95f));

            CriarTextoRetro(linha.transform, "Rotulo", rotulo, 18, TextAnchor.MiddleLeft,
                new Color(0.76f, 0.84f, 0.92f, 1f),
                new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(16f, 0f), Vector2.zero);

            return CriarTextoRetro(linha.transform, "Valor", "-", 20, TextAnchor.MiddleRight,
                corValor,
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-16f, 0f), Vector2.zero);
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

        private GameObject CriarPainelComBorda(Transform pai, string nome, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color corBorda, Color corInterna, float espessura)
        {
            var borda = CriarPainel(pai, nome, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, corBorda);
            var interno = new GameObject("Interno");
            interno.transform.SetParent(borda.transform, false);
            var rect = interno.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(espessura, espessura);
            rect.offsetMax = new Vector2(-espessura, -espessura);

            var img = interno.AddComponent<Image>();
            img.color = corInterna;
            return interno;
        }

        private Text CriarTextoRetro(Transform pai, string nome, string conteudo, int tamanhoFonte,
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
            txt.font = _fonteRetro;
            txt.text = conteudo;
            txt.fontSize = tamanhoFonte;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = alinhamento;
            txt.color = cor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            var sombra = obj.AddComponent<Shadow>();
            sombra.effectColor = new Color(0f, 0f, 0f, 0.75f);
            sombra.effectDistance = new Vector2(2f, -2f);

            return txt;
        }

        private Button CriarBotaoRetro(Transform pai, string nome, string rotulo, Color corFundo, Color corBorda,
            Vector2 anchor, Vector2 anchoredPos, Vector2 sizeDelta, int tamanhoFonte, UnityAction aoClicar)
        {
            var (botao, _, _) = CriarBotaoRetroDetalhado(pai, nome, rotulo, corFundo, corBorda,
                anchor, anchor, anchor, anchoredPos, sizeDelta, tamanhoFonte, aoClicar);
            return botao;
        }

        private Button CriarBotaoRetro(Transform pai, string nome, string rotulo, Color corFundo, Color corBorda,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            int tamanhoFonte, UnityAction aoClicar)
        {
            var (botao, _, _) = CriarBotaoRetroDetalhado(pai, nome, rotulo, corFundo, corBorda,
                anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, tamanhoFonte, aoClicar);
            return botao;
        }

        private (Button, Image, Text) CriarBotaoRetroDetalhado(Transform pai, string nome, string rotulo,
            Color corFundo, Color corBorda, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, int tamanhoFonte, UnityAction aoClicar)
        {
            var bordaObj = CriarPainel(pai, nome, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, corBorda);

            var internoObj = new GameObject("FundoBotao");
            internoObj.transform.SetParent(bordaObj.transform, false);
            var rect = internoObj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4f, 4f);
            rect.offsetMax = new Vector2(-4f, -4f);

            var fundoImg = internoObj.AddComponent<Image>();
            fundoImg.color = corFundo;

            var botao = bordaObj.AddComponent<Button>();
            botao.targetGraphic = fundoImg;
            botao.onClick.AddListener(aoClicar);

            var txt = CriarTextoRetro(internoObj.transform, "Rotulo", rotulo, tamanhoFonte, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            return (botao, fundoImg, txt);
        }
    }
}
