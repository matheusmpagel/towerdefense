using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TowerDefense.Core;
using TowerDefense.Mapa;
using TowerDefense.Sistemas;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Inimigo (representado por um círculo), configurável via Prefab ([SerializeField]).
    /// Suporta:
    /// - 2 rolagens independentes de modificadores (10% cada -> 1..5), com stacking e visual dedicado;
    /// - Modo reverso (invocado na base pelo Boss Invocador para curar 5% ao alcançá-lo);
    /// - Modo Boss (bola preta grande com rótulo "Mago" ou "Invocador", 20x vida, 30% velocidade e habilidades especiais).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Inimigo : MonoBehaviour
    {
        private const float ChanceModificadorPorRolagem = 0.10f;
        private const float EscalaModificadorDuplicado = 1.42f;
        private const float EscalaCriaturaForte = 1.22f;
        private const float EscalaBoss = 1.45f;
        private const int MultiplicadorVidaBoss = 150;
        private const float FatorVelocidadeBoss = 0.25f;

        private const float RaioExplosaoPadrao = 2.6f;
        private const float DuracaoStunExplosaoPorStack = 2.0f;

        private const float IntervaloHabilidadeBoss = 15.0f;
        private const float IntervaloStunKillua = 5.0f;
        private const float DuracaoStunKillua = 2.0f;
        private const float RaioNevascaToshiro = 6.0f;
        private const float DuracaoCargaAtaqueMortal = 8.0f;
        private const float DuracaoStunBossQte = 5.0f;
        private const float PorcentagemCuraInimigoReverso = 0.05f;

        [Header("Identidade e Visual")]
        [SerializeField] private string nomeInimigo = "Inimigo Básico";
        [SerializeField] private Color corVisual = new Color(0.90f, 0.25f, 0.28f, 1f);
        [SerializeField] private float tamanhoVisual = 0.68f;

        [Header("Atributos")]
        [SerializeField] private int vidaMaxima = 40;
        [SerializeField] private float velocidade = 2.4f;
        [SerializeField] private int recompensaOuro = 30;
        [SerializeField] private int danoNaBase = 1;

        private ModificadorInimigo _modificador1 = ModificadorInimigo.Nenhum;
        private ModificadorInimigo _modificador2 = ModificadorInimigo.Nenhum;
        private TipoBoss _tipoBoss = TipoBoss.Nenhum;
        private bool _ehCriaturaForte;
        private bool _temElemento;
        private Elemento _elemento;

        private int _vidaMaximaEfetiva;
        private int _vidaAtual;
        private int _recompensaOuroEfetiva;
        private int _danoNaBaseEfetivo;
        private float _velocidadeBaseEfetiva;
        private float _acumuladorCura;
        private float _fatorLentidao = 1f;
        private float _lentidaoAte;
        private bool _encerrado;
        private bool _jogoAtivo = true;

        private IReadOnlyList<Vector3> _pontosCaminho;
        private float _comprimentoTotalCaminho;
        private int _indicePontoAtual;
        private float _distanciaPercorrida;

        // Caminho reverso (invocado na base pelo Boss Invocador)
        private bool _direcaoReversa;
        private Inimigo _bossAlvoCura;

        // Estado específico de Boss
        private float _velocidadeNormalSemEscalaBoss;
        private float _tempoProximaHabilidadeBoss;
        private bool _qte75Disparado;
        private bool _qte50Disparado;
        private bool _qte25Disparado;
        private bool _qte35Disparado;
        private int _etapaQteAtual;
        private bool _armadura75Disparada;
        private bool _armadura50Disparada;
        private bool _armadura25Disparada;
        private bool _distorcao75Disparada;
        private bool _distorcao50Disparada;
        private bool _distorcao25Disparada;
        private int _escudoMaximo;
        private int _escudoAtual;
        private float _acumuladorCuraEscudo;
        private bool _sephirothFormaLuz;
        private float _ultimoTempoDano;
        private float _sephirothProximaCuraLuz;
        private bool _carregandoAtaqueMortal;
        private float _tempoProximoPulsoEnergia;
        private float _atordoadoAte;

        private SpriteRenderer _renderer;
        private SpriteRenderer _rendererSimboloElemento;
        private SpriteRenderer _auraBossExternaSr;
        private SpriteRenderer _auraBossInternaSr;
        private Text _textoRotuloBoss;
        private Transform _barraVidaPreenchimento;
        private GameObject _barraEscudoFundo;
        private Transform _barraEscudoPreenchimento;
        private GameObject _indicadorStunBoss;

        public string NomeInimigo => nomeInimigo;
        public int VidaMaxima => vidaMaxima;
        public int VidaMaximaEfetiva => _vidaMaximaEfetiva;
        public float Velocidade => velocidade;
        public int VidaAtual => _vidaAtual;
        public int RecompensaOuro => _recompensaOuroEfetiva > 0 ? _recompensaOuroEfetiva : recompensaOuro;
        public int DanoNaBase => _danoNaBaseEfetivo > 0 ? _danoNaBaseEfetivo : danoNaBase;
        public bool EstaVivo => !_encerrado && _vidaAtual > 0;
        public bool EhBoss => _tipoBoss != TipoBoss.Nenhum;
        public bool InvulneravelPorQte => EhBoss && _carregandoAtaqueMortal;
        public bool EhCriaturaForte => _ehCriaturaForte;
        public bool DerrotaImediataNaBase => EhBoss || _ehCriaturaForte;
        public bool TemElemento => _temElemento;
        public Elemento ElementoAtual => _elemento;
        public TipoBoss TipoBossAtual => _tipoBoss;
        public float ProgressoNoCaminho => _distanciaPercorrida;
        public int IndicePontoAtual => _indicePontoAtual;
        public ModificadorInimigo Modificador1 => _modificador1;
        public ModificadorInimigo Modificador2 => _modificador2;

        private void Awake()
        {
            transform.localScale = new Vector3(tamanhoVisual, tamanhoVisual, 1f);

            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer.sprite == null)
                _renderer.sprite = FabricaSprites.Circulo;
            _renderer.color = corVisual;
            _renderer.sortingOrder = 10;

            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.simulated = true;

            CriarBarraDeVidaSeNecessario();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
            CentralDeAvisos.OnQteConcluido += AoQteConcluido;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            CentralDeAvisos.OnQteConcluido -= AoQteConcluido;
        }

        /// <summary>
        /// Realiza a rolagem de modificadores:
        /// - 1ª rolagem usa a chance da fase/parte atual (0% na Fase 1, até 100% na fase secreta).
        /// - 2ª rolagem SEMPRE mantém 10% fixo (e só ocorre se a 1ª rolagem ativou um modificador).
        /// </summary>
        public static void SortearModificadores(out ModificadorInimigo mod1, out ModificadorInimigo mod2,
            float chancePrimeiraRolagem = ChanceModificadorPorRolagem)
        {
            mod1 = ModificadorInimigo.Nenhum;
            mod2 = ModificadorInimigo.Nenhum;

            if (chancePrimeiraRolagem <= 0f)
                return;

            if (Random.value < chancePrimeiraRolagem)
            {
                mod1 = (ModificadorInimigo)Random.Range(1, 6);
                if (Random.value < ConfiguracaoDeFases.ChanceSegundaRolagemModificador)
                    mod2 = (ModificadorInimigo)Random.Range(1, 6);
            }
        }

        public int ContarModificador(ModificadorInimigo tipo)
        {
            if (tipo == ModificadorInimigo.Nenhum)
                return 0;

            int total = 0;
            if (_modificador1 == tipo) total++;
            if (_modificador2 == tipo) total++;
            return total;
        }

        /// <summary>
        /// Inicializa o inimigo no caminho usando os atributos definidos no Prefab,
        /// aplicando chance de modificador da fase, opção de Elite garantido e multiplicador de vida (fase + dificuldade).
        /// </summary>
        public void Inicializar(IReadOnlyList<Vector3> pontosCaminho, int bonusVida = 0, float bonusVelocidade = 0f,
            bool sortearModificadores = true, Elemento? elemento = null,
            float chanceModificador1 = ChanceModificadorPorRolagem,
            bool forcarElite = false, float chanceModificadorElite = 0f,
            float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = false;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _recompensaOuroEfetiva = recompensaOuro;
            _danoNaBaseEfetivo = danoNaBase;

            ConfigurarBaseComModificadores(pontosCaminho, bonusVida, bonusVelocidade, sortearModificadores,
                chanceModificador1, forcarElite, chanceModificadorElite, multiplicadorVidaFase);
            _indicePontoAtual = 1;
            _distanciaPercorrida = 0f;

            if (_pontosCaminho != null && _pontosCaminho.Count > 0)
                transform.position = _pontosCaminho[0];

            AplicarVisualModificadores();
            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);

            PublicarLogModificadorSeEspecial();
        }

        /// <summary>
        /// Inicializa um inimigo normal (sem modificadores) gerado por um Clonador,
        /// continuando do ponto exato em que o Clonador morreu.
        /// (vidaFixa já deriva da vida efetiva do Clonador, herdando a dificuldade.)
        /// </summary>
        public void InicializarComoClone(IReadOnlyList<Vector3> pontosCaminho, Vector3 posicaoSpawn,
            int vidaFixa, float bonusVelocidade, int indicePontoInicial, float distanciaInicial,
            Elemento? elemento = null)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = false;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _recompensaOuroEfetiva = recompensaOuro;
            _danoNaBaseEfetivo = danoNaBase;
            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);
            _modificador1 = ModificadorInimigo.Nenhum;
            _modificador2 = ModificadorInimigo.Nenhum;

            _vidaMaximaEfetiva = Mathf.Max(1, vidaFixa);
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade);
            _acumuladorCura = 0f;
            _indicePontoAtual = _pontosCaminho != null && _pontosCaminho.Count > 1
                ? Mathf.Clamp(indicePontoInicial, 1, _pontosCaminho.Count - 1)
                : 1;
            _distanciaPercorrida = Mathf.Max(0f, distanciaInicial);
            _encerrado = false;
            _jogoAtivo = true;

            transform.position = posicaoSpawn;

            AplicarVisualModificadores();
            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        /// <summary>
        /// Inicializa um inimigo invocado pelo Boss Invocador:
        /// - direcaoReversa = false: sai à frente do Boss indo para a base;
        /// - direcaoReversa = true: nasce na base fazendo o caminho contrário até o Boss (cura 5% se alcançá-lo).
        /// </summary>
        public void InicializarInvocadoPorBoss(IReadOnlyList<Vector3> pontosCaminho, Vector3 posicaoSpawn,
            int bonusVida, float bonusVelocidade, int indicePontoInicial, float distanciaInicial,
            bool direcaoReversa, Inimigo bossAlvo, Elemento? elemento = null,
            float chanceModificador1 = ChanceModificadorPorRolagem, float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = false;
            _direcaoReversa = direcaoReversa;
            _bossAlvoCura = direcaoReversa ? bossAlvo : null;
            _recompensaOuroEfetiva = recompensaOuro;
            _danoNaBaseEfetivo = danoNaBase;

            ConfigurarBaseComModificadores(pontosCaminho, bonusVida, bonusVelocidade,
                sortearModificadores: chanceModificador1 > 0f,
                chanceModificador1: chanceModificador1,
                forcarElite: false, chanceModificadorElite: 0f,
                multiplicadorVidaFase: multiplicadorVidaFase);

            if (_pontosCaminho != null && _pontosCaminho.Count > 1)
            {
                _indicePontoAtual = direcaoReversa
                    ? Mathf.Clamp(indicePontoInicial, 0, _pontosCaminho.Count - 2)
                    : Mathf.Clamp(indicePontoInicial, 1, _pontosCaminho.Count - 1);
            }
            else
            {
                _indicePontoAtual = 0;
            }

            _distanciaPercorrida = Mathf.Max(0f, distanciaInicial);
            transform.position = posicaoSpawn;

            AplicarVisualModificadores();
            ConfigurarElemento(elemento);
            if (_direcaoReversa)
                CriarAuraInimigoReverso();

            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        /// <summary>
        /// Inicializa a criatura muito forte invocada pelo Boss Invocador caso o jogador falhe o QTE:
        /// 10x a vida normal da onda (escalada pela fase e dificuldade), 40% menos velocidade (0.60x) e derrota imediata ao alcançar a base.
        /// </summary>
        public void InicializarComoCriaturaForte(IReadOnlyList<Vector3> pontosCaminho, Vector3 posicaoSpawn,
            int bonusVida, float bonusVelocidade, int indicePontoInicial, float distanciaInicial,
            Elemento? elemento = null, float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = true;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _modificador1 = ModificadorInimigo.Nenhum;
            _modificador2 = ModificadorInimigo.Nenhum;

            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);

            float multTotal = Mathf.Max(0.1f, multiplicadorVidaFase) * SelecaoDeMapa.MultiplicadorVidaDificuldade;
            int vidaBaseNormal = Mathf.Max(1, Mathf.RoundToInt((vidaMaxima + bonusVida) * multTotal));
            _vidaMaximaEfetiva = Mathf.Max(1, vidaBaseNormal * (MultiplicadorVidaBoss / 2)); // 75x (metade da vida do Boss)
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade) * 0.60f;
            _recompensaOuroEfetiva = 60;
            _danoNaBaseEfetivo = 3;
            _acumuladorCura = 0f;

            _indicePontoAtual = _pontosCaminho != null && _pontosCaminho.Count > 1
                ? Mathf.Clamp(indicePontoInicial, 1, _pontosCaminho.Count - 1)
                : 1;
            _distanciaPercorrida = Mathf.Max(0f, distanciaInicial);
            _encerrado = false;
            _jogoAtivo = true;

            transform.position = posicaoSpawn;

            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
            transform.localScale = new Vector3(EscalaCriaturaForte, EscalaCriaturaForte, 1f);
            _renderer.sprite = FabricaSprites.Circulo;
            _renderer.color = new Color(0.06f, 0.42f, 0.22f, 1f);
            _renderer.sortingOrder = 11;

            var auraObj = new GameObject("AuraCriaturaForte");
            auraObj.transform.SetParent(transform, false);
            auraObj.transform.localPosition = Vector3.zero;
            auraObj.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
            var auraSr = auraObj.AddComponent<SpriteRenderer>();
            auraSr.sprite = FabricaSprites.AnelAlcance;
            auraSr.color = new Color(0.24f, 1.0f, 0.45f, 0.90f);
            auraSr.sortingOrder = 12;

            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        /// <summary>
        /// Inicializa um lacaio especial invocado por um Boss (ex.: Explosivos do Akainu,
        /// Deceleradores do Toshiro ou inimigos com 1-2 modificadores garantidos dos portais do Sephiroth).
        /// </summary>
        public void InicializarEspecialDeBoss(IReadOnlyList<Vector3> pontosCaminho, Vector3 posicaoSpawn,
            int bonusVida, float bonusVelocidade, int indicePontoInicial, float distanciaInicial,
            ModificadorInimigo modForcado, bool garantirModificadoresAleatorios,
            Elemento? elemento = null, float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = false;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _recompensaOuroEfetiva = recompensaOuro;
            _danoNaBaseEfetivo = danoNaBase;
            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);

            if (garantirModificadoresAleatorios)
            {
                _modificador1 = (ModificadorInimigo)Random.Range(1, 6);
                _modificador2 = Random.value < 0.50f
                    ? (ModificadorInimigo)Random.Range(1, 6)
                    : ModificadorInimigo.Nenhum;
            }
            else
            {
                _modificador1 = modForcado;
                _modificador2 = ModificadorInimigo.Nenhum;
            }

            float multTotal = Mathf.Max(0.1f, multiplicadorVidaFase) * SelecaoDeMapa.MultiplicadorVidaDificuldade;
            int vidaBase = Mathf.Max(1, Mathf.RoundToInt((vidaMaxima + bonusVida) * multTotal));
            int stacksElite = ContarModificador(ModificadorInimigo.Elite);
            float multVelElite = stacksElite >= 2 ? 0.50f : (stacksElite == 1 ? 0.70f : 1f);
            _vidaMaximaEfetiva = stacksElite >= 2 ? vidaBase * 4 : (stacksElite == 1 ? vidaBase * 2 : vidaBase);
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade) * multVelElite;
            _acumuladorCura = 0f;

            _indicePontoAtual = _pontosCaminho != null && _pontosCaminho.Count > 1
                ? Mathf.Clamp(indicePontoInicial, 1, _pontosCaminho.Count - 1)
                : 1;
            _distanciaPercorrida = Mathf.Max(0f, distanciaInicial);
            _encerrado = false;
            _jogoAtivo = true;

            transform.position = posicaoSpawn;
            AplicarVisualModificadores();
            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        /// <summary>
        /// Inicializa este inimigo como um dos 5 Bosses exclusivos:
        /// 100x a vida de um inimigo normal (escalada por onda/fase/dificuldade), 25% da velocidade,
        /// sprite quadrado do personagem, aura elemental ao redor e derrota imediata na base.
        /// </summary>
        public void InicializarComoBoss(IReadOnlyList<Vector3> pontosCaminho, TipoBoss tipoBoss,
            int bonusVida, float bonusVelocidade, Elemento? elemento = null, float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = tipoBoss;
            _ehCriaturaForte = false;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _modificador1 = ModificadorInimigo.Nenhum;
            _modificador2 = ModificadorInimigo.Nenhum;

            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);

            float multTotal = Mathf.Max(0.1f, multiplicadorVidaFase) * SelecaoDeMapa.MultiplicadorVidaDificuldade;
            int vidaBaseNormal = Mathf.Max(1, Mathf.RoundToInt((vidaMaxima + bonusVida) * multTotal));
            _vidaMaximaEfetiva = Mathf.Max(1, vidaBaseNormal * MultiplicadorVidaBoss);
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeNormalSemEscalaBoss = Mathf.Max(0.1f, velocidade + bonusVelocidade);
            _velocidadeBaseEfetiva = _velocidadeNormalSemEscalaBoss * FatorVelocidadeBoss;
            _recompensaOuroEfetiva = 300;
            _danoNaBaseEfetivo = 10;
            _acumuladorCura = 0f;

            _indicePontoAtual = 1;
            _distanciaPercorrida = 0f;
            _encerrado = false;
            _jogoAtivo = true;

            _tempoProximaHabilidadeBoss = tipoBoss == TipoBoss.KilluaZoldyck ? IntervaloStunKillua : IntervaloHabilidadeBoss;
            _qte75Disparado = false;
            _qte50Disparado = false;
            _qte25Disparado = false;
            _qte35Disparado = false;
            _etapaQteAtual = 0;
            _armadura75Disparada = false;
            _armadura50Disparada = false;
            _armadura25Disparada = false;
            _distorcao75Disparada = false;
            _distorcao50Disparada = false;
            _distorcao25Disparada = false;
            _escudoMaximo = 0;
            _escudoAtual = 0;
            _acumuladorCuraEscudo = 0f;
            _sephirothFormaLuz = true;
            _ultimoTempoDano = Time.time;
            _sephirothProximaCuraLuz = Time.time + 5.0f;
            _carregandoAtaqueMortal = false;
            _tempoProximoPulsoEnergia = 0f;
            _atordoadoAte = 0f;

            if (_pontosCaminho != null && _pontosCaminho.Count > 0)
                transform.position = _pontosCaminho[0];

            AplicarVisualBoss(tipoBoss);
            ConfigurarElemento(elemento ?? tipoBoss.ObterElementoInicial());
            AtualizarAuraElementalBoss();
            AtualizarBarraDeVida();
            AtualizarBarraDeEscudo();
            CentralDeAvisos.AvisarInimigoSpawnado(this);

            string infoElem = _temElemento ? $" | Elemento: {_elemento.ObterNome()}" : string.Empty;
            CentralDeAvisos.PublicarLog($"[CHEFE] {tipoBoss.ObterNome()} apareceu! (Vida: {_vidaMaximaEfetiva}{infoElem})");
        }

        public void CurarPorcentagem(float fracaoVidaMaxima)
        {
            if (_encerrado || _vidaAtual <= 0 || fracaoVidaMaxima <= 0f)
                return;

            int cura = Mathf.Max(1, Mathf.RoundToInt(_vidaMaximaEfetiva * fracaoVidaMaxima));
            _vidaAtual = Mathf.Min(_vidaMaximaEfetiva, _vidaAtual + cura);
            AtualizarBarraDeVida();
            CriarEfeitoOndaVisual(transform.position, 1.35f, new Color(0.24f, 0.94f, 0.50f, 0.85f), 0.32f);
        }

        public void CurarValorFixo(int quantidade)
        {
            if (_encerrado || _vidaAtual <= 0 || quantidade <= 0)
                return;

            _vidaAtual = Mathf.Min(_vidaMaximaEfetiva, _vidaAtual + quantidade);
            AtualizarBarraDeVida();
        }

        private void ConfigurarBaseComModificadores(IReadOnlyList<Vector3> pontosCaminho, int bonusVida, float bonusVelocidade,
            bool sortearModificadores, float chanceModificador1 = ChanceModificadorPorRolagem,
            bool forcarElite = false, float chanceModificadorElite = 0f, float multiplicadorVidaFase = 1f)
        {
            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);

            if (forcarElite)
            {
                _modificador1 = ModificadorInimigo.Elite;
                _modificador2 = (chanceModificadorElite > 0f && Random.value < chanceModificadorElite)
                    ? (ModificadorInimigo)Random.Range(1, 6)
                    : ModificadorInimigo.Nenhum;
            }
            else if (sortearModificadores && chanceModificador1 > 0f)
            {
                SortearModificadores(out _modificador1, out _modificador2, chanceModificador1);
            }
            else
            {
                _modificador1 = ModificadorInimigo.Nenhum;
                _modificador2 = ModificadorInimigo.Nenhum;
            }

            float multTotal = Mathf.Max(0.1f, multiplicadorVidaFase) * SelecaoDeMapa.MultiplicadorVidaDificuldade;
            int vidaBase = Mathf.Max(1, Mathf.RoundToInt((vidaMaxima + bonusVida) * multTotal));
            int stacksElite = ContarModificador(ModificadorInimigo.Elite);
            float multVelocidadeElite = 1f;

            if (stacksElite == 1)
            {
                _vidaMaximaEfetiva = Mathf.Max(1, vidaBase * 2);
                multVelocidadeElite = 0.70f; // ~30% mais lento
            }
            else if (stacksElite >= 2)
            {
                _vidaMaximaEfetiva = Mathf.Max(1, vidaBase * 4);
                multVelocidadeElite = 0.50f; // ~50% mais lento
            }
            else
            {
                _vidaMaximaEfetiva = vidaBase;
            }

            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade) * multVelocidadeElite;
            _acumuladorCura = 0f;
            _encerrado = false;
            _jogoAtivo = true;
        }

        private void PublicarLogModificadorSeEspecial()
        {
            if (_modificador1 == ModificadorInimigo.Nenhum)
                return;

            string descricaoMods = _modificador2 != ModificadorInimigo.Nenhum
                ? $"{_modificador1.ObterNome()} + {_modificador2.ObterNome()}"
                : _modificador1.ObterNome();
            CentralDeAvisos.PublicarLog($"[Especial] Inimigo {descricaoMods} entrou na onda!");
        }

        private void AplicarVisualModificadores()
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();

            bool semMods = _modificador1 == ModificadorInimigo.Nenhum && _modificador2 == ModificadorInimigo.Nenhum;
            bool doisMods = _modificador1 != ModificadorInimigo.Nenhum && _modificador2 != ModificadorInimigo.Nenhum;
            bool doisIguais = doisMods && _modificador1 == _modificador2;

            float escala = doisIguais ? tamanhoVisual * EscalaModificadorDuplicado : tamanhoVisual;
            transform.localScale = new Vector3(escala, escala, 1f);

            if (semMods)
            {
                _renderer.sprite = FabricaSprites.Circulo;
                _renderer.color = ModificadorInimigoExtensoes.CorNormal;
            }
            else if (!doisMods || doisIguais)
            {
                _renderer.sprite = FabricaSprites.Circulo;
                _renderer.color = _modificador1.ObterCor();
            }
            else
            {
                _renderer.sprite = FabricaSprites.ObterCirculoBicolor(_modificador1.ObterCor(), _modificador2.ObterCor());
                _renderer.color = Color.white;
            }
        }

        private void AplicarVisualBoss(TipoBoss tipoBoss)
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();

            transform.localScale = new Vector3(EscalaBoss, EscalaBoss, 1f);

            // Carrega o sprite quadrado do personagem Boss a partir do prefab correspondente
            Sprite spriteBoss = null;
            string nomePrefab = tipoBoss.ObterNomePrefab();
            if (!string.IsNullOrEmpty(nomePrefab))
            {
                var prefabBoss = Resources.Load<Torre>($"Prefabs/{nomePrefab}");
                if (prefabBoss != null)
                    spriteBoss = prefabBoss.SpriteVisual;
            }

            _renderer.sprite = spriteBoss != null ? spriteBoss : FabricaSprites.Quadrado;
            _renderer.color = spriteBoss != null ? Color.white : tipoBoss.ObterCorTema();
            _renderer.sortingOrder = 12;

            // AURA elemental quadrada ao redor do sprite do Boss (brilho externo + moldura vibrante)
            var auraExtObj = new GameObject("AuraElementalBossExterna");
            auraExtObj.transform.SetParent(transform, false);
            auraExtObj.transform.localPosition = Vector3.zero;
            auraExtObj.transform.localScale = new Vector3(1.42f, 1.42f, 1f);
            _auraBossExternaSr = auraExtObj.AddComponent<SpriteRenderer>();
            _auraBossExternaSr.sprite = FabricaSprites.BordaAuraQuadrada;
            _auraBossExternaSr.sortingOrder = 10;

            var auraIntObj = new GameObject("AuraElementalBossInterna");
            auraIntObj.transform.SetParent(transform, false);
            auraIntObj.transform.localPosition = Vector3.zero;
            auraIntObj.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
            _auraBossInternaSr = auraIntObj.AddComponent<SpriteRenderer>();
            _auraBossInternaSr.sprite = FabricaSprites.BordaAuraQuadrada;
            _auraBossInternaSr.sortingOrder = 11;

            // Indicador visual de stun (oculto inicialmente)
            _indicadorStunBoss = new GameObject("IndicadorStunBoss");
            _indicadorStunBoss.transform.SetParent(transform, false);
            _indicadorStunBoss.transform.localPosition = Vector3.zero;
            _indicadorStunBoss.transform.localScale = new Vector3(0.76f, 0.76f, 1f);
            var stunSr = _indicadorStunBoss.AddComponent<SpriteRenderer>();
            stunSr.sprite = FabricaSprites.AnelAlcance;
            stunSr.color = new Color(1.0f, 0.78f, 0.16f, 0.95f);
            stunSr.sortingOrder = 17;
            _indicadorStunBoss.SetActive(false);

            CriarBarraDeEscudoSeNecessario();
            CriarRotuloTextoBoss(tipoBoss == TipoBoss.Sephiroth ? "Sephiroth [LUZ]" : tipoBoss.ObterNome());
        }

        private void AtualizarAuraElementalBoss()
        {
            if (!EhBoss) return;

            Color corEl = _elemento.ObterCor();
            if (_elemento == Elemento.Escuridao)
                corEl = new Color(0.62f, 0.22f, 1.00f, 1f); // Roxo vibrante para destacar no fundo escuro
            else if (_elemento == Elemento.Luz)
                corEl = new Color(1.00f, 0.96f, 0.62f, 1f); // Dourado luminoso

            if (_auraBossExternaSr != null)
                _auraBossExternaSr.color = new Color(corEl.r, corEl.g, corEl.b, 0.68f);
            if (_auraBossInternaSr != null)
                _auraBossInternaSr.color = new Color(corEl.r, corEl.g, corEl.b, 0.98f);
        }

        private void CriarRotuloTextoBoss(string textoBoss)
        {
            var canvasObj = new GameObject("RotuloBoss");
            canvasObj.transform.SetParent(transform, false);
            canvasObj.transform.localPosition = new Vector3(0f, 0.92f, 0f);

            float fatorCompensacao = 0.012f / Mathf.Max(0.1f, EscalaBoss);
            canvasObj.transform.localScale = new Vector3(fatorCompensacao, fatorCompensacao, 1f);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 25;

            var rectCanvas = canvasObj.GetComponent<RectTransform>();
            rectCanvas.sizeDelta = new Vector2(360f, 54f);

            var textoObj = new GameObject("TextoTipoBoss");
            textoObj.transform.SetParent(canvasObj.transform, false);
            var rectTexto = textoObj.AddComponent<RectTransform>();
            rectTexto.anchorMin = Vector2.zero;
            rectTexto.anchorMax = Vector2.one;
            rectTexto.offsetMin = Vector2.zero;
            rectTexto.offsetMax = Vector2.zero;

            var txt = textoObj.AddComponent<Text>();
            Font fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fonte == null)
                fonte = Font.CreateDynamicFontFromOSFont("Arial", 32);
            txt.font = fonte;
            txt.text = textoBoss;
            txt.fontSize = 32;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = textoObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            _textoRotuloBoss = txt;
        }

        private void ConfigurarElemento(Elemento? elemento)
        {
            _temElemento = elemento.HasValue;
            _elemento = elemento ?? Elemento.Neutro;
            AtualizarVisualSimboloElemento();
            AtualizarAuraElementalBoss();
        }

        private void AtualizarVisualSimboloElemento()
        {
            // Nos Bosses, a Aura Elemental ao redor do quadrado já identifica o elemento sem cobrir o sprite
            if (!_temElemento || EhBoss)
            {
                if (_rendererSimboloElemento != null)
                    _rendererSimboloElemento.gameObject.SetActive(false);
                return;
            }

            if (_rendererSimboloElemento == null)
            {
                Transform existente = transform.Find("SimboloElemento");
                GameObject obj = existente != null ? existente.gameObject : new GameObject("SimboloElemento");
                obj.transform.SetParent(transform, false);
                obj.transform.localPosition = Vector3.zero;
                obj.transform.localScale = new Vector3(0.62f, 0.62f, 1f);

                _rendererSimboloElemento = obj.GetComponent<SpriteRenderer>();
                if (_rendererSimboloElemento == null)
                    _rendererSimboloElemento = obj.AddComponent<SpriteRenderer>();
                _rendererSimboloElemento.sortingOrder = 14;
            }

            _rendererSimboloElemento.sprite = FabricaSprites.ObterSimboloElemento(_elemento);
            _rendererSimboloElemento.color = Color.white;
            _rendererSimboloElemento.gameObject.SetActive(true);
        }

        private void CriarAuraInimigoReverso()
        {
            var auraObj = new GameObject("AuraCuraBoss");
            auraObj.transform.SetParent(transform, false);
            auraObj.transform.localPosition = Vector3.zero;
            auraObj.transform.localScale = new Vector3(0.64f, 0.64f, 1f);
            var sr = auraObj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.AnelAlcance;
            sr.color = new Color(0.24f, 0.96f, 0.66f, 0.72f);
            sr.sortingOrder = 9;
        }

        private void Update()
        {
            if (_encerrado || !_jogoAtivo || _pontosCaminho == null)
                return;

            // Boss: pulso da aura elemental, tratamento de stun, carregamento de QTE e passivas contínuas
            if (EhBoss)
            {
                if (_auraBossExternaSr != null)
                {
                    float pulsoAura = 1.38f + Mathf.Sin(Time.unscaledTime * 4.2f) * 0.08f;
                    _auraBossExternaSr.transform.localScale = new Vector3(pulsoAura, pulsoAura, 1f);
                }

                bool atordoado = Time.time < _atordoadoAte;
                if (_indicadorStunBoss != null && _indicadorStunBoss.activeSelf != atordoado)
                    _indicadorStunBoss.SetActive(atordoado);

                if (atordoado)
                    return;

                if (_carregandoAtaqueMortal)
                {
                    AtualizarPulsosCarregamentoBoss();
                    return;
                }

                // Toshiro — Armadura de Gelo: enquanto o escudo está ativo, cura 3% da vida máxima por segundo
                if (_tipoBoss == TipoBoss.ToshiroHitsugaya && _escudoAtual > 0 && _vidaAtual < _vidaMaximaEfetiva)
                {
                    _acumuladorCuraEscudo += _vidaMaximaEfetiva * 0.03f * Time.deltaTime;
                    if (_acumuladorCuraEscudo >= 1f)
                    {
                        int cura = Mathf.FloorToInt(_acumuladorCuraEscudo);
                        _acumuladorCuraEscudo -= cura;
                        _vidaAtual = Mathf.Min(_vidaMaximaEfetiva, _vidaAtual + cura);
                        AtualizarBarraDeVida();
                    }
                }

                // Sephiroth — Forma Luz: cura 8% da vida se não sofrer dano contínuo (2.5s sem dano)
                if (_tipoBoss == TipoBoss.Sephiroth && _sephirothFormaLuz
                    && _vidaAtual < _vidaMaximaEfetiva
                    && Time.time - _ultimoTempoDano >= 2.5f
                    && Time.time >= _sephirothProximaCuraLuz)
                {
                    _sephirothProximaCuraLuz = Time.time + 5.0f;
                    CurarPorcentagem(0.08f);
                    CentralDeAvisos.PublicarLog("[Sephiroth - Luz] Sem dano contínuo! Curou 8% da vida máxima!");
                }

                AtualizarHabilidadesBossPeriodicas();
            }

            // Healer: cura 10% (1 stack) ou 20% (2 stacks) da vida máxima por segundo
            int stacksHealer = ContarModificador(ModificadorInimigo.Healer);
            if (stacksHealer > 0)
            {
                if (_vidaAtual < _vidaMaximaEfetiva)
                {
                    float taxaPorSegundo = stacksHealer * 0.10f;
                    _acumuladorCura += _vidaMaximaEfetiva * taxaPorSegundo * Time.deltaTime;
                    if (_acumuladorCura >= 1f)
                    {
                        int cura = Mathf.FloorToInt(_acumuladorCura);
                        _acumuladorCura -= cura;
                        _vidaAtual = Mathf.Min(_vidaMaximaEfetiva, _vidaAtual + cura);
                        AtualizarBarraDeVida();
                    }
                }
                else
                {
                    _acumuladorCura = 0f;
                }
            }

            // Velocidade atual (inclui Fúria Vulcânica do Akainu: 15% até 30% conforme perde vida)
            float velocidadeAtual = _velocidadeBaseEfetiva;
            if (_tipoBoss == TipoBoss.Akainu && _vidaMaximaEfetiva > 0)
            {
                float fracaoVida = Mathf.Clamp01((float)_vidaAtual / _vidaMaximaEfetiva);
                velocidadeAtual = _velocidadeNormalSemEscalaBoss * Mathf.Lerp(0.15f, 0.30f, 1f - fracaoVida);
            }

            if (Time.time < _lentidaoAte)
                velocidadeAtual *= _fatorLentidao;
            int stacksDecelerador = ContarModificador(ModificadorInimigo.Decelerador);
            if (stacksDecelerador > 0)
            {
                float progresso = _comprimentoTotalCaminho > 0.001f
                    ? Mathf.Clamp01(_distanciaPercorrida / _comprimentoTotalCaminho)
                    : 1f;
                float multDecelerador = Mathf.Lerp(1f + stacksDecelerador, stacksDecelerador, progresso);
                velocidadeAtual *= multDecelerador;
            }

            // Movimento no caminho (normal ou reverso)
            if (_direcaoReversa)
            {
                AtualizarMovimentoReverso(velocidadeAtual);
                return;
            }

            if (_indicePontoAtual >= _pontosCaminho.Count)
                return;

            Vector3 destino = _pontosCaminho[_indicePontoAtual];
            float passo = velocidadeAtual * Time.deltaTime;
            Vector3 novaPosicao = Vector3.MoveTowards(transform.position, destino, passo);

            _distanciaPercorrida += Vector3.Distance(transform.position, novaPosicao);
            transform.position = novaPosicao;

            if (Vector3.SqrMagnitude(transform.position - destino) <= 0.0004f)
            {
                _indicePontoAtual++;
                if (_indicePontoAtual >= _pontosCaminho.Count)
                {
                    ChegarNaBase();
                }
            }
        }

        private void AtualizarMovimentoReverso(float velocidadeAtual)
        {
            if (_bossAlvoCura != null && _bossAlvoCura.EstaVivo)
            {
                if (Vector2.Distance(transform.position, _bossAlvoCura.transform.position) <= 1.0f)
                {
                    _encerrado = true;
                    _bossAlvoCura.CurarPorcentagem(PorcentagemCuraInimigoReverso);
                    CentralDeAvisos.AvisarInimigoRemovidoSemDano(this,
                        "[Boss Invocador] Inimigo da base alcançou o Boss e curou 5% da vida!");
                    Destroy(gameObject);
                    return;
                }
            }

            if (_indicePontoAtual < 0 || _indicePontoAtual >= _pontosCaminho.Count)
            {
                SairDoMapaSemDano();
                return;
            }

            Vector3 destino = _pontosCaminho[_indicePontoAtual];
            float passo = velocidadeAtual * Time.deltaTime;
            Vector3 novaPosicao = Vector3.MoveTowards(transform.position, destino, passo);

            _distanciaPercorrida += Vector3.Distance(transform.position, novaPosicao);
            transform.position = novaPosicao;

            if (Vector3.SqrMagnitude(transform.position - destino) <= 0.0004f ||
                (_indicePontoAtual == 0 && Vector2.Distance(transform.position, _pontosCaminho[0]) <= 0.15f))
            {
                _indicePontoAtual--;
                if (_indicePontoAtual < 0)
                {
                    SairDoMapaSemDano();
                }
            }
        }

        private void AtualizarHabilidadesBossPeriodicas()
        {
            _tempoProximaHabilidadeBoss -= Time.deltaTime;
            if (_tempoProximaHabilidadeBoss > 0f)
                return;

            switch (_tipoBoss)
            {
                case TipoBoss.SuguruGeto:
                    _tempoProximaHabilidadeBoss = IntervaloHabilidadeBoss;
                    // Mecânica de Summoner (a cada 15s): 3 à frente + 2 saindo da base (curam 5% se alcançarem)
                    CriarEfeitoOndaVisual(transform.position, 2.3f, new Color(0.62f, 0.22f, 1.0f, 0.88f), 0.44f);
                    CentralDeAvisos.AvisarInvocacaoBoss(this, quantidadeFrente: 3, quantidadeBase: 2);
                    break;

                case TipoBoss.KilluaZoldyck:
                    _tempoProximaHabilidadeBoss = IntervaloStunKillua;
                    // A cada 5s, atordoa o personagem mais próximo dele por 2s
                    ExecutarStunMaisProximoKillua();
                    break;

                case TipoBoss.Akainu:
                    _tempoProximaHabilidadeBoss = IntervaloHabilidadeBoss;
                    // Erupção Periódica (a cada 15s): 3 poças de lava em torres próximas (-40% cadência por 5s)
                    ExecutarErupcaoPeriodicaAkainu();
                    break;

                case TipoBoss.ToshiroHitsugaya:
                    _tempoProximaHabilidadeBoss = IntervaloHabilidadeBoss;
                    // Nevasca (a cada 15s): reduz cadência em área média + congela (4s) a torre de maior dano
                    ExecutarNevascaToshiro();
                    break;

                case TipoBoss.Sephiroth:
                    _tempoProximaHabilidadeBoss = IntervaloHabilidadeBoss;
                    // Alternância de Forma Luz ↔ Trevas (a cada 15s)
                    AlternarFormaSephiroth();
                    break;
            }
        }

        private void ExecutarStunMaisProximoKillua()
        {
            var maisProximas = ObterTorresMaisProximas(1);
            if (maisProximas.Count == 0) return;

            Torre alvo = maisProximas[0];
            CriarEfeitoRaioVisual(transform.position, alvo.transform.position, new Color(0.42f, 0.90f, 1.0f, 1f), 0.16f);
            CentralDeAvisos.AvisarRaioAtordoarTorre(this, alvo, DuracaoStunKillua);
        }

        private void ExecutarErupcaoPeriodicaAkainu()
        {
            var proximas = ObterTorresMaisProximas(3);
            CriarEfeitoOndaVisual(transform.position, 3.0f, new Color(1.0f, 0.34f, 0.12f, 0.88f), 0.45f);

            if (proximas.Count == 0) return;

            for (int i = 0; i < proximas.Count; i++)
            {
                Torre alvo = proximas[i];
                CriarPocaDeLavaVisual(alvo.transform.position, 5.0f);
                CentralDeAvisos.AvisarTorreLentidaoCadencia(alvo, 0.40f, 5.0f);
            }

            CentralDeAvisos.PublicarLog($"[Akainu] Erupção! {proximas.Count} poça(s) de lava reduziram a cadência das torres em -40% por 5s!");
        }

        private void ExecutarNevascaToshiro()
        {
            CriarEfeitoOndaVisual(transform.position, RaioNevascaToshiro, new Color(0.56f, 0.94f, 1.0f, 0.90f), 0.55f);

            var torres = Torre.TorresAtivas;
            Torre maiorDano = null;
            int afetadas = 0;

            for (int i = 0; i < torres.Count; i++)
            {
                Torre t = torres[i];
                if (t == null) continue;

                if (maiorDano == null || t.DanoPorTiro > maiorDano.DanoPorTiro)
                    maiorDano = t;

                if (Vector2.Distance(transform.position, t.transform.position) <= RaioNevascaToshiro)
                {
                    CentralDeAvisos.AvisarTorreLentidaoCadencia(t, 0.35f, 5.0f);
                    afetadas++;
                }
            }

            if (maiorDano != null)
            {
                CriarEfeitoRaioVisual(transform.position, maiorDano.transform.position, new Color(0.62f, 0.96f, 1.0f, 1f), 0.20f);
                CentralDeAvisos.AvisarRaioAtordoarTorre(this, maiorDano, 4.0f);
                CentralDeAvisos.PublicarLog($"[Toshiro] Nevasca! {afetadas} torre(s) desaceleradas e {maiorDano.NomePersonagem} (maior dano) congelada por 4s!");
            }
        }

        private void AlternarFormaSephiroth()
        {
            _sephirothFormaLuz = !_sephirothFormaLuz;

            if (_sephirothFormaLuz)
            {
                ConfigurarElemento(Elemento.Luz);
                if (_textoRotuloBoss != null)
                    _textoRotuloBoss.text = "Sephiroth [LUZ]";

                // Forma Luz: limpa lentidão atual + dispara feixes de luz que cegam/atordoam 2 torres aleatórias por 4s
                _lentidaoAte = 0f;
                _fatorLentidao = 1f;
                CriarEfeitoOndaVisual(transform.position, 3.2f, new Color(1.0f, 0.96f, 0.62f, 0.92f), 0.45f);

                var alvos = SortearTorresAleatorias(2);
                for (int i = 0; i < alvos.Count; i++)
                {
                    CriarEfeitoRaioVisual(transform.position, alvos[i].transform.position, new Color(1.0f, 0.96f, 0.65f, 1f), 0.18f);
                    CentralDeAvisos.AvisarRaioAtordoarTorre(this, alvos[i], 4.0f);
                }

                CentralDeAvisos.PublicarLog("[Sephiroth] FORMA LUZ ativada! Imune a lentidão, cura 8% sem dano contínuo e cegou 2 torres por 4s!");
            }
            else
            {
                ConfigurarElemento(Elemento.Escuridao);
                if (_textoRotuloBoss != null)
                    _textoRotuloBoss.text = "Sephiroth [TREVAS]";

                CriarEfeitoOndaVisual(transform.position, 3.2f, new Color(0.56f, 0.16f, 0.96f, 0.92f), 0.45f);

                // Forma Trevas / Vazio: abre 2 portais perto do começo do caminho invocando inimigos com 1 ou 2 modificadores garantidos
                Vector3 inicioCaminho = (_pontosCaminho != null && _pontosCaminho.Count > 0) ? _pontosCaminho[0] : transform.position;
                Vector3 dirInicio = (_pontosCaminho != null && _pontosCaminho.Count > 1)
                    ? (_pontosCaminho[1] - inicioCaminho).normalized
                    : Vector3.right;
                Vector3 perp = new Vector3(-dirInicio.y, dirInicio.x, 0f);

                Vector3 portal1 = inicioCaminho + dirInicio * 1.0f + perp * 0.55f;
                Vector3 portal2 = inicioCaminho + dirInicio * 1.8f - perp * 0.55f;
                CriarEfeitoOndaVisual(portal1, 1.8f, new Color(0.64f, 0.18f, 1.0f, 0.95f), 0.70f);
                CriarEfeitoOndaVisual(portal2, 1.8f, new Color(0.64f, 0.18f, 1.0f, 0.95f), 0.70f);

                CentralDeAvisos.AvisarInimigosEspeciaisBoss(this, portal1, 2, ModificadorInimigo.Nenhum, garantirModificadoresAleatorios: true);
                CentralDeAvisos.AvisarInimigosEspeciaisBoss(this, portal2, 2, ModificadorInimigo.Nenhum, garantirModificadoresAleatorios: true);
                CentralDeAvisos.PublicarLog("[Sephiroth] FORMA TREVAS ativada! 2 portais do vazio invocaram inimigos com modificadores garantidos!");
            }
        }

        private void AtualizarPulsosCarregamentoBoss()
        {
            _tempoProximoPulsoEnergia -= Time.unscaledDeltaTime;
            if (_tempoProximoPulsoEnergia <= 0f)
            {
                _tempoProximoPulsoEnergia = 0.72f;
                Color corPulso = _tipoBoss.ObterCorTema();
                CriarEfeitoOndaVisual(transform.position, 3.3f, corPulso, 0.55f, usarTempoNaoEscalado: true);
            }
        }

        /// <summary>
        /// Reduz a velocidade por um tempo (fator 0 = parado). Usado pelos poderes dos personagens.
        /// </summary>
        public void AplicarLentidao(float fator, float duracao)
        {
            if (_encerrado || duracao <= 0f)
                return;

            // Sephiroth na Forma Luz é imune a lentidão
            if (_tipoBoss == TipoBoss.Sephiroth && _sephirothFormaLuz)
                return;

            fator = Mathf.Clamp01(fator);
            if (Time.time >= _lentidaoAte || fator < _fatorLentidao)
                _fatorLentidao = fator;
            _lentidaoAte = Mathf.Max(_lentidaoAte, Time.time + duracao);
        }

        public void ReceberDano(int dano)
        {
            ReceberDanoInterno(dano, temElementoAtaque: false, Elemento.Neutro, false, Elemento.Neutro);
        }

        public void ReceberDano(int dano, Elemento elementoAtaque)
        {
            ReceberDanoInterno(dano, temElementoAtaque: true, elementoAtaque, false, Elemento.Neutro);
        }

        public void ReceberDano(int dano, Elemento elementoAtaque, bool temElementoSecundario, Elemento elementoSecundario)
        {
            ReceberDanoInterno(dano, temElementoAtaque: true, elementoAtaque, temElementoSecundario, elementoSecundario);
        }

        private void ReceberDanoInterno(int dano, bool temElementoAtaque, Elemento elementoAtaque,
            bool temElementoSecundario, Elemento elementoSecundario)
        {
            if (_encerrado || dano <= 0 || InvulneravelPorQte)
                return;

            _ultimoTempoDano = Time.time;

            int danoFinal = dano;
            if (temElementoAtaque && _temElemento)
            {
                float multiplicador = ElementoExtensions.ObterMultiplicadorDano(
                    elementoAtaque, temElementoSecundario, elementoSecundario, _elemento);
                if (!Mathf.Approximately(multiplicador, 1.0f))
                {
                    danoFinal = (int)System.Math.Round(dano * (double)multiplicador,
                        System.MidpointRounding.AwayFromZero);
                    danoFinal = multiplicador > 1.0f
                        ? Mathf.Max(dano + 1, danoFinal)
                        : Mathf.Max(1, danoFinal);
                }
            }

            // Absorção por Armadura de Gelo (Toshiro Hitsugaya)
            if (_escudoAtual > 0)
            {
                int absorvido = Mathf.Min(_escudoAtual, danoFinal);
                _escudoAtual -= absorvido;
                danoFinal -= absorvido;
                AtualizarBarraDeEscudo();

                if (_escudoAtual <= 0)
                {
                    CriarEfeitoOndaVisual(transform.position, 2.2f, new Color(0.68f, 0.96f, 1.0f, 0.92f), 0.35f);
                    CentralDeAvisos.PublicarLog("[Toshiro] Armadura de Gelo quebrada! Regeneração interrompida!");
                }
            }

            if (danoFinal > 0)
                _vidaAtual = Mathf.Max(0, _vidaAtual - danoFinal);

            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoRecebeuDano(this, danoFinal, _vidaAtual);

            if (_vidaAtual <= 0)
            {
                Morrer();
                return;
            }

            if (EhBoss)
                VerificarLimiaresDeVidaBoss();
        }

        private void VerificarLimiaresDeVidaBoss()
        {
            if (_vidaMaximaEfetiva <= 0 || _carregandoAtaqueMortal)
                return;

            float fracao = (float)_vidaAtual / _vidaMaximaEfetiva;

            switch (_tipoBoss)
            {
                case TipoBoss.SuguruGeto:
                    if (!_qte75Disparado && fracao <= 0.75f)
                    {
                        _qte75Disparado = true;
                        IniciarQteBoss(1, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.OrbesVerdes,
                            Titulo = "SUGURU GETO — MALDIÇÕES!",
                            Subtitulo = "CLIQUE NAS 5 BOLINHAS VERDES EM 8 SEGUNDOS!",
                            CorTema = new Color(0.22f, 0.96f, 0.48f, 1f),
                            QuantidadeAlvo = 5,
                            DuracaoSegundos = 8.0f
                        });
                    }
                    else if (!_qte50Disparado && fracao <= 0.50f)
                    {
                        _qte50Disparado = true;
                        IniciarQteBoss(2, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.OrbesVerdes,
                            Titulo = "SUGURU GETO — ENXAME AMALDIÇOADO!",
                            Subtitulo = "CLIQUE NAS 7 BOLINHAS VERDES EM 8 SEGUNDOS!",
                            CorTema = new Color(0.22f, 0.96f, 0.48f, 1f),
                            QuantidadeAlvo = 7,
                            DuracaoSegundos = 8.0f
                        });
                    }
                    else if (!_qte25Disparado && fracao <= 0.25f)
                    {
                        _qte25Disparado = true;
                        IniciarQteBoss(3, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.OrbesVerdes,
                            Titulo = "SUGURU GETO — UZUMAKI!",
                            Subtitulo = "CLIQUE NAS 10 BOLINHAS VERDES EM 8s OU 2 PERSONAGENS SERÃO DESTRUÍDOS!",
                            CorTema = new Color(0.76f, 0.34f, 1.0f, 1f),
                            QuantidadeAlvo = 10,
                            DuracaoSegundos = 8.0f,
                            DestaqueGrande = "UZUMAKI"
                        });
                    }
                    break;

                case TipoBoss.KilluaZoldyck:
                    if (!_qte75Disparado && fracao <= 0.75f)
                    {
                        _qte75Disparado = true;
                        IniciarQteBoss(1, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.Setas,
                            Titulo = "KILLUA ZOLDYCK — VELOCIDADE DIVINA!",
                            Subtitulo = "APERTE AS 10 SETAS EM 8s PARA EVITAR O TELEPORTE!",
                            CorTema = new Color(0.40f, 0.90f, 1.0f, 1f),
                            Setas = GerarSequenciaSetasAleatorias(10),
                            QuantidadeAlvo = 10,
                            DuracaoSegundos = 8.0f
                        });
                    }
                    else if (!_qte50Disparado && fracao <= 0.50f)
                    {
                        _qte50Disparado = true;
                        IniciarQteBoss(2, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.Setas,
                            Titulo = "KILLUA ZOLDYCK — KANMURU!",
                            Subtitulo = "APERTE AS 15 SETAS EM 8s PARA EVITAR O TELEPORTE!",
                            CorTema = new Color(0.40f, 0.90f, 1.0f, 1f),
                            Setas = GerarSequenciaSetasAleatorias(15),
                            QuantidadeAlvo = 15,
                            DuracaoSegundos = 8.0f
                        });
                    }
                    else if (!_qte25Disparado && fracao <= 0.25f)
                    {
                        _qte25Disparado = true;
                        IniciarQteBoss(3, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.Setas,
                            Titulo = "KILLUA ZOLDYCK — NARUKAMI LETAL!",
                            Subtitulo = "APERTE 20 SETAS EM 15s OU OS 2 PERSONAGENS MAIS PRÓXIMOS SERÃO DESTRUÍDOS!",
                            CorTema = new Color(1.0f, 0.86f, 0.22f, 1f),
                            Setas = GerarSequenciaSetasAleatorias(20),
                            QuantidadeAlvo = 20,
                            DuracaoSegundos = 15.0f
                        });
                    }
                    break;

                case TipoBoss.Akainu:
                    if (!_qte75Disparado && fracao <= 0.75f)
                    {
                        _qte75Disparado = true;
                        IniciarQteBoss(1, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.BarraEspaco,
                            Titulo = "AKAINU — METEORO / CHUVA DE MAGMA!",
                            Subtitulo = "APERTE [ESPAÇO] 10 VEZES EM ATÉ 10s PARA CONTER O METEORO!",
                            CorTema = new Color(1.0f, 0.36f, 0.14f, 1f),
                            QuantidadeAlvo = 10,
                            DuracaoSegundos = 10.0f
                        });
                    }
                    else if (!_qte50Disparado && fracao <= 0.50f)
                    {
                        _qte50Disparado = true;
                        IniciarQteBoss(2, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.BarraEspaco,
                            Titulo = "AKAINU — METEORO / CHUVA DE MAGMA!",
                            Subtitulo = "APERTE [ESPAÇO] 15 VEZES EM ATÉ 10s PARA CONTER O METEORO!",
                            CorTema = new Color(1.0f, 0.32f, 0.12f, 1f),
                            QuantidadeAlvo = 15,
                            DuracaoSegundos = 10.0f
                        });
                    }
                    else if (!_qte25Disparado && fracao <= 0.25f)
                    {
                        _qte25Disparado = true;
                        IniciarQteBoss(3, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.BarraEspaco,
                            Titulo = "AKAINU — RYUSEI KAZAN FINAL!",
                            Subtitulo = "APERTE [ESPAÇO] 30 VEZES EM 10s OU 2 TORRES SERÃO DESTRUÍDAS!",
                            CorTema = new Color(1.0f, 0.22f, 0.10f, 1f),
                            QuantidadeAlvo = 30,
                            DuracaoSegundos = 10.0f
                        });
                    }
                    break;

                case TipoBoss.ToshiroHitsugaya:
                    // Armadura de Gelo a cada 25% de vida perdida (escudo = 10% da vida máxima)
                    if (!_armadura75Disparada && fracao <= 0.75f)
                    {
                        _armadura75Disparada = true;
                        AtivarArmaduraDeGelo();
                    }
                    if (!_armadura50Disparada && fracao <= 0.50f)
                    {
                        _armadura50Disparada = true;
                        AtivarArmaduraDeGelo();
                    }
                    if (!_armadura25Disparada && fracao <= 0.25f)
                    {
                        _armadura25Disparada = true;
                        AtivarArmaduraDeGelo();
                    }

                    // QTE Zero Absoluto em 75%, 50% e 25%
                    if (!_qte75Disparado && fracao <= 0.75f)
                    {
                        _qte75Disparado = true;
                        IniciarQteBoss(1, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.CristaisGelo,
                            Titulo = "TOSHIRO — ZERO ABSOLUTO!",
                            Subtitulo = "CLIQUE NOS 5 CRISTAIS DE GELO EM 8 SEGUNDOS!",
                            CorTema = new Color(0.54f, 0.94f, 1.0f, 1f),
                            QuantidadeAlvo = 5,
                            DuracaoSegundos = 8.0f,
                            BordaCongelada = true
                        });
                    }
                    else if (!_qte50Disparado && fracao <= 0.50f)
                    {
                        _qte50Disparado = true;
                        IniciarQteBoss(2, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.CristaisGelo,
                            Titulo = "TOSHIRO — CONGELAMENTO DO TEMPO!",
                            Subtitulo = "CLIQUE NOS 8 CRISTAIS DE GELO EM 8 SEGUNDOS!",
                            CorTema = new Color(0.54f, 0.94f, 1.0f, 1f),
                            QuantidadeAlvo = 8,
                            DuracaoSegundos = 8.0f,
                            BordaCongelada = true
                        });
                    }
                    else if (!_qte25Disparado && fracao <= 0.25f)
                    {
                        _qte25Disparado = true;
                        IniciarQteBoss(3, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.CristaisGelo,
                            Titulo = "TOSHIRO — ZERO ABSOLUTO FINAL!",
                            Subtitulo = "CLIQUE NOS 10 CRISTAIS DE GELO EM 8s OU 2 TORRES SERÃO DESTRUÍDAS!",
                            CorTema = new Color(0.45f, 0.90f, 1.0f, 1f),
                            QuantidadeAlvo = 10,
                            DuracaoSegundos = 8.0f,
                            BordaCongelada = true
                        });
                    }
                    break;

                case TipoBoss.Sephiroth:
                    // Distorção do Vazio a cada 25% de vida perdida (troca 2 torres de posição)
                    if (!_distorcao75Disparada && fracao <= 0.75f)
                    {
                        _distorcao75Disparada = true;
                        ExecutarDistorcaoDoVazioSephiroth();
                    }
                    if (!_distorcao50Disparada && fracao <= 0.50f)
                    {
                        _distorcao50Disparada = true;
                        ExecutarDistorcaoDoVazioSephiroth();
                    }
                    if (!_distorcao25Disparada && fracao <= 0.25f)
                    {
                        _distorcao25Disparada = true;
                        ExecutarDistorcaoDoVazioSephiroth();
                    }

                    // QTE Final em 35% de vida — Colapso do Vazio / Supernova (10s, 2 etapas: 4 fendas + 4 letras)
                    if (!_qte35Disparado && fracao <= 0.35f)
                    {
                        _qte35Disparado = true;
                        IniciarQteBoss(1, new DadosQteBoss
                        {
                            Boss = this,
                            Tipo = TipoQteBoss.FendasELetras,
                            Titulo = "SEPHIROTH — SUPERNOVA (ETAPA 1/2)!",
                            Subtitulo = "CLIQUE NAS 4 FENDAS DO VAZIO E DEPOIS DIGITE 4 LETRAS (10s TOTAL)!",
                            CorTema = new Color(0.84f, 0.54f, 1.0f, 1f),
                            QuantidadeAlvo = 4,
                            Letras = GerarSequenciaLetrasAleatorias(4),
                            DuracaoSegundos = 10.0f,
                            EscurecerArena = true
                        });
                    }
                    break;
            }
        }

        private void AtivarArmaduraDeGelo()
        {
            _escudoMaximo = Mathf.Max(1, Mathf.RoundToInt(_vidaMaximaEfetiva * 0.10f));
            _escudoAtual = _escudoMaximo;
            _acumuladorCuraEscudo = 0f;
            AtualizarBarraDeEscudo();
            CriarEfeitoOndaVisual(transform.position, 2.4f, new Color(0.56f, 0.94f, 1.0f, 0.92f), 0.42f);
            CentralDeAvisos.PublicarLog($"[Toshiro] Armadura de Gelo ativada! Escudo de {_escudoMaximo} HP (cura 3%/s enquanto ativo)!");
        }

        private void ExecutarDistorcaoDoVazioSephiroth()
        {
            var alvos = SortearTorresAleatorias(2);
            if (alvos.Count == 0)
                return;

            var nomes = new List<string>(alvos.Count);
            for (int i = 0; i < alvos.Count; i++)
            {
                Torre t = alvos[i];
                nomes.Add(t.NomePersonagem);
                CriarEfeitoRaioVisual(transform.position, t.transform.position, new Color(0.54f, 1.0f, 0.52f, 1f), 0.20f);
                CriarEfeitoOndaVisual(t.transform.position, 1.4f, new Color(0.68f, 0.34f, 1.0f, 0.90f), 0.38f);
                CentralDeAvisos.AvisarTorreCorrompidaCuraBoss(t, this, 5.0f);
            }

            CentralDeAvisos.PublicarLog($"[Sephiroth] Distorção do Vazio! {string.Join(" e ", nomes)} agora curam o Boss a cada ataque por 5s!");
        }

        private void IniciarQteBoss(int etapa, DadosQteBoss dados)
        {
            _etapaQteAtual = etapa;
            _carregandoAtaqueMortal = true;
            _tempoProximoPulsoEnergia = 0f;
            CentralDeAvisos.AvisarQteSolicitado(dados);
        }

        private void AoQteConcluido(Inimigo boss, bool sucesso)
        {
            if (boss != this || !_carregandoAtaqueMortal || _encerrado)
                return;

            _carregandoAtaqueMortal = false;
            int etapa = _etapaQteAtual;

            if (sucesso)
            {
                float duracaoStun = _tipoBoss == TipoBoss.Sephiroth ? 6.0f : DuracaoStunBossQte;
                _atordoadoAte = Time.time + duracaoStun;
                if (_indicadorStunBoss != null)
                    _indicadorStunBoss.SetActive(true);
                CriarEfeitoOndaVisual(transform.position, 2.8f, new Color(0.24f, 0.92f, 0.56f, 0.92f), 0.42f);

                if (_tipoBoss == TipoBoss.Akainu)
                {
                    int danoReverso = Mathf.Max(1, Mathf.RoundToInt(_vidaMaximaEfetiva * 0.05f));
                    _vidaAtual = Mathf.Max(1, _vidaAtual - danoReverso);
                    AtualizarBarraDeVida();
                    CriarEfeitoOndaVisual(transform.position, 3.4f, new Color(1.0f, 0.42f, 0.14f, 0.95f), 0.48f);
                    CentralDeAvisos.PublicarLog($"[QTE] Sucesso! Meteoro explodiu em Akainu (-5% vida) e atordoou por {duracaoStun:0.#}s!");
                }
                else if (_tipoBoss == TipoBoss.ToshiroHitsugaya)
                {
                    CentralDeAvisos.AvisarTorresDescongeladas();
                    CentralDeAvisos.PublicarLog($"[QTE] Sucesso! Gelo quebrado, todas as torres descongeladas e Toshiro atordoado por {duracaoStun:0.#}s!");
                }
                else if (_tipoBoss == TipoBoss.Sephiroth)
                {
                    int danoReverso = Mathf.Max(1, Mathf.RoundToInt(_vidaMaximaEfetiva * 0.15f));
                    _vidaAtual = Mathf.Max(1, _vidaAtual - danoReverso);
                    AtualizarBarraDeVida();
                    CriarEfeitoOndaVisual(transform.position, 4.2f, new Color(0.84f, 0.54f, 1.0f, 0.96f), 0.55f);
                    CentralDeAvisos.PublicarLog($"[QTE] COLAPSO REVERSO! Sephiroth perdeu 15% de vida e foi atordoado por {duracaoStun:0.#}s!");
                }
                else
                {
                    CentralDeAvisos.PublicarLog($"[QTE] Sucesso! Ataque de {_tipoBoss.ObterNome()} cancelado e chefe atordoado por {duracaoStun:0.#}s!");
                }
                return;
            }

            // --- Penalidades por FALHA no QTE de cada Boss ---
            switch (_tipoBoss)
            {
                case TipoBoss.SuguruGeto:
                    if (etapa >= 3)
                    {
                        // Uzumaki (25%): destrói 2 personagens aleatórios no mapa
                        CriarEfeitoOndaVisual(transform.position, 4.2f, new Color(0.68f, 0.22f, 1.0f, 0.96f), 0.60f);
                        int destruidas = DestruirTorresAleatorias(2, new Color(0.72f, 0.22f, 1.0f, 1f));
                        CentralDeAvisos.PublicarLog($"[Suguru Geto] UZUMAKI falhou! {destruidas} personagem(ns) destruído(s)!");
                    }
                    else
                    {
                        CriarEfeitoOndaVisual(transform.position, 3.6f, new Color(0.18f, 1.0f, 0.42f, 0.95f), 0.55f);
                        CentralDeAvisos.AvisarCriaturaForteBoss(this);
                    }
                    break;

                case TipoBoss.KilluaZoldyck:
                    if (etapa >= 3)
                    {
                        // 25%: raios nos 2 personagens mais próximos (em qualquer lugar do mapa), destruindo-os
                        var proximas = ObterTorresMaisProximas(2);
                        for (int i = 0; i < proximas.Count; i++)
                        {
                            CriarEfeitoRaioVisual(transform.position, proximas[i].transform.position, new Color(0.45f, 0.92f, 1.0f, 1f), 0.30f);
                            CentralDeAvisos.AvisarTorreDestruidaPorBoss(this, proximas[i]);
                        }
                        CentralDeAvisos.PublicarLog($"[Killua] QTE final falhou! Raios destruíram {proximas.Count} personagem(ns) mais próximo(s)!");
                    }
                    else
                    {
                        // 75% e 50%: teleporta para frente 20% do tamanho total do caminho
                        Vector3 posAntes = transform.position;
                        float distAvanco = _comprimentoTotalCaminho * 0.20f;
                        AvancarNoCaminhoPorDistancia(distAvanco);
                        CriarEfeitoRaioVisual(posAntes, transform.position, new Color(0.42f, 0.92f, 1.0f, 1f), 0.26f);
                        CriarEfeitoOndaVisual(transform.position, 2.2f, new Color(0.42f, 0.92f, 1.0f, 0.92f), 0.38f);
                        CentralDeAvisos.PublicarLog("[Killua] QTE falhou! Teleportou 20% do caminho à frente!");
                    }
                    break;

                case TipoBoss.Akainu:
                    // Falha: atordoa TODAS as torres do mapa por 6s + gera 3 inimigos Explosivos (+ destrói 2 torres no último QTE)
                    CriarEfeitoOndaVisual(transform.position, 6.0f, new Color(1.0f, 0.28f, 0.10f, 0.95f), 0.60f);
                    var todasTorres = new List<Torre>(Torre.TorresAtivas);
                    for (int i = 0; i < todasTorres.Count; i++)
                    {
                        if (todasTorres[i] != null)
                            CentralDeAvisos.AvisarRaioAtordoarTorre(this, todasTorres[i], 6.0f);
                    }
                    CentralDeAvisos.AvisarInimigosEspeciaisBoss(this, transform.position, 3, ModificadorInimigo.Explosivo, false);

                    if (etapa >= 3)
                    {
                        int destr = DestruirTorresAleatorias(2, new Color(1.0f, 0.26f, 0.10f, 1f));
                        CentralDeAvisos.PublicarLog($"[Akainu] Meteoro final falhou! Todas as torres atordoadas (6s), 3 Explosivos invocados e {destr} torre(s) destruída(s)!");
                    }
                    else
                    {
                        CentralDeAvisos.PublicarLog("[Akainu] Meteoro falhou! Todas as torres atordoadas por 6s e 3 inimigos Explosivos gerados!");
                    }
                    break;

                case TipoBoss.ToshiroHitsugaya:
                    // Falha: congela metade das torres aleatórias por 12s + invoca 4 Deceleradores (+ destrói 2 torres na 3ª vez)
                    CriarEfeitoOndaVisual(transform.position, 6.0f, new Color(0.56f, 0.94f, 1.0f, 0.95f), 0.60f);
                    int metade = Mathf.Max(1, Mathf.CeilToInt(Torre.TorresAtivas.Count * 0.5f));
                    var congeladas = SortearTorresAleatorias(metade);
                    for (int i = 0; i < congeladas.Count; i++)
                        CentralDeAvisos.AvisarRaioAtordoarTorre(this, congeladas[i], 12.0f);

                    CentralDeAvisos.AvisarInimigosEspeciaisBoss(this, transform.position, 4, ModificadorInimigo.Decelerador, false);

                    if (etapa >= 3)
                    {
                        int destr = DestruirTorresAleatorias(2, new Color(0.54f, 0.94f, 1.0f, 1f));
                        CentralDeAvisos.PublicarLog($"[Toshiro] Zero Absoluto falhou! {congeladas.Count} torre(s) congeladas (12s), 4 Deceleradores e {destr} torre(s) destruída(s)!");
                    }
                    else
                    {
                        CentralDeAvisos.PublicarLog($"[Toshiro] Zero Absoluto falhou! {congeladas.Count} torre(s) congeladas por 12s e 4 Deceleradores invocados!");
                    }
                    break;

                case TipoBoss.Sephiroth:
                    // Falha Supernova: deleta 3 torres aleatórias, cura 15% da vida e atordoa o resto das torres por 4s
                    CriarEfeitoOndaVisual(transform.position, 6.5f, new Color(0.76f, 0.24f, 1.0f, 0.96f), 0.65f);
                    int deletadas = DestruirTorresAleatorias(3, new Color(0.82f, 0.36f, 1.0f, 1f));
                    CurarPorcentagem(0.15f);
                    var restantes = new List<Torre>(Torre.TorresAtivas);
                    for (int i = 0; i < restantes.Count; i++)
                    {
                        if (restantes[i] != null)
                            CentralDeAvisos.AvisarRaioAtordoarTorre(this, restantes[i], 4.0f);
                    }
                    CentralDeAvisos.PublicarLog($"[Sephiroth] SUPERNOVA! {deletadas} torre(s) deletada(s), Boss curado em 15% e demais torres atordoadas por 4s!");
                    break;
            }
        }

        private void AvancarNoCaminhoPorDistancia(float distanciaExtra)
        {
            if (_pontosCaminho == null || _pontosCaminho.Count < 2 || distanciaExtra <= 0f)
                return;

            float restante = distanciaExtra;
            Vector3 pos = transform.position;

            while (restante > 0.001f && _indicePontoAtual < _pontosCaminho.Count)
            {
                Vector3 alvo = _pontosCaminho[_indicePontoAtual];
                float distSegmento = Vector3.Distance(pos, alvo);
                if (restante >= distSegmento)
                {
                    pos = alvo;
                    _distanciaPercorrida += distSegmento;
                    restante -= distSegmento;
                    _indicePontoAtual++;
                }
                else
                {
                    pos = Vector3.MoveTowards(pos, alvo, restante);
                    _distanciaPercorrida += restante;
                    restante = 0f;
                }
            }

            transform.position = pos;
            if (_indicePontoAtual >= _pontosCaminho.Count)
                ChegarNaBase();
        }

        private static DirecaoSetaQte[] GerarSequenciaSetasAleatorias(int quantidade)
        {
            var setas = new DirecaoSetaQte[quantidade];
            int anterior = -1;
            for (int i = 0; i < quantidade; i++)
            {
                int sorteada;
                do
                {
                    sorteada = Random.Range(0, 4);
                } while (sorteada == anterior);

                setas[i] = (DirecaoSetaQte)sorteada;
                anterior = sorteada;
            }
            return setas;
        }

        private List<Torre> ObterTorresMaisProximas(int quantidade)
        {
            var resultado = new List<Torre>();
            var torres = Torre.TorresAtivas;
            if (torres == null || torres.Count == 0 || quantidade <= 0)
                return resultado;

            var copia = new List<Torre>(torres.Count);
            for (int i = 0; i < torres.Count; i++)
            {
                if (torres[i] != null)
                    copia.Add(torres[i]);
            }

            Vector3 origem = transform.position;
            copia.Sort((a, b) =>
                Vector2.SqrMagnitude((Vector2)(a.transform.position - origem))
                    .CompareTo(Vector2.SqrMagnitude((Vector2)(b.transform.position - origem))));

            int limite = Mathf.Min(quantidade, copia.Count);
            for (int i = 0; i < limite; i++)
                resultado.Add(copia[i]);

            return resultado;
        }

        private static List<Torre> SortearTorresAleatorias(int quantidade)
        {
            var resultado = new List<Torre>();
            var torres = Torre.TorresAtivas;
            if (torres == null || torres.Count == 0 || quantidade <= 0)
                return resultado;

            var pool = new List<Torre>(torres.Count);
            for (int i = 0; i < torres.Count; i++)
            {
                if (torres[i] != null)
                    pool.Add(torres[i]);
            }

            int limite = Mathf.Min(quantidade, pool.Count);
            for (int i = 0; i < limite; i++)
            {
                int idx = Random.Range(0, pool.Count);
                resultado.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return resultado;
        }

        private int DestruirTorresAleatorias(int quantidade, Color corRaio)
        {
            var alvos = SortearTorresAleatorias(quantidade);
            for (int i = 0; i < alvos.Count; i++)
            {
                CriarEfeitoRaioVisual(transform.position, alvos[i].transform.position, corRaio, 0.28f);
                CentralDeAvisos.AvisarTorreDestruidaPorBoss(this, alvos[i]);
            }
            return alvos.Count;
        }

        private static void CriarPocaDeLavaVisual(Vector3 posicao, float duracao)
        {
            var obj = new GameObject("PocaDeLavaAkainu");
            obj.transform.position = posicao;
            var efeito = obj.AddComponent<EfeitoPocaLavaVisual>();
            efeito.Iniciar(duracao);
        }

        private static char[] GerarSequenciaLetrasAleatorias(int quantidade)
        {
            var letras = new char[quantidade];
            char anterior = '\0';
            for (int i = 0; i < quantidade; i++)
            {
                char sorteada;
                do
                {
                    sorteada = (char)('A' + Random.Range(0, 26));
                } while (sorteada == anterior);

                letras[i] = sorteada;
                anterior = sorteada;
            }
            return letras;
        }

        private void Morrer()
        {
            if (_encerrado) return;
            _encerrado = true;

            if (_carregandoAtaqueMortal)
            {
                _carregandoAtaqueMortal = false;
                CentralDeAvisos.AvisarQteConcluido(this, true);
            }

            int stacksExplosivo = ContarModificador(ModificadorInimigo.Explosivo);
            if (stacksExplosivo > 0)
            {
                float duracaoStun = stacksExplosivo * DuracaoStunExplosaoPorStack; // 2s ou 4s
                CriarEfeitoOndaVisual(transform.position, RaioExplosaoPadrao, new Color(1.0f, 0.52f, 0.12f, 0.85f), 0.34f);
                CentralDeAvisos.AvisarExplosaoInimigo(transform.position, RaioExplosaoPadrao, duracaoStun);
            }

            int stacksClonador = ContarModificador(ModificadorInimigo.Clonador);
            if (stacksClonador > 0)
            {
                int quantidadeClones = stacksClonador * 3; // 3 ou 6
                int vidaPorClone = Mathf.Max(1, Mathf.RoundToInt(_vidaMaximaEfetiva / 3f));
                CentralDeAvisos.AvisarClonesSolicitados(this, quantidadeClones, vidaPorClone, _indicePontoAtual, _distanciaPercorrida);
            }

            if (EhBoss)
            {
                GerenciadorDeEquipe.LiberarBossNaLoja(_tipoBoss);
                CentralDeAvisos.AvisarBossDerrotado(_tipoBoss);
            }

            CentralDeAvisos.AvisarInimigoMorreu(this, RecompensaOuro);
            Destroy(gameObject);
        }

        private void ChegarNaBase()
        {
            if (_encerrado) return;
            _encerrado = true;

            if (_carregandoAtaqueMortal)
            {
                _carregandoAtaqueMortal = false;
                CentralDeAvisos.AvisarQteConcluido(this, false);
            }

            CentralDeAvisos.AvisarInimigoChegouNaBase(this, DanoNaBase);
            Destroy(gameObject);
        }

        private void SairDoMapaSemDano()
        {
            if (_encerrado) return;
            _encerrado = true;

            if (_direcaoReversa)
            {
                CriarEfeitoOndaVisual(transform.position, 1.0f, new Color(0.24f, 0.96f, 0.66f, 0.78f), 0.25f);
                CentralDeAvisos.AvisarInimigoRemovidoSemDano(this,
                    "[Boss Invocador] Inimigo de cura chegou ao spawn e desapareceu.");
            }
            else
            {
                CentralDeAvisos.AvisarInimigoRemovidoSemDano(this);
            }

            Destroy(gameObject);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoAtivo = false;
            _carregandoAtaqueMortal = false;
        }

        private static float CalcularComprimentoCaminho(IReadOnlyList<Vector3> pontos)
        {
            if (pontos == null || pontos.Count < 2)
                return 0f;

            float total = 0f;
            for (int i = 1; i < pontos.Count; i++)
                total += Vector3.Distance(pontos[i - 1], pontos[i]);
            return total;
        }

        private static void CriarEfeitoOndaVisual(Vector3 centro, float raio, Color cor, float duracao, bool usarTempoNaoEscalado = false)
        {
            var obj = new GameObject("EfeitoOndaVisual");
            obj.transform.position = centro;
            var efeito = obj.AddComponent<EfeitoOndaVisual>();
            efeito.Iniciar(raio, cor, duracao, usarTempoNaoEscalado);
        }

        private static void CriarEfeitoRaioVisual(Vector3 origem, Vector3 destino, Color cor, float largura)
        {
            var obj = new GameObject("EfeitoRaioBoss");
            var efeito = obj.AddComponent<EfeitoRaioVisual>();
            efeito.Iniciar(origem, destino, cor, largura);
        }

        private void CriarBarraDeVidaSeNecessario()
        {
            Transform existente = transform.Find("BarraVidaFundo/BarraVidaPreenchimento");
            if (existente != null)
            {
                _barraVidaPreenchimento = existente;
                return;
            }

            var fundoObj = new GameObject("BarraVidaFundo");
            fundoObj.transform.SetParent(transform, false);
            fundoObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            fundoObj.transform.localScale = new Vector3(0.9f, 0.14f, 1f);
            var fundoSr = fundoObj.AddComponent<SpriteRenderer>();
            fundoSr.sprite = FabricaSprites.Quadrado;
            fundoSr.color = new Color(0.12f, 0.12f, 0.14f, 0.9f);
            fundoSr.sortingOrder = 15;

            var barraObj = new GameObject("BarraVidaPreenchimento");
            barraObj.transform.SetParent(fundoObj.transform, false);
            barraObj.transform.localPosition = Vector3.zero;
            barraObj.transform.localScale = Vector3.one;
            var barraSr = barraObj.AddComponent<SpriteRenderer>();
            barraSr.sprite = FabricaSprites.Quadrado;
            barraSr.color = new Color(0.24f, 0.85f, 0.42f, 1f);
            barraSr.sortingOrder = 16;

            _barraVidaPreenchimento = barraObj.transform;
        }

        private void AtualizarBarraDeVida()
        {
            if (_barraVidaPreenchimento == null || _vidaMaximaEfetiva <= 0)
                return;

            float fracao = Mathf.Clamp01((float)_vidaAtual / _vidaMaximaEfetiva);
            _barraVidaPreenchimento.localScale = new Vector3(fracao, 1f, 1f);
            _barraVidaPreenchimento.localPosition = new Vector3((fracao - 1f) * 0.5f, 0f, 0f);
        }

        private void CriarBarraDeEscudoSeNecessario()
        {
            if (_barraEscudoFundo != null)
                return;

            _barraEscudoFundo = new GameObject("BarraEscudoFundo");
            _barraEscudoFundo.transform.SetParent(transform, false);
            _barraEscudoFundo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            _barraEscudoFundo.transform.localScale = new Vector3(0.92f, 0.09f, 1f);
            var fundoSr = _barraEscudoFundo.AddComponent<SpriteRenderer>();
            fundoSr.sprite = FabricaSprites.Quadrado;
            fundoSr.color = new Color(0.08f, 0.14f, 0.22f, 0.92f);
            fundoSr.sortingOrder = 15;

            var fillObj = new GameObject("BarraEscudoPreenchimento");
            fillObj.transform.SetParent(_barraEscudoFundo.transform, false);
            fillObj.transform.localPosition = Vector3.zero;
            fillObj.transform.localScale = Vector3.one;
            var fillSr = fillObj.AddComponent<SpriteRenderer>();
            fillSr.sprite = FabricaSprites.Quadrado;
            fillSr.color = new Color(0.50f, 0.94f, 1.0f, 1f);
            fillSr.sortingOrder = 16;

            _barraEscudoPreenchimento = fillObj.transform;
            _barraEscudoFundo.SetActive(false);
        }

        private void AtualizarBarraDeEscudo()
        {
            if (_barraEscudoFundo == null || _barraEscudoPreenchimento == null)
                return;

            bool visivel = _escudoAtual > 0 && _escudoMaximo > 0;
            _barraEscudoFundo.SetActive(visivel);
            if (!visivel)
                return;

            float fracao = Mathf.Clamp01((float)_escudoAtual / _escudoMaximo);
            _barraEscudoPreenchimento.localScale = new Vector3(fracao, 1f, 1f);
            _barraEscudoPreenchimento.localPosition = new Vector3((fracao - 1f) * 0.5f, 0f, 0f);
        }

        private class EfeitoPocaLavaVisual : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private float _duracao;

            public void Iniciar(float duracao)
            {
                _duracao = Mathf.Max(0.5f, duracao);
                _sr = gameObject.AddComponent<SpriteRenderer>();
                _sr.sprite = FabricaSprites.Circulo;
                _sr.color = new Color(1.0f, 0.34f, 0.08f, 0.58f);
                _sr.sortingOrder = 4;
                transform.localScale = new Vector3(1.55f, 1.55f, 1f);
                StartCoroutine(Animar());
            }

            private IEnumerator Animar()
            {
                float t = 0f;
                while (t < _duracao)
                {
                    t += Time.deltaTime;
                    float pulso = 1.48f + Mathf.Sin(t * 7f) * 0.12f;
                    transform.localScale = new Vector3(pulso, pulso, 1f);
                    float fade = t > _duracao - 0.5f ? Mathf.Clamp01((_duracao - t) / 0.5f) : 1f;
                    _sr.color = new Color(1.0f, 0.34f, 0.08f, 0.58f * fade);
                    yield return null;
                }
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Onda circular expansiva temporária para explosões, pulsos de carregamento, cura e área do Boss.
        /// </summary>
        private class EfeitoOndaVisual : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private float _raioAlvo;
            private Color _corBase;
            private float _duracao;
            private bool _tempoNaoEscalado;

            public void Iniciar(float raio, Color cor, float duracao, bool usarTempoNaoEscalado)
            {
                _raioAlvo = raio;
                _corBase = cor;
                _duracao = Mathf.Max(0.1f, duracao);
                _tempoNaoEscalado = usarTempoNaoEscalado;

                _sr = gameObject.AddComponent<SpriteRenderer>();
                _sr.sprite = FabricaSprites.AnelAlcance;
                _sr.color = cor;
                _sr.sortingOrder = 18;
                transform.localScale = new Vector3(0.2f, 0.2f, 1f);
                StartCoroutine(Animar());
            }

            private IEnumerator Animar()
            {
                float decorrido = 0f;
                while (decorrido < _duracao)
                {
                    decorrido += _tempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
                    float t = Mathf.Clamp01(decorrido / _duracao);
                    float escala = Mathf.Lerp(0.25f, _raioAlvo, 1f - Mathf.Pow(1f - t, 2f));
                    transform.localScale = new Vector3(escala, escala, 1f);
                    _sr.color = new Color(_corBase.r, _corBase.g, _corBase.b, Mathf.Lerp(_corBase.a, 0f, t));
                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Raio visual em zigue-zague entre o Boss Mago e a torre alvo (stun 20s ou destruição).
        /// </summary>
        private class EfeitoRaioVisual : MonoBehaviour
        {
            private LineRenderer _linha;
            private Color _cor;

            public void Iniciar(Vector3 origem, Vector3 destino, Color cor, float largura)
            {
                _cor = cor;
                _linha = gameObject.AddComponent<LineRenderer>();
                _linha.useWorldSpace = true;
                _linha.sortingOrder = 22;
                _linha.startWidth = largura;
                _linha.endWidth = largura * 0.65f;

                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                    _linha.material = new Material(shader);

                const int segmentos = 8;
                _linha.positionCount = segmentos + 1;
                Vector3 dir = destino - origem;
                Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;

                for (int i = 0; i <= segmentos; i++)
                {
                    float t = i / (float)segmentos;
                    Vector3 ponto = Vector3.Lerp(origem, destino, t);
                    if (i > 0 && i < segmentos)
                        ponto += perp * Random.Range(-0.35f, 0.35f);
                    ponto.z = 0f;
                    _linha.SetPosition(i, ponto);
                }

                _linha.startColor = cor;
                _linha.endColor = cor;
                StartCoroutine(Animar());
            }

            private IEnumerator Animar()
            {
                const float duracao = 0.48f;
                float decorrido = 0f;
                while (decorrido < duracao)
                {
                    decorrido += Time.unscaledDeltaTime;
                    float alpha = Mathf.Lerp(1f, 0f, decorrido / duracao);
                    var c = new Color(_cor.r, _cor.g, _cor.b, alpha);
                    _linha.startColor = c;
                    _linha.endColor = c;
                    yield return null;
                }

                Destroy(gameObject);
            }
        }
    }
}
