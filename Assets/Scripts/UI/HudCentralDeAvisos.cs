using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Mapa;
using TowerDefense.Sistemas;
using TowerDefense.Visual;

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
        private Text _textoEstrelas;
        private Text _textoFeedAvisos;
        private Button _botaoIniciarOnda;
        private Text _textoBotaoOnda;
        private Button _botaoVelocidade;
        private Image _fundoBotaoVelocidade;
        private Text _textoBotaoVelocidade;
        private bool _velocidade2x;
        private GameObject _painelCountdown;
        private Text _textoCountdown;
        private GameObject _painelFimDeJogo;
        private Text _textoFimDeJogo;
        private Button _botaoProximaFase;
        private GameObject _painelConfirmarMenu;
        private PainelGuiaDoJogo _painelGuia;
        private bool _guiaAberto;
        private int _ouroAtual;
        private TipoBoss _bossDerrotadoNaPartida = TipoBoss.Nenhum;

        private class SlotPersonagemUI
        {
            public Image Fundo;
            public Image Borda;
            public Text TextoCusto;
            public Text TextoLimite;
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
            CentralDeAvisos.OnEstrelasAlteradas += AoEstrelasAlteradas;
            CentralDeAvisos.OnVidaBaseAlterada += AoVidaBaseAlterada;
            CentralDeAvisos.OnOndaIniciada += AoOndaIniciada;
            CentralDeAvisos.OnOndaConcluida += AoOndaConcluida;
            CentralDeAvisos.OnTotalOndasAlterado += AoTotalOndasAlterado;
            CentralDeAvisos.OnCountdownOnda += AoCountdownOnda;
            CentralDeAvisos.OnPersonagemSelecionado += AoPersonagemSelecionado;
            CentralDeAvisos.OnTorreConstruida += AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreVendida += AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreDestruidaPorBoss += AoTorreDestruidaPorBoss;
            CentralDeAvisos.OnQteIniciado += AoQteIniciado;
            CentralDeAvisos.OnQteOrbesIniciado += AoQteOrbesIniciado;
            CentralDeAvisos.OnQteSolicitado += AoQteSolicitado;
            CentralDeAvisos.OnBossDerrotado += AoBossDerrotado;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
            CentralDeAvisos.OnAvisoLogado += AoAvisoLogado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnOuroAlterado -= AoOuroAlterado;
            CentralDeAvisos.OnEstrelasAlteradas -= AoEstrelasAlteradas;
            CentralDeAvisos.OnVidaBaseAlterada -= AoVidaBaseAlterada;
            CentralDeAvisos.OnOndaIniciada -= AoOndaIniciada;
            CentralDeAvisos.OnOndaConcluida -= AoOndaConcluida;
            CentralDeAvisos.OnTotalOndasAlterado -= AoTotalOndasAlterado;
            CentralDeAvisos.OnCountdownOnda -= AoCountdownOnda;
            CentralDeAvisos.OnPersonagemSelecionado -= AoPersonagemSelecionado;
            CentralDeAvisos.OnTorreConstruida -= AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreVendida -= AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreDestruidaPorBoss -= AoTorreDestruidaPorBoss;
            CentralDeAvisos.OnQteIniciado -= AoQteIniciado;
            CentralDeAvisos.OnQteOrbesIniciado -= AoQteOrbesIniciado;
            CentralDeAvisos.OnQteSolicitado -= AoQteSolicitado;
            CentralDeAvisos.OnBossDerrotado -= AoBossDerrotado;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            CentralDeAvisos.OnAvisoLogado -= AoAvisoLogado;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (gerenciadorDeOndas == null)
                gerenciadorDeOndas = FindAnyObjectByType<GerenciadorDeOndas>();
            if (construtorDeTorres == null)
                construtorDeTorres = FindAnyObjectByType<ConstrutorDeTorres>();

            DefinirVelocidade2x(false, publicarEvento: false);
            PopularBarraPersonagens();
            AoEstrelasAlteradas(GerenciadorDeEstrelas.Estrelas, 0);
            AtualizarRotuloOnda(gerenciadorDeOndas != null ? gerenciadorDeOndas.OndaAtual : 0, false);
            AoAvisoLogado("[Sistema] Selecione um personagem na barra inferior [1] e clique em um slot.");
        }

        // --- Reações aos eventos ---

        private void AoEstrelasAlteradas(int estrelasAtuais, int variacao)
        {
            if (_textoEstrelas != null)
                _textoEstrelas.text = $"ESTRELAS: {estrelasAtuais}";
        }

        private void AoOuroAlterado(int ouroAtual)
        {
            _ouroAtual = ouroAtual;
            if (_textoOuro != null)
                _textoOuro.text = $"OURO: {ouroAtual}";

            AtualizarCoresCustoHotbar();
            AtualizarContadoresLimiteHotbar();
        }

        private void AoVidaBaseAlterada(int vidaAtual, int vidaMaxima)
        {
            if (_textoVida != null)
                _textoVida.text = $"BASE: {vidaAtual}/{vidaMaxima}";
        }

        private void AoOndaIniciada(int numeroOnda, int totalInimigos)
        {
            if (_painelCountdown != null)
                _painelCountdown.SetActive(false);

            AtualizarRotuloOnda(numeroOnda, true);
        }

        private void AoOndaConcluida(int numeroOnda)
        {
            AtualizarRotuloOnda(numeroOnda, false);
        }

        private void AoTotalOndasAlterado(int ondaAtual, int novoTotalOndas)
        {
            if (_textoOnda != null)
            {
                _textoOnda.text = $"ONDA: {ondaAtual}/{novoTotalOndas}";
                _textoOnda.color = new Color(1.0f, 0.42f, 0.42f, 1f);
            }
            if (_textoBotaoOnda != null)
                _textoBotaoOnda.text = $"Onda {ondaAtual}/{novoTotalOndas} — Fase Secreta!";
        }

        private void AoCountdownOnda(int proximaOnda, int segundosRestantes)
        {
            bool mostrar = segundosRestantes > 0;
            if (_painelCountdown != null)
                _painelCountdown.SetActive(mostrar);

            if (mostrar)
            {
                if (_textoCountdown != null)
                    _textoCountdown.text = $"PRÓXIMA ONDA ({proximaOnda}) EM: {segundosRestantes}s";
                if (_textoBotaoOnda != null)
                    _textoBotaoOnda.text = $"Onda {proximaOnda} em {segundosRestantes}s...";
                if (_botaoIniciarOnda != null)
                    _botaoIniciarOnda.interactable = false;
            }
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

        private void AoQteIniciado(Inimigo boss, char[] letras, float duracao)
        {
            _painelGuia?.Fechar();
        }

        private void AoQteOrbesIniciado(Inimigo boss, int quantidadeOrbes, float duracao)
        {
            _painelGuia?.Fechar();
        }

        private void AoQteSolicitado(DadosQteBoss dados)
        {
            _painelGuia?.Fechar();
        }

        private void AoBossDerrotado(TipoBoss tipoBoss)
        {
            _bossDerrotadoNaPartida = tipoBoss;
        }

        private void AoAlternarGuiaAberto(bool aberto)
        {
            _guiaAberto = aberto;
            Time.timeScale = aberto ? 0f : (_velocidade2x ? 2f : 1f);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _painelGuia?.Fechar();
            DefinirVelocidade2x(false, publicarEvento: false);

            if (_painelCountdown != null)
                _painelCountdown.SetActive(false);
            if (_botaoIniciarOnda != null)
                _botaoIniciarOnda.interactable = false;
            if (_botaoVelocidade != null)
                _botaoVelocidade.interactable = false;

            if (_painelFimDeJogo != null)
                _painelFimDeJogo.SetActive(true);

            bool temProximaFase = vitoria && SelecaoDeMapa.FaseEscolhida < ConfiguracaoDeFases.TotalFases;
            if (_botaoProximaFase != null)
                _botaoProximaFase.gameObject.SetActive(temProximaFase);

            if (_textoFimDeJogo != null)
            {
                string linhaBoss = vitoria && _bossDerrotadoNaPartida != TipoBoss.Nenhum
                    ? $"\nVOCÊ DERROTOU {_bossDerrotadoNaPartida.ObterNome().ToUpperInvariant()}, AGORA ELE ESTÁ LIBERADO NA LOJA!"
                    : "";
                _textoFimDeJogo.fontSize = string.IsNullOrEmpty(linhaBoss) ? 42 : 30;
                _textoFimDeJogo.text = vitoria
                    ? $"VITÓRIA — FASE {SelecaoDeMapa.FaseEscolhida}!{linhaBoss}"
                    : $"DERROTA — FASE {SelecaoDeMapa.FaseEscolhida}!\nA base foi destruída.";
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
            int total = gerenciadorDeOndas != null ? gerenciadorDeOndas.TotalOndas : 15;
            bool partidaIniciada = gerenciadorDeOndas != null && gerenciadorDeOndas.PartidaIniciada;

            if (_textoOnda != null)
                _textoOnda.text = $"ONDA: {numeroOnda}/{total}";

            if (_botaoIniciarOnda != null)
                _botaoIniciarOnda.interactable = !partidaIniciada && numeroOnda == 0;

            if (_textoBotaoOnda != null)
            {
                if (!partidaIniciada && numeroOnda == 0)
                    _textoBotaoOnda.text = "Iniciar Partida [Espaço]";
                else if (emAndamento)
                    _textoBotaoOnda.text = $"Onda {numeroOnda}/{total} em andamento";
                else if (numeroOnda < total)
                    _textoBotaoOnda.text = $"Preparando Onda {numeroOnda + 1}...";
                else
                    _textoBotaoOnda.text = "Ondas concluídas";
            }
        }

        private void AlternarVelocidade2x()
        {
            DefinirVelocidade2x(!_velocidade2x, publicarEvento: true);
        }

        private void DefinirVelocidade2x(bool ativar, bool publicarEvento)
        {
            _velocidade2x = ativar;
            if (!_guiaAberto)
                Time.timeScale = _velocidade2x ? 2f : 1f;

            if (_textoBotaoVelocidade != null)
                _textoBotaoVelocidade.text = _velocidade2x ? ">> 2x" : ">>";
            if (_fundoBotaoVelocidade != null)
                _fundoBotaoVelocidade.color = _velocidade2x
                    ? new Color(0.92f, 0.56f, 0.14f, 1f)
                    : new Color(0.24f, 0.30f, 0.42f, 1f);

            if (publicarEvento)
                CentralDeAvisos.AvisarVelocidadeJogoAlterada(Time.timeScale);
        }

        private void AoQuantidadeTorresAlterada(Torre torre, int valor)
        {
            AtualizarContadoresLimiteHotbar();
        }

        private void AoTorreDestruidaPorBoss(Inimigo boss, Torre torre)
        {
            AtualizarContadoresLimiteHotbar(ignorar: torre);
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

        private void AtualizarContadoresLimiteHotbar(Torre ignorar = null)
        {
            for (int i = 0; i < _slotsHotbar.Count; i++)
            {
                var slot = _slotsHotbar[i];
                if (slot.Prefab == null || slot.TextoLimite == null) continue;

                int colocadas = Torre.ContarAtivasDoPersonagem(slot.Prefab.NomePersonagem, ignorar);
                int limite = slot.Prefab.LimitePorMapa;
                slot.TextoLimite.text = $"{colocadas}/{limite}";
                slot.TextoLimite.color = colocadas >= limite
                    ? new Color(0.96f, 0.38f, 0.38f, 1f)
                    : new Color(0.70f, 0.86f, 1.0f, 0.94f);
            }
        }

        // --- Construção da UI ---

        private Transform _containerHotbar;

        private void GarantirEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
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

            _textoOuro = CriarTexto(barraTopo.transform, "TextoOuro", "OURO: 100", 25, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.84f, 0.28f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(185f, 0f));

            _textoVida = CriarTexto(barraTopo.transform, "TextoVida", "BASE: 10/10", 25, TextAnchor.MiddleLeft,
                new Color(0.32f, 0.88f, 0.58f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(212f, 0f), new Vector2(200f, 0f));

            _textoOnda = CriarTexto(barraTopo.transform, "TextoOnda", "ONDA: 0/15", 25, TextAnchor.MiddleLeft,
                new Color(0.75f, 0.86f, 1.0f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(418f, 0f), new Vector2(192f, 0f));

            var iconeEstrelaObj = new GameObject("IconeEstrelaHud");
            iconeEstrelaObj.transform.SetParent(barraTopo.transform, false);
            var iconeEstrelaRect = iconeEstrelaObj.AddComponent<RectTransform>();
            iconeEstrelaRect.anchorMin = new Vector2(0f, 0.5f);
            iconeEstrelaRect.anchorMax = new Vector2(0f, 0.5f);
            iconeEstrelaRect.pivot = new Vector2(0f, 0.5f);
            iconeEstrelaRect.anchoredPosition = new Vector2(618f, 0f);
            iconeEstrelaRect.sizeDelta = new Vector2(28f, 28f);
            var iconeEstrelaImg = iconeEstrelaObj.AddComponent<Image>();
            iconeEstrelaImg.sprite = FabricaSprites.IconeEstrela;
            iconeEstrelaImg.color = new Color(1.0f, 0.88f, 0.28f, 1f);
            iconeEstrelaImg.preserveAspect = true;

            _textoEstrelas = CriarTexto(barraTopo.transform, "TextoEstrelas", "ESTRELAS: 0", 25, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.90f, 0.34f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(652f, 0f), new Vector2(212f, 0f));

            CriarTexto(barraTopo.transform, "TextoDica",
                "Clique na torre: Upgrade | [1-5] Personagem",
                14, TextAnchor.MiddleCenter, new Color(0.78f, 0.82f, 0.88f, 0.9f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(71f, 0f), new Vector2(320f, 0f));

            CriarBotao(barraTopo.transform, "BotaoGuiaHud", "?",
                new Color(0.18f, 0.44f, 0.74f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-666f, 0f), new Vector2(52f, 54f),
                () => _painelGuia?.Alternar());

            // Botão REINICIAR com ícone padrão de círculo com seta
            var (botaoReiniciar, textoReiniciar) = CriarBotao(barraTopo.transform, "BotaoReiniciarHud", "Reiniciar",
                new Color(0.24f, 0.44f, 0.36f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-514f, 0f), new Vector2(142f, 54f),
                () =>
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                });
            if (textoReiniciar != null)
            {
                textoReiniciar.fontSize = 19;
                var txtRect = textoReiniciar.GetComponent<RectTransform>();
                txtRect.offsetMin = new Vector2(36f, 0f);
                txtRect.offsetMax = new Vector2(-6f, 0f);
            }
            var iconeReiniciarObj = new GameObject("IconeReiniciar");
            iconeReiniciarObj.transform.SetParent(botaoReiniciar.transform, false);
            var iconeReiniciarRect = iconeReiniciarObj.AddComponent<RectTransform>();
            iconeReiniciarRect.anchorMin = new Vector2(0f, 0.5f);
            iconeReiniciarRect.anchorMax = new Vector2(0f, 0.5f);
            iconeReiniciarRect.pivot = new Vector2(0f, 0.5f);
            iconeReiniciarRect.anchoredPosition = new Vector2(10f, 0f);
            iconeReiniciarRect.sizeDelta = new Vector2(26f, 26f);
            var iconeReiniciarImg = iconeReiniciarObj.AddComponent<Image>();
            iconeReiniciarImg.sprite = FabricaSprites.IconeReiniciar;
            iconeReiniciarImg.color = Color.white;
            iconeReiniciarImg.preserveAspect = true;
            iconeReiniciarImg.raycastTarget = false;

            CriarBotao(barraTopo.transform, "BotaoMenu", "Menu",
                new Color(0.26f, 0.30f, 0.40f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-416f, 0f), new Vector2(88f, 54f),
                () => _painelConfirmarMenu?.SetActive(true));

            (_botaoVelocidade, _textoBotaoVelocidade) = CriarBotao(barraTopo.transform, "BotaoVelocidade2x", ">>",
                new Color(0.24f, 0.30f, 0.42f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-320f, 0f), new Vector2(86f, 54f),
                AlternarVelocidade2x);
            _fundoBotaoVelocidade = _botaoVelocidade.GetComponent<Image>();

            (_botaoIniciarOnda, _textoBotaoOnda) = CriarBotao(barraTopo.transform, "BotaoIniciarOnda",
                "Iniciar Partida [Espaço]", new Color(0.18f, 0.52f, 0.86f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(290f, 54f),
                () => gerenciadorDeOndas?.IniciarProximaOnda());

            // Banner de Countdown (5 segundos) entre ondas
            _painelCountdown = CriarPainel(canvasObj.transform, "PainelCountdownOnda",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(460f, 54f), new Color(0.95f, 0.62f, 0.14f, 0.96f));

            var mioloCountdown = CriarPainel(_painelCountdown.transform, "FundoCountdown",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-6f, -6f), new Color(0.08f, 0.10f, 0.16f, 0.94f));

            _textoCountdown = CriarTexto(mioloCountdown.transform, "TextoCountdown",
                "PRÓXIMA ONDA (2) EM: 5s", 24, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.86f, 0.34f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _textoCountdown.fontStyle = FontStyle.Bold;
            _painelCountdown.SetActive(false);

            // Painel de Feed da Central de Avisos (canto inferior esquerdo)
            var painelLog = CriarPainel(canvasObj.transform, "PainelCentralAvisos",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 14f), new Vector2(480f, 160f), new Color(0.07f, 0.09f, 0.13f, 0.80f));

            _textoFeedAvisos = CriarTexto(painelLog.transform, "TextoFeedAvisos",
                "CENTRAL DE AVISOS", 18, TextAnchor.UpperLeft,
                new Color(0.84f, 0.91f, 0.97f, 0.96f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-20f, -16f));

            // Barra inferior de Personagens (ampliada para melhor legibilidade)
            var barraPersonagens = CriarPainel(canvasObj.transform, "BarraPersonagens",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(44f, 14f), new Vector2(940f, 178f), new Color(0.07f, 0.09f, 0.14f, 0.92f));

            var tituloPersonagens = CriarTexto(barraPersonagens.transform, "TituloPersonagens", "PERSONAGENS", 20, TextAnchor.UpperCenter,
                new Color(0.72f, 0.82f, 0.94f, 0.96f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -5f), new Vector2(0f, 26f));
            tituloPersonagens.fontStyle = FontStyle.Bold;

            var containerObj = new GameObject("SlotsHotbar");
            containerObj.transform.SetParent(barraPersonagens.transform, false);
            var containerRect = containerObj.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0f, 0f);
            containerRect.anchorMax = new Vector2(1f, 1f);
            containerRect.offsetMin = new Vector2(16f, 10f);
            containerRect.offsetMax = new Vector2(-16f, -32f);

            var layout = containerObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            _containerHotbar = containerObj.transform;

            // Painel detalhado da Torre Selecionada (sprite, categorias, Upgrade +20%, Vender e botão X)
            var painelInspecao = gameObject.AddComponent<PainelInspecaoTorre>();
            painelInspecao.Construir(canvasObj.transform, _fonte, _ouroAtual);

            // Controlador de Quick-Time Event (QTE) do Boss Mago
            var controladorQte = gameObject.AddComponent<ControladorQteBoss>();
            controladorQte.Construir(canvasObj.transform, _fonte);

            // Painel de Fim de Jogo (oculto inicialmente)
            _painelFimDeJogo = CriarPainel(canvasObj.transform, "PainelFimDeJogo",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(820f, 330f), new Color(0.06f, 0.08f, 0.12f, 0.94f));

            _textoFimDeJogo = CriarTexto(_painelFimDeJogo.transform, "TextoFimDeJogo", "",
                42, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0f, 0.40f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-40f, -20f));

            var botoesFimObj = new GameObject("BotoesFimDeJogo");
            botoesFimObj.transform.SetParent(_painelFimDeJogo.transform, false);
            var botoesFimRect = botoesFimObj.AddComponent<RectTransform>();
            botoesFimRect.anchorMin = new Vector2(0f, 0f);
            botoesFimRect.anchorMax = new Vector2(1f, 0f);
            botoesFimRect.pivot = new Vector2(0.5f, 0f);
            botoesFimRect.anchoredPosition = new Vector2(0f, 32f);
            botoesFimRect.sizeDelta = new Vector2(-56f, 68f);

            var botoesFimLayout = botoesFimObj.AddComponent<HorizontalLayoutGroup>();
            botoesFimLayout.spacing = 16f;
            botoesFimLayout.childAlignment = TextAnchor.MiddleCenter;
            botoesFimLayout.childControlWidth = true;
            botoesFimLayout.childControlHeight = true;
            botoesFimLayout.childForceExpandWidth = true;
            botoesFimLayout.childForceExpandHeight = true;

            (_botaoProximaFase, _) = CriarBotao(botoesFimObj.transform, "BotaoProximaFase", "Próxima Fase >>",
                new Color(0.16f, 0.58f, 0.88f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                () =>
                {
                    SelecaoDeMapa.EscolherFase(SelecaoDeMapa.FaseEscolhida + 1);
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                });

            CriarBotao(botoesFimObj.transform, "BotaoReiniciar", "Jogar Novamente",
                new Color(0.22f, 0.65f, 0.45f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));

            CriarBotao(botoesFimObj.transform, "BotaoMenuFim", "Menu Inicial",
                new Color(0.24f, 0.34f, 0.48f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                () => InicializadorDoJogo.VoltarParaTelaInicial());

            _painelFimDeJogo.SetActive(false);

            // Modal de confirmação ao clicar em "Menu" (bloqueia cliques no mapa enquanto aberto)
            _painelConfirmarMenu = CriarPainel(canvasObj.transform, "PainelConfirmarMenu",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.65f));

            var caixaConfirmar = CriarPainel(_painelConfirmarMenu.transform, "CaixaConfirmarMenu",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(640f, 240f), new Color(0.08f, 0.10f, 0.16f, 0.98f));

            var textoConfirmar = CriarTexto(caixaConfirmar.transform, "TextoConfirmarMenu",
                "Deseja mesmo voltar ao menu principal?", 30, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0f, 0.44f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-40f, -20f));
            textoConfirmar.fontStyle = FontStyle.Bold;

            var botoesConfirmarObj = new GameObject("BotoesConfirmarMenu");
            botoesConfirmarObj.transform.SetParent(caixaConfirmar.transform, false);
            var botoesConfirmarRect = botoesConfirmarObj.AddComponent<RectTransform>();
            botoesConfirmarRect.anchorMin = new Vector2(0f, 0f);
            botoesConfirmarRect.anchorMax = new Vector2(1f, 0f);
            botoesConfirmarRect.pivot = new Vector2(0.5f, 0f);
            botoesConfirmarRect.anchoredPosition = new Vector2(0f, 28f);
            botoesConfirmarRect.sizeDelta = new Vector2(-72f, 64f);

            var botoesConfirmarLayout = botoesConfirmarObj.AddComponent<HorizontalLayoutGroup>();
            botoesConfirmarLayout.spacing = 24f;
            botoesConfirmarLayout.childAlignment = TextAnchor.MiddleCenter;
            botoesConfirmarLayout.childControlWidth = true;
            botoesConfirmarLayout.childControlHeight = true;
            botoesConfirmarLayout.childForceExpandWidth = true;
            botoesConfirmarLayout.childForceExpandHeight = true;

            CriarBotao(botoesConfirmarObj.transform, "BotaoConfirmarMenuSim", "Sim",
                new Color(0.76f, 0.24f, 0.24f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                () => InicializadorDoJogo.VoltarParaTelaInicial());

            CriarBotao(botoesConfirmarObj.transform, "BotaoConfirmarMenuNao", "Não",
                new Color(0.24f, 0.34f, 0.48f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                () => _painelConfirmarMenu.SetActive(false));

            _painelConfirmarMenu.SetActive(false);

            // Painel Guia do Jogo ("?") exibido por cima do HUD
            _painelGuia = gameObject.AddComponent<PainelGuiaDoJogo>();
            _painelGuia.Construir(canvasObj.transform, _fonte, AoAlternarGuiaAberto);

            // Overlay de transição de fase em tela cheia (acima da HUD e do Guia)
            var transicao = gameObject.AddComponent<TransicaoDeFaseUI>();
            transicao.Construir(_fonte);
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
            AtualizarContadoresLimiteHotbar();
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
            var txtAtalho = CriarTexto(fundoObj.transform, "Atalho", $"{indice + 1}", 22, TextAnchor.UpperLeft,
                new Color(0.76f, 0.82f, 0.92f, 0.92f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(8f, -5f), new Vector2(30f, 26f));
            txtAtalho.fontStyle = FontStyle.Bold;

            Text textoCusto = null;
            Text textoLimite = null;

            if (prefab != null)
            {
                // Contador de limite (colocadas/máximo) abaixo do atalho
                textoLimite = CriarTexto(fundoObj.transform, "LimiteSlot", $"0/{prefab.LimitePorMapa}", 15, TextAnchor.UpperLeft,
                    new Color(0.70f, 0.86f, 1.0f, 0.94f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(6f, -30f), new Vector2(54f, 22f));
                textoLimite.fontStyle = FontStyle.Bold;

                // Ícone representando o personagem/torre (usa sprite real do Prefab)
                var iconeObj = new GameObject("Icone");
                iconeObj.transform.SetParent(fundoObj.transform, false);
                var iconeRect = iconeObj.AddComponent<RectTransform>();
                iconeRect.anchorMin = new Vector2(0.5f, 0.68f);
                iconeRect.anchorMax = new Vector2(0.5f, 0.68f);
                iconeRect.pivot = new Vector2(0.5f, 0.5f);
                iconeRect.anchoredPosition = Vector2.zero;
                iconeRect.sizeDelta = new Vector2(68f, 58f);
                var iconeImg = iconeObj.AddComponent<Image>();
                iconeImg.sprite = prefab.SpriteVisual;
                iconeImg.color = prefab.CorBase;
                iconeImg.preserveAspect = true;

                // Mini círculo com o símbolo do elemento no canto superior direito do slot (suporta elemento duplo)
                PainelGuiaDoJogo.CriarBadgeElemento(fundoObj.transform, "BadgeElementoSlot",
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-6f, -6f), 30f, prefab.Elemento, prefab.TemElementoSecundario, prefab.ElementoSecundario);

                // Nome
                var txtNome = CriarTexto(fundoObj.transform, "Nome", prefab.NomePersonagem, 21, TextAnchor.MiddleCenter,
                    Color.white,
                    new Vector2(0f, 0.22f), new Vector2(1f, 0.45f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(-8f, 0f));
                txtNome.fontStyle = FontStyle.Bold;

                // Custo
                textoCusto = CriarTexto(fundoObj.transform, "Custo", $"${prefab.CustoOuro}", 22, TextAnchor.MiddleCenter,
                    new Color(1.0f, 0.85f, 0.30f, 1f),
                    new Vector2(0f, 0.02f), new Vector2(1f, 0.24f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
                textoCusto.fontStyle = FontStyle.Bold;

                int indiceLocal = indice;
                var botao = bordaObj.AddComponent<Button>();
                botao.targetGraphic = fundoImg;
                botao.onClick.AddListener(() => construtorDeTorres?.AlternarSelecaoPersonagem(indiceLocal));
            }
            else
            {
                CriarTexto(fundoObj.transform, "Vazio", "Vazio", 22, TextAnchor.MiddleCenter,
                    new Color(0.46f, 0.50f, 0.58f, 0.78f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
            }

            _slotsHotbar.Add(new SlotPersonagemUI
            {
                Borda = bordaImg,
                Fundo = fundoImg,
                TextoCusto = textoCusto,
                TextoLimite = textoLimite,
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
