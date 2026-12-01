using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
        private static readonly Color CorBotaoInicialGratis = new Color(0.12f, 0.58f, 0.78f, 1f);
        private static readonly Color CorBotaoComprar = new Color(0.84f, 0.56f, 0.10f, 1f);
        private static readonly Color CorBotaoDesabilitado = new Color(0.28f, 0.30f, 0.36f, 0.9f);

        private Font _fonteRetro;
        private GameObject _telaMenuPrincipal;
        private GameObject _telaPersonagens;
        private GameObject _telaMapas;
        private GameObject _painelAvisoSemEquipe;
        private Text _textoCorpoAvisoSemEquipe;
        private GameObject _painelAvisoIniciais;

        private Text _textoAvisoMenu;
        private Text _textoContadorEquipados;
        private Text _textoEstrelasPersonagens;
        private GameObject _badgeEscolhasIniciais;
        private Text _textoEscolhasIniciais;
        private Image _bordaBotaoDificuldade;
        private Image _fundoBotaoDificuldade;
        private Text _textoBotaoDificuldade;
        private Text _textoContadorTime;
        private Text _textoContadorFiltrados;
        private Transform _listaCardsContainer;
        private ScrollRect _scrollListaPersonagens;

        // Pesquisa e Filtros combináveis (Nome + Elementos + Séries)
        private InputField _inputPesquisa;
        private GameObject _painelFiltros;
        private Image _fundoBotaoFiltros;
        private Text _textoBotaoFiltros;
        private Transform _containerFiltrosSeries;
        private string _textoPesquisa = "";
        private readonly HashSet<Elemento> _filtrosElementos = new HashSet<Elemento>();
        private readonly HashSet<string> _filtrosSeries = new HashSet<string>();
        private readonly List<BotaoFiltroElementoUI> _botoesFiltroElemento = new List<BotaoFiltroElementoUI>();
        private readonly List<BotaoFiltroSerieUI> _botoesFiltroSerie = new List<BotaoFiltroSerieUI>();

        // Barra "Meu Time" (5 slots equipados sempre visíveis)
        private readonly List<SlotTimeUI> _slotsMeuTime = new List<SlotTimeUI>();

        // Painel de detalhes do personagem selecionado
        private Image _detalheSprite;
        private Text _detalheNome;
        private Text _detalheSerie;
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

        private static readonly Elemento[] TodosElementosFiltro =
        {
            Elemento.Fogo, Elemento.Agua, Elemento.Gelo, Elemento.Raio, Elemento.Luz,
            Elemento.Escuridao, Elemento.Terra, Elemento.Vento, Elemento.Neutro
        };

        private class CardPersonagemUI
        {
            public GameObject Raiz;
            public Torre Prefab;
            public string NomeNormalizado;
            public Image Borda;
            public Image Fundo;
            public Image IconeSprite;
            public GameObject OverlayCadeado;
            public Text Badge;
        }

        private class SlotTimeUI
        {
            public Image Borda;
            public Image Fundo;
            public GameObject ConteudoOcupado;
            public GameObject ConteudoVazio;
            public Image SpriteIcone;
            public BadgeElementoUI BadgeElemento;
            public Text Nome;
            public Text SubInfo;
            public Button Botao;
            public Torre PrefabAtual;
        }

        private class BotaoFiltroElementoUI
        {
            public Elemento Elemento;
            public Image Borda;
            public Image Fundo;
        }

        private class BotaoFiltroSerieUI
        {
            public string Serie;
            public Image Borda;
            public Image Fundo;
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
            CentralDeAvisos.OnEstrelasAlteradas += AoEstrelasAlteradas;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnEquipeAlterada -= AoEquipeAlterada;
            CentralDeAvisos.OnEstrelasAlteradas -= AoEstrelasAlteradas;
        }

        private void Start()
        {
            PopularListaPersonagens();
            AtualizarEstadoPersonagens();
        }

        private void AoEquipeAlterada()
        {
            if (ListaDisponiveisMudou())
                PopularListaPersonagens();

            AtualizarEstadoPersonagens();
        }

        private bool ListaDisponiveisMudou()
        {
            var disponiveis = GerenciadorDeEquipe.Disponiveis;
            if (disponiveis.Count != _cards.Count)
                return true;

            for (int i = 0; i < disponiveis.Count; i++)
            {
                if (_cards[i].Prefab != disponiveis[i])
                    return true;
            }
            return false;
        }

        private void AoEstrelasAlteradas(int estrelasAtuais, int variacao)
        {
            AtualizarEstadoPersonagens();
        }

        // --- Navegação e Ações ---

        private void AoClicarJogar()
        {
            if (GerenciadorDeEquipe.Equipados.Count == 0)
            {
                MostrarAvisoSemEquipe();
                return;
            }

            if (_textoAvisoMenu != null)
                _textoAvisoMenu.text = "";
            AtualizarBotaoDificuldade();
            _telaMenuPrincipal.SetActive(false);
            _telaMapas.SetActive(true);
        }

        private void MostrarAvisoSemEquipe()
        {
            bool semNenhum = GerenciadorDeEquipe.TotalDesbloqueados == 0;
            if (_textoAvisoMenu != null)
            {
                _textoAvisoMenu.color = new Color(1.0f, 0.42f, 0.42f, 1f);
                _textoAvisoMenu.text = semNenhum
                    ? "ESCOLHA SEUS 2 PERSONAGENS INICIAIS EM 'PERSONAGENS' ANTES DE JOGAR!"
                    : "EQUIPE PELO MENOS 1 PERSONAGEM ANTES DE JOGAR!";
            }

            if (_textoCorpoAvisoSemEquipe != null)
            {
                _textoCorpoAvisoSemEquipe.text = semNenhum
                    ? "Você não tem personagens equipados!\n\nAbra a aba PERSONAGENS para escolher seus 2 personagens iniciais gratuitamente antes de iniciar uma fase."
                    : "Você não tem personagens equipados no time!\n\nAbra a aba PERSONAGENS e equipe pelo menos 1 personagem antes de iniciar uma fase.";
            }

            if (_painelAvisoSemEquipe != null)
                _painelAvisoSemEquipe.SetActive(true);
        }

        private void IniciarNaFase(int numeroFase)
        {
            if (GerenciadorDeEquipe.Equipados.Count == 0)
            {
                _telaMapas.SetActive(false);
                _telaMenuPrincipal.SetActive(true);
                MostrarAvisoSemEquipe();
                return;
            }

            SelecaoDeMapa.EscolherFase(numeroFase);
            Destroy(gameObject);
            InicializadorDoJogo.IniciarPartida();
        }

        private void AoClicarAlternarDificuldade()
        {
            SelecaoDeMapa.AlternarDificuldade();
            AtualizarBotaoDificuldade();
        }

        private void AtualizarBotaoDificuldade()
        {
            DificuldadeJogo dif = SelecaoDeMapa.DificuldadeEscolhida;
            Color cor = dif.ObterCor();

            if (_textoBotaoDificuldade != null)
                _textoBotaoDificuldade.text = $"DIFICULDADE: {dif.ObterNome().ToUpperInvariant()} ({dif.ObterResumoVida()})";
            if (_bordaBotaoDificuldade != null)
                _bordaBotaoDificuldade.color = cor;
            if (_fundoBotaoDificuldade != null)
                _fundoBotaoDificuldade.color = new Color(cor.r * 0.32f, cor.g * 0.32f, cor.b * 0.32f, 1f);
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
            if (_painelAvisoSemEquipe != null)
                _painelAvisoSemEquipe.SetActive(false);

            _telaMenuPrincipal.SetActive(false);
            _telaMapas.SetActive(false);
            _telaPersonagens.SetActive(true);
            if (ListaDisponiveisMudou())
                PopularListaPersonagens();
            AtualizarEstadoPersonagens();

            // Primeira vez abrindo a aba de Personagens: avisa que o jogador pode escolher 2 iniciais grátis
            if (!GerenciadorDeEstrelas.AvisoIniciaisExibido && GerenciadorDeEquipe.TemEscolhaInicialDisponivel)
            {
                GerenciadorDeEstrelas.MarcarAvisoIniciaisExibido();
                if (_painelAvisoIniciais != null)
                    _painelAvisoIniciais.SetActive(true);
            }
        }

        private void VoltarAoMenuPrincipal()
        {
            if (_painelFiltros != null)
                _painelFiltros.SetActive(false);
            if (_painelAvisoIniciais != null)
                _painelAvisoIniciais.SetActive(false);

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

            if (!GerenciadorDeEquipe.EstaDesbloqueado(_personagemEmFoco))
            {
                GerenciadorDeEquipe.TentarDesbloquear(_personagemEmFoco, out _);
                return;
            }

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
            var painelCodigoSecreto = gameObject.AddComponent<PainelCodigoSecreto>();
            painelCodigoSecreto.Construir(_telaPersonagens.transform, _fonteRetro);
            ConstruirTelaMapas(canvasObj.transform);
            ConstruirModalAvisoSemEquipe(canvasObj.transform);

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

        // --- Tela de seleção de fases (5 fases sequenciais + seletor de dificuldade) ---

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
                Vector2.zero, new Vector2(1780f, 820f),
                new Color(0.28f, 0.72f, 1.0f, 0.9f), new Color(0.08f, 0.11f, 0.17f, 0.98f), 6f);

            var tituloObj = new GameObject("TituloMapasPixel");
            tituloObj.transform.SetParent(moldura.transform, false);
            var tituloRect = tituloObj.AddComponent<RectTransform>();
            tituloRect.anchorMin = new Vector2(0f, 1f);
            tituloRect.anchorMax = new Vector2(0f, 1f);
            tituloRect.pivot = new Vector2(0f, 1f);
            tituloRect.anchoredPosition = new Vector2(34f, -24f);
            tituloRect.sizeDelta = new Vector2(580f, 70f);
            var tituloImg = tituloObj.AddComponent<Image>();
            tituloImg.sprite = FabricaFontePixel.CriarSpriteTextoPixel(
                "ESCOLHA A FASE",
                new Color(1.0f, 0.86f, 0.28f, 1f),
                new Color(0.18f, 0.10f, 0.04f, 1f));
            tituloImg.preserveAspect = true;

            CriarTextoRetro(moldura.transform, "DicaMapas",
                "5 FASES SEQUENCIAIS • 15 ONDAS POR FASE • A DIFICULDADE ESCALA A VIDA DE TODOS OS INIMIGOS E CHEFES", 18,
                TextAnchor.MiddleLeft, new Color(0.74f, 0.82f, 0.94f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(36f, -106f), new Vector2(-72f, 30f));

            // Botão de Dificuldade (alterna entre Fácil 0,5x, Normal 1x e Difícil 2x)
            var (btnDif, fundoDif, txtDif) = CriarBotaoRetroDetalhado(moldura.transform, "BotaoDificuldade",
                "DIFICULDADE: NORMAL (1x VIDA)",
                new Color(0.10f, 0.24f, 0.36f, 1f), new Color(0.28f, 0.70f, 1.00f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-224f, -28f), new Vector2(460f, 62f), 20,
                AoClicarAlternarDificuldade);
            _bordaBotaoDificuldade = btnDif.GetComponent<Image>();
            _fundoBotaoDificuldade = fundoDif;
            _textoBotaoDificuldade = txtDif;
            AtualizarBotaoDificuldade();

            CriarBotaoRetro(moldura.transform, "BotaoVoltarMapas", "VOLTAR",
                new Color(0.24f, 0.28f, 0.38f, 1f), new Color(0.52f, 0.60f, 0.74f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-34f, -28f), new Vector2(170f, 62f), 22,
                VoltarDosMapas);

            CriarPainel(moldura.transform, "DivisorMapas",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -146f), new Vector2(-68f, 3f), new Color(0.26f, 0.36f, 0.52f, 0.9f));

            // Grade com as 5 fases lado a lado
            var gridObj = new GameObject("GridFases");
            gridObj.transform.SetParent(moldura.transform, false);
            var gridRect = gridObj.AddComponent<RectTransform>();
            gridRect.anchorMin = Vector2.zero;
            gridRect.anchorMax = Vector2.one;
            gridRect.offsetMin = new Vector2(34f, 32f);
            gridRect.offsetMax = new Vector2(-34f, -168f);

            var layout = gridObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var fases = ConfiguracaoDeFases.ObterTodas();
            for (int i = 0; i < fases.Length; i++)
                CriarCardFase(gridObj.transform, fases[i]);
        }

        private void CriarCardFase(Transform pai, DefinicaoFase fase)
        {
            Color corBorda = fase.CorDestaqueCard;
            int numeroFase = fase.Numero;

            var (botao, _, textoBotao) = CriarBotaoRetroDetalhado(pai, $"CardFase_{numeroFase}", "",
                new Color(0.11f, 0.14f, 0.21f, 1f), corBorda,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(322f, 590f), 18,
                () => IniciarNaFase(numeroFase));
            if (textoBotao != null) textoBotao.text = "";

            // Etiqueta superior "FASE 1..5"
            var faixaTopo = CriarPainel(botao.transform, "FaixaNumeroFase",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(-12f, 44f),
                new Color(corBorda.r * 0.25f, corBorda.g * 0.25f, corBorda.b * 0.25f, 0.95f));
            faixaTopo.GetComponent<Image>().raycastTarget = false;

            var numTxt = CriarTextoRetro(faixaTopo.transform, "NumeroFase", $"FASE {numeroFase}", 24,
                TextAnchor.MiddleCenter, corBorda,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            numTxt.raycastTarget = false;

            // Miniatura do cenário inicial da fase
            var miniObj = new GameObject("Miniatura");
            miniObj.transform.SetParent(botao.transform, false);
            var miniRect = miniObj.AddComponent<RectTransform>();
            miniRect.anchorMin = new Vector2(0.5f, 1f);
            miniRect.anchorMax = new Vector2(0.5f, 1f);
            miniRect.pivot = new Vector2(0.5f, 1f);
            miniRect.anchoredPosition = new Vector2(0f, -62f);
            miniRect.sizeDelta = new Vector2(292f, 174f);
            var miniImg = miniObj.AddComponent<Image>();
            miniImg.raycastTarget = false;
            miniImg.sprite = FabricaMapa.CriarChao(Caminho.PontosPadrao, fase.Parte1.TemaVisual, 5);
            miniImg.preserveAspect = true;

            // Nome da fase (Parte 1)
            var nomeTxt = CriarTextoRetro(botao.transform, "NomeFase",
                fase.Parte1.NomeExibido.ToUpperInvariant(), 23, TextAnchor.MiddleCenter,
                Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -252f), new Vector2(-24f, 64f));
            nomeTxt.raycastTarget = false;

            // Detalhes de ondas / modificadores / elites
            var detTxt = CriarTextoRetro(botao.transform, "DetalhesFase",
                fase.ResumoDetalhesCard, 15, TextAnchor.MiddleCenter,
                new Color(0.76f, 0.84f, 0.94f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -340f), new Vector2(-26f, 84f));
            detTxt.raycastTarget = false;

            // Faixa inferior "JOGAR"
            var barraJogar = CriarPainel(botao.transform, "BarraJogarFase",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(-36f, 54f),
                new Color(0.16f, 0.60f, 0.34f, 0.96f));
            barraJogar.GetComponent<Image>().raycastTarget = false;

            var jogarTxt = CriarTextoRetro(barraJogar.transform, "RotuloJogar",
                $"JOGAR FASE {numeroFase}", 21, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            jogarTxt.raycastTarget = false;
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

            // Tela inteira para facilitar visualização de cards, textos, time e filtros
            var moldura = CriarPainelComBorda(_telaPersonagens.transform, "MolduraPersonagens",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1880f, 1040f),
                new Color(0.28f, 0.72f, 1.0f, 0.9f), new Color(0.08f, 0.11f, 0.17f, 0.98f), 6f);

            // Cabeçalho pixel-art "PERSONAGENS"
            var tituloObj = new GameObject("TituloPersonagensPixel");
            tituloObj.transform.SetParent(moldura.transform, false);
            var tituloRect = tituloObj.AddComponent<RectTransform>();
            tituloRect.anchorMin = new Vector2(0f, 1f);
            tituloRect.anchorMax = new Vector2(0f, 1f);
            tituloRect.pivot = new Vector2(0f, 1f);
            tituloRect.anchoredPosition = new Vector2(28f, -12f);
            tituloRect.sizeDelta = new Vector2(440f, 58f);

            var tituloImg = tituloObj.AddComponent<Image>();
            tituloImg.sprite = FabricaFontePixel.CriarSpriteTextoPixel(
                "PERSONAGENS",
                new Color(0.45f, 0.85f, 1.0f, 1f),
                new Color(0.06f, 0.12f, 0.22f, 1f));
            tituloImg.preserveAspect = true;

            // Indicador de Estrelas (moeda persistente da loja)
            var painelEstrelas = CriarPainelComBorda(moldura.transform, "PainelEstrelasPersonagens",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(490f, -15f), new Vector2(280f, 52f),
                new Color(1.0f, 0.84f, 0.28f, 1f), new Color(0.14f, 0.12f, 0.08f, 0.96f), 3f);

            var estrelaIconeObj = new GameObject("IconeEstrelaPersonagens");
            estrelaIconeObj.transform.SetParent(painelEstrelas.transform, false);
            var estrelaIconeRect = estrelaIconeObj.AddComponent<RectTransform>();
            estrelaIconeRect.anchorMin = new Vector2(0f, 0.5f);
            estrelaIconeRect.anchorMax = new Vector2(0f, 0.5f);
            estrelaIconeRect.pivot = new Vector2(0f, 0.5f);
            estrelaIconeRect.anchoredPosition = new Vector2(14f, 0f);
            estrelaIconeRect.sizeDelta = new Vector2(30f, 30f);
            var estrelaIconeImg = estrelaIconeObj.AddComponent<Image>();
            estrelaIconeImg.sprite = FabricaSprites.IconeEstrela;
            estrelaIconeImg.color = new Color(1.0f, 0.88f, 0.28f, 1f);
            estrelaIconeImg.preserveAspect = true;

            _textoEstrelasPersonagens = CriarTextoRetro(painelEstrelas.transform, "TextoEstrelasPersonagens",
                "ESTRELAS: 0", 22, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.90f, 0.34f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            var estTxtRect = _textoEstrelasPersonagens.GetComponent<RectTransform>();
            estTxtRect.offsetMin = new Vector2(52f, 0f);
            estTxtRect.offsetMax = new Vector2(-10f, 0f);

            // Faixa de escolhas iniciais grátis (visível enquanto restar alguma escolha gratuita)
            _badgeEscolhasIniciais = CriarPainelComBorda(moldura.transform, "BadgeEscolhasIniciais",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(786f, -15f), new Vector2(440f, 52f),
                new Color(0.28f, 0.92f, 0.78f, 1f), new Color(0.08f, 0.20f, 0.24f, 0.96f), 3f);

            _textoEscolhasIniciais = CriarTextoRetro(_badgeEscolhasIniciais.transform, "TextoEscolhasIniciais",
                "INICIAIS GRÁTIS: 2 / 2", 20, TextAnchor.MiddleCenter,
                new Color(0.56f, 1.0f, 0.90f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-16f, 0f));

            _textoContadorEquipados = CriarTextoRetro(moldura.transform, "ContadorEquipados",
                "EQUIPADOS: 0 / 5", 24, TextAnchor.MiddleRight,
                new Color(1.0f, 0.86f, 0.30f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-268f, -20f), new Vector2(340f, 42f));

            // Botão Voltar (posicionado à esquerda do botão "?" do Guia do Jogo no canto superior direito)
            CriarBotaoRetro(moldura.transform, "BotaoVoltar", "VOLTAR",
                new Color(0.24f, 0.28f, 0.38f, 1f), new Color(0.52f, 0.60f, 0.74f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-92f, -14f), new Vector2(156f, 54f), 22,
                VoltarAoMenuPrincipal);

            // Divisor horizontal
            CriarPainel(moldura.transform, "DivisorCabecalho",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -78f), new Vector2(-56f, 3f), new Color(0.26f, 0.36f, 0.52f, 0.9f));

            // Faixa "MEU TIME" sempre visível (5 slots equipados clicáveis)
            ConstruirBarraMeuTime(moldura.transform);

            // Coluna Esquerda: Barra de Pesquisa + Botão Filtros + Lista rolável em 5 colunas
            var painelLista = CriarPainel(moldura.transform, "PainelListaPersonagens",
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.13f, 0.96f));
            var painelListaRect = painelLista.GetComponent<RectTransform>();
            painelListaRect.offsetMin = new Vector2(28f, 18f);
            painelListaRect.offsetMax = new Vector2(1178f, -200f);

            ConstruirBarraPesquisaEFiltros(painelLista.transform);

            _textoContadorFiltrados = CriarTextoRetro(painelLista.transform, "ContadorFiltrados",
                "EXIBINDO 0 / 0 PERSONAGENS", 17, TextAnchor.MiddleLeft,
                new Color(0.70f, 0.80f, 0.92f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -70f), new Vector2(-32f, 26f));

            // Viewport com RectMask2D
            var viewportObj = new GameObject("ViewportPersonagens");
            viewportObj.transform.SetParent(painelLista.transform, false);
            var viewportRect = viewportObj.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(14f, 14f);
            viewportRect.offsetMax = new Vector2(-30f, -100f);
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
            grid.cellSize = new Vector2(206f, 212f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(6, 6, 4, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            var fitter = gridObj.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Barra de rolagem vertical
            var sbTrack = CriarPainel(painelLista.transform, "ScrollbarLista",
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.14f, 0.18f, 0.26f, 0.9f));
            var sbTrackRect = sbTrack.GetComponent<RectTransform>();
            sbTrackRect.offsetMin = new Vector2(-24f, 14f);
            sbTrackRect.offsetMax = new Vector2(-8f, -100f);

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

            _scrollListaPersonagens = painelLista.AddComponent<ScrollRect>();
            _scrollListaPersonagens.content = gridRect;
            _scrollListaPersonagens.viewport = viewportRect;
            _scrollListaPersonagens.horizontal = false;
            _scrollListaPersonagens.vertical = true;
            _scrollListaPersonagens.movementType = ScrollRect.MovementType.Clamped;
            _scrollListaPersonagens.scrollSensitivity = 52f;
            _scrollListaPersonagens.verticalScrollbar = scrollbar;
            _scrollListaPersonagens.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            _listaCardsContainer = gridObj.transform;

            // Coluna Direita: Ficha detalhada (Atributos, Série, Limite, Poder) + Botão Equipar / Desequipar
            var painelDetalhes = CriarPainel(moldura.transform, "PainelDetalhesPersonagem",
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.13f, 0.96f));
            var painelDetalhesRect = painelDetalhes.GetComponent<RectTransform>();
            painelDetalhesRect.offsetMin = new Vector2(-678f, 18f);
            painelDetalhesRect.offsetMax = new Vector2(-28f, -200f);

            // Quadro do sprite
            var molduraSprite = CriarPainelComBorda(painelDetalhes.transform, "MolduraSpriteDetalhe",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -18f), new Vector2(124f, 124f),
                new Color(0.32f, 0.64f, 0.92f, 0.9f), new Color(0.12f, 0.16f, 0.24f, 1f), 4f);

            var spriteObj = new GameObject("SpritePersonagem");
            spriteObj.transform.SetParent(molduraSprite.transform, false);
            var spRect = spriteObj.AddComponent<RectTransform>();
            spRect.anchorMin = new Vector2(0.5f, 0.5f);
            spRect.anchorMax = new Vector2(0.5f, 0.5f);
            spRect.sizeDelta = new Vector2(92f, 92f);
            _detalheSprite = spriteObj.AddComponent<Image>();
            _detalheSprite.preserveAspect = true;

            _detalheNome = CriarTextoRetro(painelDetalhes.transform, "NomeDetalhe", "PERSONAGEM", 28,
                TextAnchor.MiddleLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(164f, -18f), new Vector2(-266f, 38f));

            _detalheSerie = CriarTextoRetro(painelDetalhes.transform, "SerieDetalhe", "SÉRIE: -", 18,
                TextAnchor.MiddleLeft, new Color(0.50f, 0.86f, 1.0f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(164f, -58f), new Vector2(-266f, 28f));

            _detalheStatus = CriarTextoRetro(painelDetalhes.transform, "StatusDetalhe", "EQUIPADO", 19,
                TextAnchor.MiddleLeft, new Color(0.32f, 0.92f, 0.52f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(164f, -92f), new Vector2(-266f, 28f));

            // Círculo colorido com o símbolo do respectivo elemento do personagem
            _badgeElementoDetalhe = PainelGuiaDoJogo.CriarBadgeElemento(
                painelDetalhes.transform, "BadgeElementoDetalhe",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -24f), 68f, Elemento.Raio);

            // Categorias de atributos do personagem (inclui Limite por mapa)
            float y = -156f;
            float passo = 46f;
            _detalheCusto = CriarLinhaInfo(painelDetalhes.transform, "CUSTO", new Color(1.0f, 0.85f, 0.30f, 1f), y);
            _detalheDano = CriarLinhaInfo(painelDetalhes.transform, "DANO", new Color(1.0f, 0.48f, 0.38f, 1f), y - passo * 1);
            _detalheAlcance = CriarLinhaInfo(painelDetalhes.transform, "ALCANCE", new Color(0.45f, 0.84f, 1.0f, 1f), y - passo * 2);
            _detalheCadencia = CriarLinhaInfo(painelDetalhes.transform, "CADÊNCIA", new Color(1.0f, 0.86f, 0.42f, 1f), y - passo * 3);
            _detalheLimite = CriarLinhaInfo(painelDetalhes.transform, "LIMITE NO MAPA", new Color(0.84f, 0.66f, 1.0f, 1f), y - passo * 4);

            // Caixa do Poder Passivo na ficha
            var painelPoder = CriarPainel(painelDetalhes.transform, "PainelPoderDetalhe",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -394f), new Vector2(604f, 294f), new Color(0.10f, 0.14f, 0.22f, 0.96f));

            CriarPainel(painelPoder.transform, "FaixaPoder",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 4f), new Color(0.32f, 0.78f, 1.0f, 0.9f));

            _detalheNomePoder = CriarTextoRetro(painelPoder.transform, "NomePoderDetalhe", "PODER", 20,
                TextAnchor.MiddleLeft, new Color(1.0f, 0.86f, 0.34f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -12f), new Vector2(-32f, 34f));

            _detalheDescricaoPoder = CriarTextoRetro(painelPoder.transform, "DescricaoPoderDetalhe", "-", 18,
                TextAnchor.UpperLeft, new Color(0.88f, 0.93f, 0.99f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -52f), new Vector2(-32f, -64f));

            // Botão EQUIPAR (verde) / DESEQUIPAR (vermelho)
            (_botaoEquiparDesequipar, _fundoBotaoEquipar, _textoBotaoEquipar) = CriarBotaoRetroDetalhado(
                painelDetalhes.transform, "BotaoEquiparDesequipar", "EQUIPAR",
                CorBotaoEquipar, new Color(0.85f, 0.95f, 0.88f, 0.85f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(580f, 78f), 28,
                AoClicarEquiparOuDesequipar);

            // Overlay da aba de Filtros (Elementos + Séries)
            ConstruirPainelFiltros(_telaPersonagens.transform);

            // Modal exibido na primeira vez que o jogador abre a aba de Personagens
            ConstruirModalAvisoIniciais(_telaPersonagens.transform);
        }

        private void ConstruirModalAvisoSemEquipe(Transform pai)
        {
            _painelAvisoSemEquipe = CriarPainel(pai, "PainelAvisoSemEquipe",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.72f));

            var caixa = CriarPainelComBorda(_painelAvisoSemEquipe.transform, "CaixaAvisoSemEquipe",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(780f, 360f),
                new Color(1.0f, 0.42f, 0.42f, 1f), new Color(0.09f, 0.11f, 0.18f, 0.99f), 5f);

            CriarTextoRetro(caixa.transform, "TituloAvisoSemEquipe",
                "EQUIPE VAZIA!", 32, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.45f, 0.45f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(-40f, 44f));

            _textoCorpoAvisoSemEquipe = CriarTextoRetro(caixa.transform, "CorpoAvisoSemEquipe",
                "Você não tem personagens equipados!\n\nAbra a aba PERSONAGENS para escolher seus 2 personagens iniciais gratuitamente antes de iniciar uma fase.",
                21, TextAnchor.MiddleCenter, new Color(0.90f, 0.94f, 1.0f, 1f),
                new Vector2(0f, 0.30f), new Vector2(1f, 0.80f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-56f, 0f));

            CriarBotaoRetro(caixa.transform, "BotaoIrPersonagens", "ABRIR PERSONAGENS",
                new Color(0.16f, 0.54f, 0.84f, 1f), new Color(0.45f, 0.84f, 1.0f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-140f, 28f), new Vector2(310f, 64f), 21,
                AbrirTelaPersonagens);

            CriarBotaoRetro(caixa.transform, "BotaoFecharAvisoEquipe", "FECHAR",
                new Color(0.26f, 0.30f, 0.40f, 1f), new Color(0.56f, 0.64f, 0.78f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(175f, 28f), new Vector2(220f, 64f), 21,
                () => _painelAvisoSemEquipe.SetActive(false));

            _painelAvisoSemEquipe.SetActive(false);
        }

        private void ConstruirModalAvisoIniciais(Transform pai)
        {
            _painelAvisoIniciais = CriarPainel(pai, "PainelAvisoIniciais",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.74f));

            var caixa = CriarPainelComBorda(_painelAvisoIniciais.transform, "CaixaAvisoIniciais",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 430f),
                new Color(1.0f, 0.84f, 0.28f, 1f), new Color(0.08f, 0.11f, 0.19f, 0.99f), 6f);

            var estrelaObj = new GameObject("IconeEstrelaBoasVindas");
            estrelaObj.transform.SetParent(caixa.transform, false);
            var estrelaRect = estrelaObj.AddComponent<RectTransform>();
            estrelaRect.anchorMin = new Vector2(0.5f, 1f);
            estrelaRect.anchorMax = new Vector2(0.5f, 1f);
            estrelaRect.pivot = new Vector2(0.5f, 1f);
            estrelaRect.anchoredPosition = new Vector2(0f, -24f);
            estrelaRect.sizeDelta = new Vector2(54f, 54f);
            var estrelaImg = estrelaObj.AddComponent<Image>();
            estrelaImg.sprite = FabricaSprites.IconeEstrela;
            estrelaImg.color = new Color(1.0f, 0.88f, 0.28f, 1f);
            estrelaImg.preserveAspect = true;

            CriarTextoRetro(caixa.transform, "TituloAvisoIniciais",
                "ESCOLHA 2 PERSONAGENS INICIAIS!", 30, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.88f, 0.34f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -86f), new Vector2(-48f, 42f));

            CriarTextoRetro(caixa.transform, "CorpoAvisoIniciais",
                "Você começa sem personagens.\nEscolha gratuitamente 2 PERSONAGENS INICIAIS de qualquer um da loja para montar seu time!\n\nDepois disso, cada novo personagem da loja custa 50 ESTRELAS.\nCada onda concluída nas fases concede +5 ESTRELAS!",
                21, TextAnchor.MiddleCenter, new Color(0.90f, 0.95f, 1.0f, 1f),
                new Vector2(0f, 0.26f), new Vector2(1f, 0.68f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-64f, 0f));

            CriarBotaoRetro(caixa.transform, "BotaoEntendiIniciais", "ESCOLHER MEUS INICIAIS",
                new Color(0.15f, 0.66f, 0.32f, 1f), new Color(0.42f, 0.96f, 0.58f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 28f), new Vector2(400f, 66f), 22,
                () => _painelAvisoIniciais.SetActive(false));

            _painelAvisoIniciais.SetActive(false);
        }

        private void ConstruirBarraMeuTime(Transform pai)
        {
            _slotsMeuTime.Clear();

            var faixa = CriarPainelComBorda(pai, "BarraMeuTime",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -86f), new Vector2(-56f, 106f),
                new Color(0.24f, 0.42f, 0.64f, 0.9f), new Color(0.06f, 0.09f, 0.15f, 0.98f), 3f);

            // Coluna de título à esquerda
            CriarTextoRetro(faixa.transform, "TituloMeuTime", "MEU TIME", 22, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.86f, 0.34f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -12f), new Vector2(170f, 28f));

            _textoContadorTime = CriarTextoRetro(faixa.transform, "ContadorTime", "0 / 5 EQUIPADOS", 16,
                TextAnchor.MiddleLeft, new Color(0.45f, 0.86f, 1.0f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -42f), new Vector2(170f, 24f));

            CriarTextoRetro(faixa.transform, "DicaTime", "CLIQUE NO SLOT", 13,
                TextAnchor.MiddleLeft, new Color(0.60f, 0.68f, 0.80f, 0.9f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -68f), new Vector2(170f, 20f));

            // Contêiner dos 5 slots equipados
            var containerObj = new GameObject("SlotsMeuTimeContainer");
            containerObj.transform.SetParent(faixa.transform, false);
            var containerRect = containerObj.AddComponent<RectTransform>();
            containerRect.anchorMin = Vector2.zero;
            containerRect.anchorMax = Vector2.one;
            containerRect.offsetMin = new Vector2(192f, 8f);
            containerRect.offsetMax = new Vector2(-10f, -8f);

            var layout = containerObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            for (int i = 0; i < GerenciadorDeEquipe.MaxEquipados; i++)
            {
                var slotObj = new GameObject($"SlotTime_{i + 1}");
                slotObj.transform.SetParent(containerObj.transform, false);
                var bordaImg = slotObj.AddComponent<Image>();
                bordaImg.color = new Color(0.22f, 0.28f, 0.38f, 0.9f);

                var fundoObj = new GameObject("Fundo");
                fundoObj.transform.SetParent(slotObj.transform, false);
                var fundoRect = fundoObj.AddComponent<RectTransform>();
                fundoRect.anchorMin = Vector2.zero;
                fundoRect.anchorMax = Vector2.one;
                fundoRect.offsetMin = new Vector2(3f, 3f);
                fundoRect.offsetMax = new Vector2(-3f, -3f);
                var fundoImg = fundoObj.AddComponent<Image>();
                fundoImg.color = new Color(0.10f, 0.13f, 0.20f, 1f);

                // Estado vazio
                var vazioObj = new GameObject("ConteudoVazio");
                vazioObj.transform.SetParent(fundoObj.transform, false);
                var vazioRect = vazioObj.AddComponent<RectTransform>();
                vazioRect.anchorMin = Vector2.zero;
                vazioRect.anchorMax = Vector2.one;
                vazioRect.offsetMin = Vector2.zero;
                vazioRect.offsetMax = Vector2.zero;
                CriarTextoRetro(vazioObj.transform, "TextoVazio", $"SLOT {i + 1} — VAZIO", 16,
                    TextAnchor.MiddleCenter, new Color(0.46f, 0.54f, 0.66f, 0.85f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);

                // Estado ocupado
                var ocupadoObj = new GameObject("ConteudoOcupado");
                ocupadoObj.transform.SetParent(fundoObj.transform, false);
                var ocupadoRect = ocupadoObj.AddComponent<RectTransform>();
                ocupadoRect.anchorMin = Vector2.zero;
                ocupadoRect.anchorMax = Vector2.one;
                ocupadoRect.offsetMin = Vector2.zero;
                ocupadoRect.offsetMax = Vector2.zero;

                CriarTextoRetro(ocupadoObj.transform, "NumeroSlot", $"{i + 1}", 15,
                    TextAnchor.UpperLeft, new Color(1.0f, 0.86f, 0.32f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(8f, -6f), new Vector2(22f, 22f));

                var spObj = new GameObject("IconeSlot");
                spObj.transform.SetParent(ocupadoObj.transform, false);
                var spRect = spObj.AddComponent<RectTransform>();
                spRect.anchorMin = new Vector2(0f, 0.5f);
                spRect.anchorMax = new Vector2(0f, 0.5f);
                spRect.pivot = new Vector2(0f, 0.5f);
                spRect.anchoredPosition = new Vector2(26f, 0f);
                spRect.sizeDelta = new Vector2(58f, 58f);
                var spImg = spObj.AddComponent<Image>();
                spImg.preserveAspect = true;

                var nomeTxt = CriarTextoRetro(ocupadoObj.transform, "NomeSlot", "-", 18,
                    TextAnchor.MiddleLeft, Color.white,
                    new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                var nomeRect = nomeTxt.GetComponent<RectTransform>();
                nomeRect.offsetMin = new Vector2(92f, 2f);
                nomeRect.offsetMax = new Vector2(-42f, -6f);

                var subTxt = CriarTextoRetro(ocupadoObj.transform, "SubInfoSlot", "-", 15,
                    TextAnchor.MiddleLeft, new Color(1.0f, 0.85f, 0.34f, 1f),
                    new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                var subRect = subTxt.GetComponent<RectTransform>();
                subRect.offsetMin = new Vector2(92f, 6f);
                subRect.offsetMax = new Vector2(-42f, -2f);

                var badgeEl = PainelGuiaDoJogo.CriarBadgeElemento(ocupadoObj.transform, "BadgeElementoSlot",
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-8f, -8f), 30f, Elemento.Neutro);

                var botao = slotObj.AddComponent<Button>();
                botao.targetGraphic = fundoImg;

                var slotUI = new SlotTimeUI
                {
                    Borda = bordaImg,
                    Fundo = fundoImg,
                    ConteudoOcupado = ocupadoObj,
                    ConteudoVazio = vazioObj,
                    SpriteIcone = spImg,
                    BadgeElemento = badgeEl,
                    Nome = nomeTxt,
                    SubInfo = subTxt,
                    Botao = botao
                };

                botao.onClick.AddListener(() =>
                {
                    if (slotUI.PrefabAtual != null)
                        SelecionarPersonagem(slotUI.PrefabAtual);
                });

                _slotsMeuTime.Add(slotUI);
            }
        }

        private void ConstruirBarraPesquisaEFiltros(Transform pai)
        {
            // Campo de pesquisa por nome logo acima do scroll de personagens
            var bordaInput = CriarPainelComBorda(pai, "CampoPesquisaPersonagem",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14f, -12f), new Vector2(782f, 52f),
                new Color(0.32f, 0.54f, 0.82f, 0.95f), new Color(0.10f, 0.14f, 0.22f, 1f), 3f);

            var placeholderTxt = CriarTextoRetro(bordaInput.transform, "Placeholder",
                "PESQUISAR PERSONAGEM POR NOME...", 19, TextAnchor.MiddleLeft,
                new Color(0.52f, 0.62f, 0.76f, 0.85f),
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            var phRect = placeholderTxt.GetComponent<RectTransform>();
            phRect.offsetMin = new Vector2(14f, 4f);
            phRect.offsetMax = new Vector2(-14f, -4f);

            var textoInput = CriarTextoRetro(bordaInput.transform, "TextoPesquisa", "", 21,
                TextAnchor.MiddleLeft, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            textoInput.supportRichText = false;
            textoInput.horizontalOverflow = HorizontalWrapMode.Overflow;
            var txtRect = textoInput.GetComponent<RectTransform>();
            txtRect.offsetMin = new Vector2(14f, 4f);
            txtRect.offsetMax = new Vector2(-14f, -4f);

            bordaInput.AddComponent<RectMask2D>();
            _inputPesquisa = bordaInput.AddComponent<InputField>();
            _inputPesquisa.targetGraphic = bordaInput.GetComponent<Image>();
            _inputPesquisa.textComponent = textoInput;
            _inputPesquisa.placeholder = placeholderTxt;
            _inputPesquisa.lineType = InputField.LineType.SingleLine;
            _inputPesquisa.caretColor = new Color(0.45f, 0.86f, 1.0f, 1f);
            _inputPesquisa.selectionColor = new Color(0.24f, 0.54f, 0.88f, 0.5f);
            _inputPesquisa.onValueChanged.AddListener(AoAlterarPesquisa);

            // Botão "X" para limpar rapidamente o texto pesquisado
            CriarBotaoRetro(pai, "BotaoLimparPesquisa", "X",
                new Color(0.24f, 0.28f, 0.38f, 1f), new Color(0.46f, 0.54f, 0.68f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(804f, -12f), new Vector2(50f, 52f), 20,
                () =>
                {
                    if (_inputPesquisa != null)
                        _inputPesquisa.text = "";
                });

            // Botão de Filtros com ícone de funil
            var botaoFiltroBorda = CriarPainel(pai, "BotaoFiltros",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-14f, -12f), new Vector2(274f, 52f),
                new Color(0.42f, 0.78f, 1.0f, 1f));

            var fundoFiltroObj = new GameObject("Fundo");
            fundoFiltroObj.transform.SetParent(botaoFiltroBorda.transform, false);
            var fundoFiltroRect = fundoFiltroObj.AddComponent<RectTransform>();
            fundoFiltroRect.anchorMin = Vector2.zero;
            fundoFiltroRect.anchorMax = Vector2.one;
            fundoFiltroRect.offsetMin = new Vector2(3f, 3f);
            fundoFiltroRect.offsetMax = new Vector2(-3f, -3f);
            _fundoBotaoFiltros = fundoFiltroObj.AddComponent<Image>();
            _fundoBotaoFiltros.color = new Color(0.14f, 0.34f, 0.58f, 1f);

            var iconeObj = new GameObject("IconeFiltro");
            iconeObj.transform.SetParent(fundoFiltroObj.transform, false);
            var iconeRect = iconeObj.AddComponent<RectTransform>();
            iconeRect.anchorMin = new Vector2(0f, 0.5f);
            iconeRect.anchorMax = new Vector2(0f, 0.5f);
            iconeRect.pivot = new Vector2(0f, 0.5f);
            iconeRect.anchoredPosition = new Vector2(18f, 0f);
            iconeRect.sizeDelta = new Vector2(28f, 28f);
            var iconeImg = iconeObj.AddComponent<Image>();
            iconeImg.sprite = FabricaSprites.IconeFiltro;
            iconeImg.color = Color.white;
            iconeImg.preserveAspect = true;

            _textoBotaoFiltros = CriarTextoRetro(fundoFiltroObj.transform, "RotuloFiltros",
                "FILTROS", 20, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                new Vector2(18f, 0f), new Vector2(-36f, 0f));

            var botaoFiltros = botaoFiltroBorda.AddComponent<Button>();
            botaoFiltros.targetGraphic = _fundoBotaoFiltros;
            botaoFiltros.onClick.AddListener(AlternarPainelFiltros);
        }

        private void ConstruirPainelFiltros(Transform pai)
        {
            _botoesFiltroElemento.Clear();

            _painelFiltros = new GameObject("PainelFiltrosOverlay");
            _painelFiltros.transform.SetParent(pai, false);
            var overlayRect = _painelFiltros.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            // Fundo escuro clicável (irmão ANTES da janela para não capturar cliques dentro da janela)
            var fundoEscuro = CriarPainel(_painelFiltros.transform, "FundoEscuroFiltros",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.72f));
            var btnFecharFundo = fundoEscuro.AddComponent<Button>();
            btnFecharFundo.transition = Selectable.Transition.None;
            btnFecharFundo.onClick.AddListener(FecharPainelFiltros);

            // Janela principal de Filtros
            var janela = CriarPainelComBorda(_painelFiltros.transform, "JanelaFiltros",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1480f, 860f),
                new Color(0.32f, 0.78f, 1.0f, 1f), new Color(0.08f, 0.11f, 0.18f, 0.99f), 6f);

            // Cabeçalho da janela de filtros
            var iconeObj = new GameObject("IconeFiltroTitulo");
            iconeObj.transform.SetParent(janela.transform, false);
            var iconeRect = iconeObj.AddComponent<RectTransform>();
            iconeRect.anchorMin = new Vector2(0f, 1f);
            iconeRect.anchorMax = new Vector2(0f, 1f);
            iconeRect.pivot = new Vector2(0f, 1f);
            iconeRect.anchoredPosition = new Vector2(28f, -22f);
            iconeRect.sizeDelta = new Vector2(34f, 34f);
            var iconeImg = iconeObj.AddComponent<Image>();
            iconeImg.sprite = FabricaSprites.IconeFiltro;
            iconeImg.color = new Color(0.45f, 0.86f, 1.0f, 1f);
            iconeImg.preserveAspect = true;

            CriarTextoRetro(janela.transform, "TituloFiltros", "FILTROS DE PERSONAGENS", 26,
                TextAnchor.MiddleLeft, new Color(0.45f, 0.86f, 1.0f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(72f, -16f), new Vector2(560f, 34f));

            CriarTextoRetro(janela.transform, "SubtituloFiltros",
                "COMBINE QUANTOS ELEMENTOS E SÉRIES QUISER — ATUALIZAÇÃO EM TEMPO REAL", 15,
                TextAnchor.MiddleLeft, new Color(0.68f, 0.78f, 0.90f, 0.95f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(72f, -50f), new Vector2(820f, 24f));

            CriarBotaoRetro(janela.transform, "BotaoLimparFiltros", "LIMPAR FILTROS",
                new Color(0.64f, 0.22f, 0.22f, 1f), new Color(0.95f, 0.54f, 0.54f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-204f, -18f), new Vector2(220f, 48f), 18,
                LimparTodosFiltros);

            CriarBotaoRetro(janela.transform, "BotaoFecharFiltros", "FECHAR",
                new Color(0.18f, 0.44f, 0.74f, 1f), new Color(0.48f, 0.82f, 1.0f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -18f), new Vector2(160f, 48f), 19,
                FecharPainelFiltros);

            CriarPainel(janela.transform, "DivisorFiltros",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -84f), new Vector2(-52f, 3f), new Color(0.26f, 0.38f, 0.56f, 0.9f));

            // Seção 1: ELEMENTOS
            CriarTextoRetro(janela.transform, "SecaoElementos",
                "ELEMENTOS (CLIQUE PARA ATIVAR/DESATIVAR):", 18, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.86f, 0.34f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -96f), new Vector2(-56f, 28f));

            var barraElementos = new GameObject("LinhaFiltrosElementos");
            barraElementos.transform.SetParent(janela.transform, false);
            var elRect = barraElementos.AddComponent<RectTransform>();
            elRect.anchorMin = new Vector2(0f, 1f);
            elRect.anchorMax = new Vector2(1f, 1f);
            elRect.pivot = new Vector2(0.5f, 1f);
            elRect.anchoredPosition = new Vector2(0f, -130f);
            elRect.sizeDelta = new Vector2(-56f, 108f);

            var elLayout = barraElementos.AddComponent<HorizontalLayoutGroup>();
            elLayout.spacing = 10f;
            elLayout.childAlignment = TextAnchor.MiddleCenter;
            elLayout.childControlWidth = true;
            elLayout.childControlHeight = true;
            elLayout.childForceExpandWidth = true;
            elLayout.childForceExpandHeight = true;

            for (int i = 0; i < TodosElementosFiltro.Length; i++)
            {
                Elemento elemento = TodosElementosFiltro[i];

                var btnObj = new GameObject($"FiltroElemento_{elemento}");
                btnObj.transform.SetParent(barraElementos.transform, false);
                var bordaImg = btnObj.AddComponent<Image>();
                bordaImg.color = new Color(0.28f, 0.34f, 0.46f, 1f);

                var fundoObj = new GameObject("Fundo");
                fundoObj.transform.SetParent(btnObj.transform, false);
                var fundoRect = fundoObj.AddComponent<RectTransform>();
                fundoRect.anchorMin = Vector2.zero;
                fundoRect.anchorMax = Vector2.one;
                fundoRect.offsetMin = new Vector2(4f, 4f);
                fundoRect.offsetMax = new Vector2(-4f, -4f);
                var fundoImg = fundoObj.AddComponent<Image>();
                fundoImg.color = new Color(0.11f, 0.15f, 0.22f, 1f);

                PainelGuiaDoJogo.CriarBadgeElemento(fundoObj.transform, "Icone",
                    new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, 46f, elemento);

                CriarTextoRetro(fundoObj.transform, "Nome", elemento.ObterNome().ToUpperInvariant(), 15,
                    TextAnchor.MiddleCenter, Color.white,
                    new Vector2(0f, 0.06f), new Vector2(1f, 0.36f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(-8f, 0f));

                var btn = btnObj.AddComponent<Button>();
                btn.targetGraphic = fundoImg;
                Elemento capturado = elemento;
                btn.onClick.AddListener(() => AlternarFiltroElemento(capturado));

                _botoesFiltroElemento.Add(new BotaoFiltroElementoUI
                {
                    Elemento = elemento,
                    Borda = bordaImg,
                    Fundo = fundoImg
                });
            }

            // Seção 2: SÉRIES (lista rolável em 4 colunas)
            CriarTextoRetro(janela.transform, "SecaoSeries",
                "SÉRIES (COMBINA COM OS ELEMENTOS ACIMA — EX.: CHAINSAW MAN + VENTO):", 18,
                TextAnchor.MiddleLeft, new Color(0.45f, 0.86f, 1.0f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -254f), new Vector2(-56f, 28f));

            var painelSeries = CriarPainel(janela.transform, "PainelScrollSeries",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.14f, 0.96f));
            var painelSeriesRect = painelSeries.GetComponent<RectTransform>();
            painelSeriesRect.offsetMin = new Vector2(28f, 22f);
            painelSeriesRect.offsetMax = new Vector2(-28f, -290f);

            var vpSeriesObj = new GameObject("ViewportSeries");
            vpSeriesObj.transform.SetParent(painelSeries.transform, false);
            var vpSeriesRect = vpSeriesObj.AddComponent<RectTransform>();
            vpSeriesRect.anchorMin = Vector2.zero;
            vpSeriesRect.anchorMax = Vector2.one;
            vpSeriesRect.offsetMin = new Vector2(10f, 10f);
            vpSeriesRect.offsetMax = new Vector2(-28f, -10f);
            var vpSeriesImg = vpSeriesObj.AddComponent<Image>();
            vpSeriesImg.color = new Color(0f, 0f, 0f, 0f);
            vpSeriesObj.AddComponent<RectMask2D>();

            var gridSeriesObj = new GameObject("GridSeries");
            gridSeriesObj.transform.SetParent(vpSeriesObj.transform, false);
            var gridSeriesRect = gridSeriesObj.AddComponent<RectTransform>();
            gridSeriesRect.anchorMin = new Vector2(0f, 1f);
            gridSeriesRect.anchorMax = new Vector2(1f, 1f);
            gridSeriesRect.pivot = new Vector2(0.5f, 1f);
            gridSeriesRect.anchoredPosition = Vector2.zero;
            gridSeriesRect.sizeDelta = Vector2.zero;

            var gridSeries = gridSeriesObj.AddComponent<GridLayoutGroup>();
            gridSeries.cellSize = new Vector2(328f, 54f);
            gridSeries.spacing = new Vector2(12f, 10f);
            gridSeries.padding = new RectOffset(4, 4, 4, 10);
            gridSeries.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridSeries.constraintCount = 4;

            var seriesFitter = gridSeriesObj.AddComponent<ContentSizeFitter>();
            seriesFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            seriesFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sbSeriesTrack = CriarPainel(painelSeries.transform, "ScrollbarSeries",
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.14f, 0.18f, 0.26f, 0.9f));
            var sbSeriesRect = sbSeriesTrack.GetComponent<RectTransform>();
            sbSeriesRect.offsetMin = new Vector2(-22f, 10f);
            sbSeriesRect.offsetMax = new Vector2(-8f, -10f);

            var sbSeriesArea = new GameObject("SlidingArea");
            sbSeriesArea.transform.SetParent(sbSeriesTrack.transform, false);
            var sbSeriesAreaRect = sbSeriesArea.AddComponent<RectTransform>();
            sbSeriesAreaRect.anchorMin = Vector2.zero;
            sbSeriesAreaRect.anchorMax = Vector2.one;
            sbSeriesAreaRect.offsetMin = new Vector2(2f, 2f);
            sbSeriesAreaRect.offsetMax = new Vector2(-2f, -2f);
            var sbSeriesHandle = CriarPainel(sbSeriesArea.transform, "Handle",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.36f, 0.72f, 1.0f, 0.92f));
            var scrollbarSeries = sbSeriesTrack.AddComponent<Scrollbar>();
            scrollbarSeries.direction = Scrollbar.Direction.BottomToTop;
            scrollbarSeries.handleRect = sbSeriesHandle.GetComponent<RectTransform>();
            scrollbarSeries.targetGraphic = sbSeriesHandle.GetComponent<Image>();

            var scrollSeries = painelSeries.AddComponent<ScrollRect>();
            scrollSeries.content = gridSeriesRect;
            scrollSeries.viewport = vpSeriesRect;
            scrollSeries.horizontal = false;
            scrollSeries.vertical = true;
            scrollSeries.movementType = ScrollRect.MovementType.Clamped;
            scrollSeries.scrollSensitivity = 48f;
            scrollSeries.verticalScrollbar = scrollbarSeries;
            scrollSeries.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            _containerFiltrosSeries = gridSeriesObj.transform;
            _painelFiltros.SetActive(false);
        }

        private void PopularListaPersonagens()
        {
            if (_listaCardsContainer == null) return;

            for (int i = _listaCardsContainer.childCount - 1; i >= 0; i--)
            {
                var filho = _listaCardsContainer.GetChild(i).gameObject;
                filho.SetActive(false);
                filho.transform.SetParent(null, false);
                Destroy(filho);
            }
            _cards.Clear();

            var disponiveis = GerenciadorDeEquipe.Disponiveis;
            for (int i = 0; i < disponiveis.Count; i++)
            {
                Torre prefab = disponiveis[i];
                CriarCardPersonagem(prefab);
            }

            bool focoAindaExiste = false;
            for (int i = 0; i < disponiveis.Count; i++)
            {
                if (disponiveis[i] == _personagemEmFoco)
                {
                    focoAindaExiste = true;
                    break;
                }
            }

            if ((!focoAindaExiste || _personagemEmFoco == null) && disponiveis.Count > 0)
                _personagemEmFoco = disponiveis[0];

            PopularFiltrosSeries();
            AplicarFiltros();
        }

        private void PopularFiltrosSeries()
        {
            if (_containerFiltrosSeries == null) return;

            for (int i = _containerFiltrosSeries.childCount - 1; i >= 0; i--)
            {
                var filho = _containerFiltrosSeries.GetChild(i).gameObject;
                filho.SetActive(false);
                filho.transform.SetParent(null, false);
                Destroy(filho);
            }
            _botoesFiltroSerie.Clear();

            var contagemPorSerie = new Dictionary<string, int>();
            var disponiveis = GerenciadorDeEquipe.Disponiveis;
            for (int i = 0; i < disponiveis.Count; i++)
            {
                string serie = disponiveis[i].Serie;
                if (contagemPorSerie.ContainsKey(serie))
                    contagemPorSerie[serie]++;
                else
                    contagemPorSerie[serie] = 1;
            }

            var seriesOrdenadas = new List<string>(contagemPorSerie.Keys);
            seriesOrdenadas.Sort((a, b) => string.Compare(a, b, System.StringComparison.OrdinalIgnoreCase));

            for (int i = 0; i < seriesOrdenadas.Count; i++)
            {
                string serie = seriesOrdenadas[i];
                int quantidade = contagemPorSerie[serie];

                var btnObj = new GameObject($"FiltroSerie_{serie}");
                btnObj.transform.SetParent(_containerFiltrosSeries, false);
                var bordaImg = btnObj.AddComponent<Image>();
                bordaImg.color = new Color(0.28f, 0.34f, 0.46f, 1f);

                var fundoObj = new GameObject("Fundo");
                fundoObj.transform.SetParent(btnObj.transform, false);
                var fundoRect = fundoObj.AddComponent<RectTransform>();
                fundoRect.anchorMin = Vector2.zero;
                fundoRect.anchorMax = Vector2.one;
                fundoRect.offsetMin = new Vector2(3f, 3f);
                fundoRect.offsetMax = new Vector2(-3f, -3f);
                var fundoImg = fundoObj.AddComponent<Image>();
                fundoImg.color = new Color(0.11f, 0.15f, 0.22f, 1f);

                CriarTextoRetro(fundoObj.transform, "NomeSerie",
                    $"{serie.ToUpperInvariant()} ({quantidade})", 16, TextAnchor.MiddleCenter,
                    Color.white,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(-14f, 0f));

                var btn = btnObj.AddComponent<Button>();
                btn.targetGraphic = fundoImg;
                string serieCapturada = serie;
                btn.onClick.AddListener(() => AlternarFiltroSerie(serieCapturada));

                _botoesFiltroSerie.Add(new BotaoFiltroSerieUI
                {
                    Serie = serie,
                    Borda = bordaImg,
                    Fundo = fundoImg
                });
            }

            AtualizarVisualBotoesFiltro();
        }

        private void AlternarPainelFiltros()
        {
            if (_painelFiltros == null) return;
            _painelFiltros.SetActive(!_painelFiltros.activeSelf);
        }

        private void FecharPainelFiltros()
        {
            if (_painelFiltros != null)
                _painelFiltros.SetActive(false);
        }

        private void AlternarFiltroElemento(Elemento elemento)
        {
            if (!_filtrosElementos.Remove(elemento))
                _filtrosElementos.Add(elemento);

            AtualizarVisualBotoesFiltro();
            AplicarFiltros();
        }

        private void AlternarFiltroSerie(string serie)
        {
            if (!_filtrosSeries.Remove(serie))
                _filtrosSeries.Add(serie);

            AtualizarVisualBotoesFiltro();
            AplicarFiltros();
        }

        private void LimparTodosFiltros()
        {
            _filtrosElementos.Clear();
            _filtrosSeries.Clear();
            _textoPesquisa = "";
            if (_inputPesquisa != null && !string.IsNullOrEmpty(_inputPesquisa.text))
                _inputPesquisa.SetTextWithoutNotify("");

            AtualizarVisualBotoesFiltro();
            AplicarFiltros();
        }

        private void AoAlterarPesquisa(string novoTexto)
        {
            _textoPesquisa = novoTexto ?? "";
            AplicarFiltros();
        }

        private void AtualizarVisualBotoesFiltro()
        {
            for (int i = 0; i < _botoesFiltroElemento.Count; i++)
            {
                var item = _botoesFiltroElemento[i];
                bool ativo = _filtrosElementos.Contains(item.Elemento);
                item.Borda.color = ativo
                    ? new Color(1.0f, 0.86f, 0.30f, 1f)
                    : new Color(0.26f, 0.33f, 0.45f, 1f);
                item.Fundo.color = ativo
                    ? new Color(0.18f, 0.34f, 0.56f, 1f)
                    : new Color(0.11f, 0.15f, 0.22f, 1f);
            }

            for (int i = 0; i < _botoesFiltroSerie.Count; i++)
            {
                var item = _botoesFiltroSerie[i];
                bool ativo = _filtrosSeries.Contains(item.Serie);
                item.Borda.color = ativo
                    ? new Color(1.0f, 0.86f, 0.30f, 1f)
                    : new Color(0.26f, 0.33f, 0.45f, 1f);
                item.Fundo.color = ativo
                    ? new Color(0.18f, 0.38f, 0.62f, 1f)
                    : new Color(0.11f, 0.15f, 0.22f, 1f);
            }

            int totalFiltrosAtivos = _filtrosElementos.Count + _filtrosSeries.Count;
            if (_textoBotaoFiltros != null)
                _textoBotaoFiltros.text = totalFiltrosAtivos > 0 ? $"FILTROS ({totalFiltrosAtivos})" : "FILTROS";
            if (_fundoBotaoFiltros != null)
                _fundoBotaoFiltros.color = totalFiltrosAtivos > 0
                    ? new Color(0.16f, 0.54f, 0.84f, 1f)
                    : new Color(0.14f, 0.34f, 0.58f, 1f);
        }

        private void AplicarFiltros()
        {
            string termoNormalizado = NormalizarTexto(_textoPesquisa);
            bool filtrarNome = termoNormalizado.Length > 0;
            bool filtrarElemento = _filtrosElementos.Count > 0;
            bool filtrarSerie = _filtrosSeries.Count > 0;

            int visiveis = 0;
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool passaNome = !filtrarNome || card.NomeNormalizado.Contains(termoNormalizado);
                bool passaElemento = !filtrarElemento
                    || _filtrosElementos.Contains(card.Prefab.Elemento)
                    || (card.Prefab.TemElementoSecundario && _filtrosElementos.Contains(card.Prefab.ElementoSecundario));
                bool passaSerie = !filtrarSerie || _filtrosSeries.Contains(card.Prefab.Serie);
                bool exibir = passaNome && passaElemento && passaSerie;

                if (card.Raiz != null && card.Raiz.activeSelf != exibir)
                    card.Raiz.SetActive(exibir);

                if (exibir)
                    visiveis++;
            }

            if (_textoContadorFiltrados != null)
            {
                bool temFiltro = filtrarNome || filtrarElemento || filtrarSerie;
                string sufixo = temFiltro ? " (FILTRO ATIVO)" : "";
                _textoContadorFiltrados.text = $"EXIBINDO {visiveis} / {_cards.Count} PERSONAGENS • DESBLOQUEADOS: {GerenciadorDeEquipe.TotalDesbloqueados}{sufixo}";
                _textoContadorFiltrados.color = visiveis == 0
                    ? new Color(1.0f, 0.45f, 0.45f, 1f)
                    : (temFiltro ? new Color(1.0f, 0.86f, 0.34f, 1f) : new Color(0.70f, 0.80f, 0.92f, 1f));
            }

            if (_listaCardsContainer != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_listaCardsContainer as RectTransform);

            if (_scrollListaPersonagens != null)
                _scrollListaPersonagens.verticalNormalizedPosition = 1f;
        }

        private static string NormalizarTexto(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string decomposto = texto.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposto.Length);
            for (int i = 0; i < decomposto.Length; i++)
            {
                char c = decomposto[i];
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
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
            iconeRect.anchorMin = new Vector2(0.5f, 0.66f);
            iconeRect.anchorMax = new Vector2(0.5f, 0.66f);
            iconeRect.sizeDelta = new Vector2(76f, 76f);
            var iconeImg = iconeObj.AddComponent<Image>();
            iconeImg.sprite = prefab.SpriteVisual;
            iconeImg.color = prefab.CorBase;
            iconeImg.preserveAspect = true;

            // Mini círculo com o símbolo do elemento no canto superior direito do card (suporta elemento duplo meio-a-meio)
            PainelGuiaDoJogo.CriarBadgeElemento(fundoObj.transform, "BadgeElementoCard",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-8f, -8f), 32f, prefab.Elemento, prefab.TemElementoSecundario, prefab.ElementoSecundario);

            // Cadeado no canto superior esquerdo (visível enquanto o personagem estiver trancado)
            var cadeadoObj = new GameObject("IconeCadeadoCard");
            cadeadoObj.transform.SetParent(fundoObj.transform, false);
            var cadeadoRect = cadeadoObj.AddComponent<RectTransform>();
            cadeadoRect.anchorMin = new Vector2(0f, 1f);
            cadeadoRect.anchorMax = new Vector2(0f, 1f);
            cadeadoRect.pivot = new Vector2(0f, 1f);
            cadeadoRect.anchoredPosition = new Vector2(8f, -8f);
            cadeadoRect.sizeDelta = new Vector2(26f, 26f);
            var cadeadoImg = cadeadoObj.AddComponent<Image>();
            cadeadoImg.sprite = FabricaSprites.IconeCadeado;
            cadeadoImg.color = new Color(1.0f, 0.84f, 0.34f, 0.95f);
            cadeadoImg.preserveAspect = true;
            cadeadoImg.raycastTarget = false;

            CriarTextoRetro(fundoObj.transform, "Nome", prefab.NomePersonagem, 19, TextAnchor.MiddleCenter,
                Color.white,
                new Vector2(0f, 0.23f), new Vector2(1f, 0.45f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-12f, 0f));

            var badge = CriarTextoRetro(fundoObj.transform, "Badge", "", 15, TextAnchor.MiddleCenter,
                new Color(0.32f, 0.92f, 0.52f, 1f),
                new Vector2(0f, 0.04f), new Vector2(1f, 0.22f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-8f, 0f));

            var botao = bordaObj.AddComponent<Button>();
            botao.targetGraphic = fundoImg;
            Torre capturado = prefab;
            botao.onClick.AddListener(() => SelecionarPersonagem(capturado));

            _cards.Add(new CardPersonagemUI
            {
                Raiz = bordaObj,
                Prefab = prefab,
                NomeNormalizado = NormalizarTexto(prefab.NomePersonagem),
                Borda = bordaImg,
                Fundo = fundoImg,
                IconeSprite = iconeImg,
                OverlayCadeado = cadeadoObj,
                Badge = badge
            });
        }

        private void AtualizarEstadoPersonagens()
        {
            int estrelasAtuais = GerenciadorDeEstrelas.Estrelas;
            bool temInicial = GerenciadorDeEquipe.TemEscolhaInicialDisponivel;

            if (_textoContadorEquipados != null)
                _textoContadorEquipados.text = $"EQUIPADOS: {GerenciadorDeEquipe.Equipados.Count} / {GerenciadorDeEquipe.MaxEquipados}";

            if (_textoEstrelasPersonagens != null)
                _textoEstrelasPersonagens.text = $"ESTRELAS: {estrelasAtuais}";

            if (_badgeEscolhasIniciais != null)
                _badgeEscolhasIniciais.SetActive(temInicial);

            if (_textoEscolhasIniciais != null && temInicial)
                _textoEscolhasIniciais.text = $"INICIAIS GRÁTIS: {GerenciadorDeEquipe.EscolhasIniciaisRestantes} / {GerenciadorDeEquipe.MaxEscolhasIniciais}";

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool selecionado = card.Prefab == _personagemEmFoco;
                bool desbloqueado = GerenciadorDeEquipe.EstaDesbloqueado(card.Prefab);
                bool equipado = GerenciadorDeEquipe.EstaEquipado(card.Prefab);
                bool disponivelLoja = GerenciadorDeEquipe.EstaDisponivelNaLoja(card.Prefab);
                GerenciadorDeEquipe.EhPersonagemDeBoss(card.Prefab, out TipoBoss tipoBossCard);

                if (card.OverlayCadeado != null)
                    card.OverlayCadeado.SetActive(!desbloqueado);

                if (card.IconeSprite != null)
                {
                    card.IconeSprite.color = desbloqueado
                        ? card.Prefab.CorBase
                        : Color.Lerp(card.Prefab.CorBase, new Color(0.14f, 0.16f, 0.22f, 1f), disponivelLoja ? 0.52f : 0.72f);
                }

                card.Borda.color = selecionado
                    ? new Color(1.0f, 0.86f, 0.30f, 1f)
                    : (equipado
                        ? new Color(0.24f, 0.78f, 0.42f, 1f)
                        : (desbloqueado
                            ? new Color(0.32f, 0.54f, 0.78f, 1f)
                            : (!disponivelLoja
                                ? new Color(0.66f, 0.20f, 0.34f, 1f)
                                : new Color(0.22f, 0.26f, 0.34f, 1f))));

                card.Fundo.color = selecionado
                    ? new Color(0.16f, 0.24f, 0.36f, 1f)
                    : (desbloqueado
                        ? new Color(0.11f, 0.15f, 0.23f, 1f)
                        : new Color(0.08f, 0.10f, 0.15f, 1f));

                if (equipado)
                {
                    card.Badge.text = "[EQUIPADO]";
                    card.Badge.color = new Color(0.32f, 0.92f, 0.52f, 1f);
                }
                else if (desbloqueado)
                {
                    card.Badge.text = $"${card.Prefab.CustoOuro} • LIVRE";
                    card.Badge.color = new Color(0.55f, 0.88f, 1.0f, 1f);
                }
                else if (!disponivelLoja && tipoBossCard != TipoBoss.Nenhum)
                {
                    card.Badge.text = $"CHEFE FASE {tipoBossCard.ObterNumeroFase()}";
                    card.Badge.color = new Color(1.0f, 0.44f, 0.54f, 1f);
                }
                else if (temInicial)
                {
                    card.Badge.text = "GRÁTIS (INICIAL)";
                    card.Badge.color = new Color(0.45f, 1.0f, 0.84f, 1f);
                }
                else
                {
                    card.Badge.text = $"{GerenciadorDeEquipe.CustoDesbloqueio} ESTRELAS";
                    card.Badge.color = estrelasAtuais >= GerenciadorDeEquipe.CustoDesbloqueio
                        ? new Color(1.0f, 0.86f, 0.30f, 1f)
                        : new Color(0.72f, 0.62f, 0.46f, 0.92f);
                }
            }

            AtualizarContadorFiltradosSemResetScroll();
            AtualizarBarraMeuTime();
            AtualizarPainelDetalhes();
            AtualizarResumoEquipeMenu();
        }

        private void AtualizarContadorFiltradosSemResetScroll()
        {
            if (_textoContadorFiltrados == null) return;

            int visiveis = 0;
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].Raiz != null && _cards[i].Raiz.activeSelf)
                    visiveis++;
            }

            bool temFiltro = !string.IsNullOrWhiteSpace(_textoPesquisa) || _filtrosElementos.Count > 0 || _filtrosSeries.Count > 0;
            string sufixo = temFiltro ? " (FILTRO ATIVO)" : "";
            _textoContadorFiltrados.text = $"EXIBINDO {visiveis} / {_cards.Count} PERSONAGENS • DESBLOQUEADOS: {GerenciadorDeEquipe.TotalDesbloqueados}{sufixo}";
        }

        private void AtualizarBarraMeuTime()
        {
            var equipados = GerenciadorDeEquipe.Equipados;
            if (_textoContadorTime != null)
                _textoContadorTime.text = $"{equipados.Count} / {GerenciadorDeEquipe.MaxEquipados} EQUIPADOS";

            for (int i = 0; i < _slotsMeuTime.Count; i++)
            {
                var slot = _slotsMeuTime[i];
                bool temPersonagem = i < equipados.Count && equipados[i] != null;
                slot.PrefabAtual = temPersonagem ? equipados[i] : null;
                slot.ConteudoOcupado.SetActive(temPersonagem);
                slot.ConteudoVazio.SetActive(!temPersonagem);
                slot.Botao.interactable = temPersonagem;

                if (temPersonagem)
                {
                    Torre p = slot.PrefabAtual;
                    bool emFoco = p == _personagemEmFoco;
                    slot.SpriteIcone.sprite = p.SpriteVisual;
                    slot.SpriteIcone.color = p.CorBase;
                    slot.BadgeElemento.DefinirVisivel(true);
                    slot.BadgeElemento.DefinirElementos(p.Elemento, p.TemElementoSecundario, p.ElementoSecundario);
                    slot.Nome.text = p.NomePersonagem;
                    slot.SubInfo.text = $"${p.CustoOuro} • MÁX. {p.LimitePorMapa}";
                    slot.Borda.color = emFoco
                        ? new Color(1.0f, 0.86f, 0.30f, 1f)
                        : new Color(0.24f, 0.78f, 0.42f, 1f);
                    slot.Fundo.color = emFoco
                        ? new Color(0.16f, 0.24f, 0.36f, 1f)
                        : new Color(0.11f, 0.16f, 0.24f, 1f);
                }
                else
                {
                    slot.Borda.color = new Color(0.22f, 0.28f, 0.38f, 0.85f);
                    slot.Fundo.color = new Color(0.08f, 0.11f, 0.17f, 0.95f);
                }
            }
        }

        private void AtualizarPainelDetalhes()
        {
            if (_personagemEmFoco == null)
            {
                _detalheNome.text = "NENHUM PERSONAGEM";
                if (_detalheSerie != null)
                    _detalheSerie.text = "SÉRIE: -";
                _detalheStatus.text = "Crie Prefabs em Resources/Prefabs";
                _badgeElementoDetalhe.DefinirVisivel(false);
                _detalheLimite.text = "-";
                _detalheNomePoder.text = "PODER";
                _detalheDescricaoPoder.text = "-";
                _botaoEquiparDesequipar.interactable = false;
                _fundoBotaoEquipar.color = CorBotaoDesabilitado;
                return;
            }

            bool desbloqueado = GerenciadorDeEquipe.EstaDesbloqueado(_personagemEmFoco);
            bool equipado = GerenciadorDeEquipe.EstaEquipado(_personagemEmFoco);
            bool disponivelLoja = GerenciadorDeEquipe.EstaDisponivelNaLoja(_personagemEmFoco);
            GerenciadorDeEquipe.EhPersonagemDeBoss(_personagemEmFoco, out TipoBoss tipoBossFoco);
            bool equipeCheia = !equipado && GerenciadorDeEquipe.Equipados.Count >= GerenciadorDeEquipe.MaxEquipados;
            bool temInicial = GerenciadorDeEquipe.TemEscolhaInicialDisponivel;
            int estrelasAtuais = GerenciadorDeEstrelas.Estrelas;

            _detalheSprite.sprite = _personagemEmFoco.SpriteVisual;
            _detalheSprite.color = desbloqueado
                ? _personagemEmFoco.CorBase
                : Color.Lerp(_personagemEmFoco.CorBase, new Color(0.14f, 0.16f, 0.22f, 1f), disponivelLoja ? 0.45f : 0.68f);
            _detalheNome.text = _personagemEmFoco.NomePersonagem.ToUpperInvariant();
            if (_detalheSerie != null)
                _detalheSerie.text = $"SÉRIE: {_personagemEmFoco.Serie.ToUpperInvariant()}";

            if (equipado)
            {
                _detalheStatus.text = "STATUS: EQUIPADO";
                _detalheStatus.color = new Color(0.32f, 0.92f, 0.52f, 1f);
            }
            else if (desbloqueado)
            {
                _detalheStatus.text = "STATUS: DESBLOQUEADO";
                _detalheStatus.color = new Color(0.55f, 0.88f, 1.0f, 1f);
            }
            else if (!disponivelLoja && tipoBossFoco != TipoBoss.Nenhum)
            {
                _detalheStatus.text = $"STATUS: DERROTE O CHEFE DA FASE {tipoBossFoco.ObterNumeroFase()}";
                _detalheStatus.color = new Color(1.0f, 0.42f, 0.50f, 1f);
            }
            else if (temInicial)
            {
                _detalheStatus.text = "STATUS: INICIAL GRÁTIS";
                _detalheStatus.color = new Color(0.45f, 1.0f, 0.84f, 1f);
            }
            else
            {
                _detalheStatus.text = $"STATUS: TRANCADO ({GerenciadorDeEquipe.CustoDesbloqueio} ESTRELAS)";
                _detalheStatus.color = new Color(1.0f, 0.72f, 0.30f, 1f);
            }

            _badgeElementoDetalhe.DefinirVisivel(true);
            _badgeElementoDetalhe.DefinirElementos(_personagemEmFoco.Elemento, _personagemEmFoco.TemElementoSecundario, _personagemEmFoco.ElementoSecundario);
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

            if (!desbloqueado)
            {
                if (!disponivelLoja && tipoBossFoco != TipoBoss.Nenhum)
                {
                    _botaoEquiparDesequipar.interactable = false;
                    _fundoBotaoEquipar.color = CorBotaoDesabilitado;
                    _textoBotaoEquipar.text = $"DERROTE O CHEFE DA FASE {tipoBossFoco.ObterNumeroFase()}";
                }
                else if (temInicial)
                {
                    _botaoEquiparDesequipar.interactable = true;
                    _fundoBotaoEquipar.color = CorBotaoInicialGratis;
                    _textoBotaoEquipar.text = $"ESCOLHER INICIAL GRÁTIS ({GerenciadorDeEquipe.EscolhasIniciaisRestantes} REST.)";
                }
                else if (estrelasAtuais >= GerenciadorDeEquipe.CustoDesbloqueio)
                {
                    _botaoEquiparDesequipar.interactable = true;
                    _fundoBotaoEquipar.color = CorBotaoComprar;
                    _textoBotaoEquipar.text = $"COMPRAR ({GerenciadorDeEquipe.CustoDesbloqueio} ESTRELAS)";
                }
                else
                {
                    _botaoEquiparDesequipar.interactable = false;
                    _fundoBotaoEquipar.color = CorBotaoDesabilitado;
                    _textoBotaoEquipar.text = $"TRANCADO ({estrelasAtuais}/{GerenciadorDeEquipe.CustoDesbloqueio} ESTRELAS)";
                }
            }
            else if (equipado)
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
                _textoAvisoMenu.text = $"EQUIPE PRONTA: {qtd} / {GerenciadorDeEquipe.MaxEquipados} PERSONAGEM(NS) • ESTRELAS: {GerenciadorDeEstrelas.Estrelas}";
            }
            else if (GerenciadorDeEquipe.TotalDesbloqueados == 0)
            {
                _textoAvisoMenu.color = new Color(1.0f, 0.80f, 0.34f, 1f);
                _textoAvisoMenu.text = "SEM PERSONAGENS — ABRA 'PERSONAGENS' PARA ESCOLHER 2 INICIAIS GRÁTIS!";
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
                new Vector2(0f, posY), new Vector2(604f, 40f), new Color(0.11f, 0.15f, 0.22f, 0.95f));

            CriarTextoRetro(linha.transform, "Rotulo", rotulo, 19, TextAnchor.MiddleLeft,
                new Color(0.76f, 0.84f, 0.92f, 1f),
                new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(16f, 0f), Vector2.zero);

            return CriarTextoRetro(linha.transform, "Valor", "-", 21, TextAnchor.MiddleRight,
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
