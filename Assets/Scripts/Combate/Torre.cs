using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Mapa;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Torre/Personagem configurável via Prefab ([SerializeField]) e representada por um quadrado.
    /// REGRA DE OURO: Não possui Update() nem faz polling procurando inimigos.
    /// Escuta exclusivamente a CentralDeAvisos; suporta até 3 upgrades (+20% nos atributos e -20% no intervalo de cadência)
    /// e venda com reembolso de 50% do total investido.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class Torre : MonoBehaviour
    {
        public const int MaxUpgrades = 3;
        private const float MultiplicadorUpgrade = 1.2f;
        private const float MultiplicadorReducaoCadencia = 0.8f;
        private const float VelocidadeProjetilPadrao = 14f;

        private static readonly List<Torre> _torresAtivas = new List<Torre>();
        public static IReadOnlyList<Torre> TorresAtivas => _torresAtivas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarTorresAtivas()
        {
            _torresAtivas.Clear();
        }

        [Header("Identidade (Personagem)")]
        [SerializeField] private string nomePersonagem = "Guardião";
        [SerializeField] private string serie = "Original";
        [SerializeField] private Elemento elemento = Elemento.Terra;
        [SerializeField] private bool temElementoSecundario = false;
        [SerializeField] private Elemento elementoSecundario = Elemento.Neutro;
        [SerializeField] private int custoOuro = 50;
        [SerializeField, Range(1, 3)] private int limitePorMapa = 3;
        [SerializeField] private Color corBase = new Color(0.22f, 0.56f, 0.94f, 1f);
        [SerializeField] private Color corAtirando = new Color(0.35f, 0.78f, 1.0f, 1f);

        [Header("Atributos de Combate")]
        [SerializeField] private float alcance = 3.2f;
        [SerializeField] private float intervaloDisparo = 0.65f;
        [SerializeField] private int danoPorTiro = 15;
        [SerializeField] private Projetil prefabProjetil;

        private readonly List<Inimigo> _alvosNoAlcance = new List<Inimigo>();
        private Coroutine _rotinaDisparo;
        private WaitForSeconds _esperaDisparo;
        private float _proximoDisparoPermitido;
        private bool _jogoAtivo = true;

        private int _upgradesFeitos;
        private int _totalInvestido;
        private SlotConstrucao _slotOcupado;

        private SpriteRenderer _renderer;
        private SensorDeAlcance _sensorDeAlcance;
        private GameObject _indicadorAlcanceObj;
        private GameObject _indicadorStunObj;
        private GameObject _indicadorCorrupcaoObj;
        private bool _estaAtordoada;
        private float _atordoadaAte;
        private Coroutine _rotinaAtordoamento;
        private float _reducaoCadenciaFracao;
        private float _lentidaoCadenciaAte;
        private Coroutine _rotinaLentidaoCadencia;
        private Inimigo _bossCorrupcaoCura;
        private float _corrupcaoCuraAte;
        private Coroutine _rotinaCorrupcaoCura;
        private Inimigo _bossEmQte;

        public string NomePersonagem => nomePersonagem;
        public string Serie => string.IsNullOrWhiteSpace(serie) ? "Original" : serie;
        public Elemento Elemento => elemento;
        public bool TemElementoSecundario => temElementoSecundario;
        public Elemento ElementoSecundario => elementoSecundario;
        public bool ContemElemento(Elemento el) => elemento == el || (temElementoSecundario && elementoSecundario == el);
        public bool EstaCorrompidaCurandoBoss => _bossCorrupcaoCura != null && _bossCorrupcaoCura.EstaVivo && Time.time < _corrupcaoCuraAte;
        public Inimigo BossCorrupcaoCura => EstaCorrompidaCurandoBoss ? _bossCorrupcaoCura : null;
        public float IntervaloDisparoEfetivo => _reducaoCadenciaFracao > 0.001f
            ? intervaloDisparo / Mathf.Max(0.20f, 1f - _reducaoCadenciaFracao)
            : intervaloDisparo;
        public int CustoOuro => custoOuro;
        public int LimitePorMapa => Mathf.Clamp(limitePorMapa, 1, 3);
        public Color CorBase => corBase;

        public static int ContarAtivasDoPersonagem(string nome, Torre ignorar = null)
        {
            if (string.IsNullOrEmpty(nome))
                return 0;

            int total = 0;
            for (int i = 0; i < _torresAtivas.Count; i++)
            {
                if (_torresAtivas[i] != null && _torresAtivas[i] != ignorar && _torresAtivas[i].NomePersonagem == nome)
                    total++;
            }
            return total;
        }
        public bool EstaAtordoada => _estaAtordoada;
        public Sprite SpriteVisual
        {
            get
            {
                var sr = _renderer != null ? _renderer : GetComponent<SpriteRenderer>();
                return sr != null && sr.sprite != null ? sr.sprite : FabricaSprites.Quadrado;
            }
        }
        public float Alcance => alcance;
        public float IntervaloDisparo => intervaloDisparo;
        public int DanoPorTiro => danoPorTiro;
        public IReadOnlyList<Inimigo> AlvosNoAlcance => _alvosNoAlcance;

        /// <summary>Usado por poderes que fortalecem a torre (ex.: crescer a cada abate).</summary>
        public void AumentarDano(int valor)
        {
            if (valor > 0)
                danoPorTiro += valor;
        }
        public int UpgradesFeitos => _upgradesFeitos;
        public bool PodeFazerUpgrade => _upgradesFeitos < MaxUpgrades;
        public int CustoProximoUpgrade => PodeFazerUpgrade ? (_upgradesFeitos + 1) * custoOuro : 0;
        public int TotalInvestido => _totalInvestido;
        public int ValorVenda => Mathf.FloorToInt(_totalInvestido * 0.5f);

        private void Awake()
        {
            _totalInvestido = custoOuro;
            _esperaDisparo = new WaitForSeconds(intervaloDisparo);

            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer.sprite == null)
                _renderer.sprite = FabricaSprites.Quadrado;
            _renderer.color = corBase;
            _renderer.sortingOrder = 5;

            var col = GetComponent<BoxCollider2D>();
            col.size = Vector2.one;
            col.isTrigger = true;

            GarantirVisualAlcance();
            GarantirVisualStun();
            GarantirVisualCorrupcao();
            GarantirSensorDeAlcance();
        }

        private void OnEnable()
        {
            if (!_torresAtivas.Contains(this))
                _torresAtivas.Add(this);

            CentralDeAvisos.OnInimigoEntrouNoAlcance += AoInimigoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSaiuDoAlcance += AoInimigoSaiuDoAlcance;
            CentralDeAvisos.OnInimigoMorreu += AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano += AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnExplosaoInimigo += AoExplosaoInimigo;
            CentralDeAvisos.OnRaioAtordoarTorre += AoRaioAtordoarTorre;
            CentralDeAvisos.OnTorreDestruidaPorBoss += AoTorreDestruidaPorBoss;
            CentralDeAvisos.OnTorreSelecionada += AoTorreSelecionada;
            CentralDeAvisos.OnQteIniciado += AoQteIniciado;
            CentralDeAvisos.OnQteOrbesIniciado += AoQteOrbesIniciado;
            CentralDeAvisos.OnQteSolicitado += AoQteSolicitado;
            CentralDeAvisos.OnQteConcluido += AoQteConcluido;
            CentralDeAvisos.OnTorreLentidaoCadencia += AoTorreLentidaoCadencia;
            CentralDeAvisos.OnTorreCorrompidaCuraBoss += AoTorreCorrompidaCuraBoss;
            CentralDeAvisos.OnTorresDescongeladas += AoTorresDescongeladas;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            _torresAtivas.Remove(this);

            CentralDeAvisos.OnInimigoEntrouNoAlcance -= AoInimigoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSaiuDoAlcance -= AoInimigoSaiuDoAlcance;
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano -= AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnExplosaoInimigo -= AoExplosaoInimigo;
            CentralDeAvisos.OnRaioAtordoarTorre -= AoRaioAtordoarTorre;
            CentralDeAvisos.OnTorreDestruidaPorBoss -= AoTorreDestruidaPorBoss;
            CentralDeAvisos.OnTorreSelecionada -= AoTorreSelecionada;
            CentralDeAvisos.OnQteIniciado -= AoQteIniciado;
            CentralDeAvisos.OnQteOrbesIniciado -= AoQteOrbesIniciado;
            CentralDeAvisos.OnQteSolicitado -= AoQteSolicitado;
            CentralDeAvisos.OnQteConcluido -= AoQteConcluido;
            CentralDeAvisos.OnTorreLentidaoCadencia -= AoTorreLentidaoCadencia;
            CentralDeAvisos.OnTorreCorrompidaCuraBoss -= AoTorreCorrompidaCuraBoss;
            CentralDeAvisos.OnTorresDescongeladas -= AoTorresDescongeladas;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            _bossEmQte = null;
            PararAtordoamentoSeNecessario();
            PararLentidaoCadenciaSeNecessario();
            PararCorrupcaoCuraSeNecessario();
            PararCicloSeNecessario();
        }

        public void VincularSlot(SlotConstrucao slot)
        {
            _slotOcupado = slot;
        }

        /// <summary>
        /// Aplica um upgrade global: +20% em Dano e Alcance, e -20% no intervalo de Cadência.
        /// Preço: 1x custo no upgrade 1, 2x no upgrade 2, 3x no upgrade 3 (máximo de 3 upgrades).
        /// </summary>
        public bool AplicarUpgrade()
        {
            if (!_jogoAtivo || !PodeFazerUpgrade)
                return false;

            int custo = CustoProximoUpgrade;

            danoPorTiro = Mathf.Max(danoPorTiro + 1, Mathf.RoundToInt(danoPorTiro * MultiplicadorUpgrade));
            alcance *= MultiplicadorUpgrade;
            intervaloDisparo = Mathf.Max(0.08f, intervaloDisparo * MultiplicadorReducaoCadencia);
            _esperaDisparo = new WaitForSeconds(intervaloDisparo);
            AtualizarAlcanceFisicoEVisual();

            _upgradesFeitos++;
            _totalInvestido += custo;
            CentralDeAvisos.AvisarTorreAtualizada(this, custo);
            return true;
        }

        /// <summary>
        /// Vende a torre, liberando seu slot e devolvendo 50% de todo o ouro investido.
        /// </summary>
        public void Vender()
        {
            if (!_jogoAtivo)
                return;

            int reembolso = ValorVenda;
            if (_slotOcupado != null)
            {
                _slotOcupado.Liberar();
                _slotOcupado = null;
            }

            _torresAtivas.Remove(this);
            PararCicloSeNecessario();
            CentralDeAvisos.AvisarTorreVendida(this, reembolso);
            CentralDeAvisos.AvisarTorreSelecionada(null);
            Destroy(gameObject);
        }

        private void GarantirSensorDeAlcance()
        {
            Transform existente = transform.Find("SensorDeAlcance");
            GameObject sensorObj = existente != null ? existente.gameObject : new GameObject("SensorDeAlcance");
            sensorObj.transform.SetParent(transform, false);
            sensorObj.transform.localPosition = Vector3.zero;
            sensorObj.transform.localScale = Vector3.one;

            _sensorDeAlcance = sensorObj.GetComponent<SensorDeAlcance>();
            if (_sensorDeAlcance == null)
                _sensorDeAlcance = sensorObj.AddComponent<SensorDeAlcance>();
            _sensorDeAlcance.Configurar(this, alcance);
        }

        private void GarantirVisualAlcance()
        {
            Transform existente = transform.Find("IndicadorAlcance");
            _indicadorAlcanceObj = existente != null ? existente.gameObject : new GameObject("IndicadorAlcance");
            _indicadorAlcanceObj.transform.SetParent(transform, false);
            _indicadorAlcanceObj.transform.localPosition = Vector3.zero;
            _indicadorAlcanceObj.transform.localScale = new Vector3(alcance, alcance, 1f);

            var anelSr = _indicadorAlcanceObj.GetComponent<SpriteRenderer>();
            if (anelSr == null)
                anelSr = _indicadorAlcanceObj.AddComponent<SpriteRenderer>();
            anelSr.sprite = FabricaSprites.AnelAlcance;
            anelSr.color = new Color(0.35f, 0.75f, 1f, 0.55f);
            anelSr.sortingOrder = 2;

            _indicadorAlcanceObj.SetActive(false);
        }

        private void AtualizarAlcanceFisicoEVisual()
        {
            if (_sensorDeAlcance != null)
                _sensorDeAlcance.AtualizarRaio(alcance);
            if (_indicadorAlcanceObj != null)
                _indicadorAlcanceObj.transform.localScale = new Vector3(alcance, alcance, 1f);
        }

        // --- Reações aos eventos da Central de Avisos ---

        private void AoTorreSelecionada(Torre torreSelecionada)
        {
            if (_indicadorAlcanceObj != null)
                _indicadorAlcanceObj.SetActive(torreSelecionada == this);
        }

        private void AoInimigoEntrouNoAlcance(Torre torre, Inimigo inimigo)
        {
            if (torre != this || !_jogoAtivo || inimigo == null || !inimigo.EstaVivo)
                return;

            if (!_alvosNoAlcance.Contains(inimigo))
            {
                _alvosNoAlcance.Add(inimigo);
                IniciarCicloSeNecessario();
            }
        }

        private void AoInimigoSaiuDoAlcance(Torre torre, Inimigo inimigo)
        {
            if (torre != this || inimigo == null)
                return;

            RemoverAlvo(inimigo);
        }

        private void AoInimigoMorreu(Inimigo inimigo, int recompensaOuro)
        {
            RemoverAlvo(inimigo);
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int danoNaBase)
        {
            RemoverAlvo(inimigo);
        }

        private void AoInimigoRemovidoSemDano(Inimigo inimigo)
        {
            RemoverAlvo(inimigo);
        }

        private void AoExplosaoInimigo(Vector3 centro, float raio, float duracaoStun)
        {
            if (!_jogoAtivo || duracaoStun <= 0f)
                return;

            if (Vector2.Distance(transform.position, centro) <= raio)
            {
                AplicarAtordoamento(duracaoStun);
            }
        }

        private void AoRaioAtordoarTorre(Inimigo boss, Torre torreAlvo, float duracaoStun)
        {
            if (!_jogoAtivo || torreAlvo != this || duracaoStun <= 0f)
                return;

            AplicarAtordoamento(duracaoStun);
        }

        private void AoTorreDestruidaPorBoss(Inimigo boss, Torre torreAlvo)
        {
            if (!_jogoAtivo || torreAlvo != this)
                return;

            if (_slotOcupado != null)
            {
                _slotOcupado.Liberar();
                _slotOcupado = null;
            }

            _torresAtivas.Remove(this);
            PararAtordoamentoSeNecessario();
            PararCicloSeNecessario();

            if (_indicadorAlcanceObj != null && _indicadorAlcanceObj.activeSelf)
                CentralDeAvisos.AvisarTorreSelecionada(null);

            Destroy(gameObject);
        }

        private void AoQteIniciado(Inimigo boss, char[] letras, float duracao)
        {
            _bossEmQte = boss;
        }

        private void AoQteOrbesIniciado(Inimigo boss, int quantidadeOrbes, float duracao)
        {
            _bossEmQte = boss;
        }

        private void AoQteSolicitado(DadosQteBoss dados)
        {
            if (dados != null)
                _bossEmQte = dados.Boss;
        }

        private void AoTorreLentidaoCadencia(Torre torre, float reducaoFracao, float duracao)
        {
            if (!_jogoAtivo || torre != this || duracao <= 0f || reducaoFracao <= 0f)
                return;

            _reducaoCadenciaFracao = Mathf.Clamp(Mathf.Max(_reducaoCadenciaFracao, reducaoFracao), 0f, 0.80f);
            _lentidaoCadenciaAte = Mathf.Max(_lentidaoCadenciaAte, Time.time + duracao);

            if (_rotinaLentidaoCadencia == null)
                _rotinaLentidaoCadencia = StartCoroutine(RotinaLentidaoCadencia());
        }

        private void AoTorresDescongeladas()
        {
            if (!_jogoAtivo) return;

            bool estavaTravada = _estaAtordoada;
            PararAtordoamentoSeNecessario();
            PararLentidaoCadenciaSeNecessario();

            if (_renderer != null)
                _renderer.color = corBase;

            if (estavaTravada && _alvosNoAlcance.Count > 0)
                IniciarCicloSeNecessario();
        }

        private void PararLentidaoCadenciaSeNecessario()
        {
            if (_rotinaLentidaoCadencia != null)
            {
                StopCoroutine(_rotinaLentidaoCadencia);
                _rotinaLentidaoCadencia = null;
            }
            _reducaoCadenciaFracao = 0f;
            _lentidaoCadenciaAte = 0f;
        }

        private IEnumerator RotinaLentidaoCadencia()
        {
            while (_jogoAtivo && Time.time < _lentidaoCadenciaAte)
            {
                float restante = _lentidaoCadenciaAte - Time.time;
                yield return new WaitForSeconds(restante);
            }

            _rotinaLentidaoCadencia = null;
            _reducaoCadenciaFracao = 0f;
            _lentidaoCadenciaAte = 0f;
        }

        private void GarantirVisualCorrupcao()
        {
            Transform existente = transform.Find("IndicadorCorrupcaoCura");
            _indicadorCorrupcaoObj = existente != null ? existente.gameObject : new GameObject("IndicadorCorrupcaoCura");
            _indicadorCorrupcaoObj.transform.SetParent(transform, false);
            _indicadorCorrupcaoObj.transform.localPosition = Vector3.zero;
            _indicadorCorrupcaoObj.transform.localScale = new Vector3(0.84f, 0.84f, 1f);

            var sr = _indicadorCorrupcaoObj.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = _indicadorCorrupcaoObj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.AnelAlcance;
            sr.color = new Color(0.56f, 1.0f, 0.42f, 0.94f);
            sr.sortingOrder = 13;

            _indicadorCorrupcaoObj.SetActive(false);
        }

        private void AoTorreCorrompidaCuraBoss(Torre torre, Inimigo bossAlvo, float duracao)
        {
            if (!_jogoAtivo || torre != this || bossAlvo == null || !bossAlvo.EstaVivo || duracao <= 0f)
                return;

            _bossCorrupcaoCura = bossAlvo;
            _corrupcaoCuraAte = Mathf.Max(_corrupcaoCuraAte, Time.time + duracao);
            if (_indicadorCorrupcaoObj != null)
                _indicadorCorrupcaoObj.SetActive(true);

            if (_rotinaCorrupcaoCura == null)
                _rotinaCorrupcaoCura = StartCoroutine(RotinaCorrupcaoCura());
        }

        private void PararCorrupcaoCuraSeNecessario()
        {
            if (_rotinaCorrupcaoCura != null)
            {
                StopCoroutine(_rotinaCorrupcaoCura);
                _rotinaCorrupcaoCura = null;
            }
            _bossCorrupcaoCura = null;
            _corrupcaoCuraAte = 0f;
            if (_indicadorCorrupcaoObj != null)
                _indicadorCorrupcaoObj.SetActive(false);
        }

        private IEnumerator RotinaCorrupcaoCura()
        {
            while (_jogoAtivo && _bossCorrupcaoCura != null && _bossCorrupcaoCura.EstaVivo && Time.time < _corrupcaoCuraAte)
            {
                float restante = _corrupcaoCuraAte - Time.time;
                yield return new WaitForSeconds(Mathf.Min(restante, 0.5f));
            }

            _rotinaCorrupcaoCura = null;
            _bossCorrupcaoCura = null;
            _corrupcaoCuraAte = 0f;
            if (_indicadorCorrupcaoObj != null)
                _indicadorCorrupcaoObj.SetActive(false);
        }

        private void AoQteConcluido(Inimigo boss, bool sucesso)
        {
            if (_bossEmQte == boss)
                _bossEmQte = null;

            if (_jogoAtivo && !_estaAtordoada && _alvosNoAlcance.Count > 0 && gameObject.activeInHierarchy)
                StartCoroutine(RetomarDisparoAposQte());
        }

        private IEnumerator RetomarDisparoAposQte()
        {
            // Aguarda 1 frame para garantir que o Boss já encerrou seu estado de QTE
            yield return null;
            IniciarCicloSeNecessario();
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoAtivo = false;
            _bossEmQte = null;
            _alvosNoAlcance.Clear();
            PararAtordoamentoSeNecessario();
            PararLentidaoCadenciaSeNecessario();
            PararCorrupcaoCuraSeNecessario();
            PararCicloSeNecessario();
        }

        private void GarantirVisualStun()
        {
            Transform existente = transform.Find("IndicadorStun");
            _indicadorStunObj = existente != null ? existente.gameObject : new GameObject("IndicadorStun");
            _indicadorStunObj.transform.SetParent(transform, false);
            _indicadorStunObj.transform.localPosition = Vector3.zero;
            _indicadorStunObj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            var sr = _indicadorStunObj.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = _indicadorStunObj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.AnelAlcance;
            sr.color = new Color(1.0f, 0.62f, 0.14f, 0.92f);
            sr.sortingOrder = 12;

            _indicadorStunObj.SetActive(false);
        }

        private void AplicarAtordoamento(float duracao)
        {
            _atordoadaAte = Mathf.Max(_atordoadaAte, Time.time + duracao);
            _estaAtordoada = true;
            PararCicloSeNecessario();

            if (_renderer != null)
                _renderer.color = new Color(0.55f, 0.55f, 0.62f, 1f);
            if (_indicadorStunObj != null)
                _indicadorStunObj.SetActive(true);

            if (_rotinaAtordoamento == null)
                _rotinaAtordoamento = StartCoroutine(RotinaAtordoamento());
        }

        private void PararAtordoamentoSeNecessario()
        {
            if (_rotinaAtordoamento != null)
            {
                StopCoroutine(_rotinaAtordoamento);
                _rotinaAtordoamento = null;
            }

            _estaAtordoada = false;
            _atordoadaAte = 0f;
            if (_indicadorStunObj != null)
                _indicadorStunObj.SetActive(false);
        }

        private IEnumerator RotinaAtordoamento()
        {
            while (_jogoAtivo && Time.time < _atordoadaAte)
            {
                float restante = _atordoadaAte - Time.time;
                yield return new WaitForSeconds(restante);
            }

            _rotinaAtordoamento = null;
            _estaAtordoada = false;

            if (_indicadorStunObj != null)
                _indicadorStunObj.SetActive(false);
            if (_renderer != null)
                _renderer.color = corBase;

            if (_jogoAtivo && _alvosNoAlcance.Count > 0)
                IniciarCicloSeNecessario();
        }

        private void RemoverAlvo(Inimigo inimigo)
        {
            if (_alvosNoAlcance.Remove(inimigo) && _alvosNoAlcance.Count == 0)
            {
                PararCicloSeNecessario();
            }
        }

        private void IniciarCicloSeNecessario()
        {
            if (_rotinaDisparo == null && _jogoAtivo && !_estaAtordoada && _alvosNoAlcance.Count > 0)
            {
                _rotinaDisparo = StartCoroutine(CicloDeDisparo());
            }
        }

        private void PararCicloSeNecessario()
        {
            if (_rotinaDisparo != null)
            {
                StopCoroutine(_rotinaDisparo);
                _rotinaDisparo = null;
            }

            if (_renderer != null && !_estaAtordoada)
                _renderer.color = corBase;
        }

        private IEnumerator CicloDeDisparo()
        {
            while (_jogoAtivo && !_estaAtordoada && _alvosNoAlcance.Count > 0)
            {
                float restanteCooldown = _proximoDisparoPermitido - Time.time;
                if (restanteCooldown > 0f)
                    yield return new WaitForSeconds(restanteCooldown);

                if (!_jogoAtivo || _estaAtordoada || _alvosNoAlcance.Count == 0)
                    break;

                Inimigo alvo = SelecionarAlvoMaisAvancado();
                if (alvo == null)
                    break;

                DispararEm(alvo);
                float esperaAtual = IntervaloDisparoEfetivo;
                _proximoDisparoPermitido = Time.time + esperaAtual;
                if (Mathf.Approximately(esperaAtual, intervaloDisparo))
                    yield return _esperaDisparo;
                else
                    yield return new WaitForSeconds(esperaAtual);
            }

            _rotinaDisparo = null;
            if (_renderer != null && !_estaAtordoada)
                _renderer.color = corBase;
        }

        private Inimigo SelecionarAlvoMaisAvancado()
        {
            Inimigo melhor = null;
            float maiorProgresso = -1f;

            for (int i = _alvosNoAlcance.Count - 1; i >= 0; i--)
            {
                Inimigo candidato = _alvosNoAlcance[i];
                if (candidato == null || !candidato.EstaVivo)
                {
                    _alvosNoAlcance.RemoveAt(i);
                    continue;
                }

                // Durante o QTE do Boss, as torres não podem atacá-lo (mas o mantêm na lista para retomar após o QTE)
                if (candidato == _bossEmQte || candidato.InvulneravelPorQte)
                    continue;

                if (candidato.ProgressoNoCaminho > maiorProgresso)
                {
                    maiorProgresso = candidato.ProgressoNoCaminho;
                    melhor = candidato;
                }
            }

            return melhor;
        }

        private void DispararEm(Inimigo alvo)
        {
            if (_renderer != null)
                _renderer.color = corAtirando;

            Projetil projetil;
            if (prefabProjetil != null)
            {
                projetil = Instantiate(prefabProjetil, transform.position, Quaternion.identity);
            }
            else
            {
                var projObj = new GameObject("Projetil");
                projObj.transform.position = transform.position;
                projObj.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
                projetil = projObj.AddComponent<Projetil>();
            }

            if (EstaCorrompidaCurandoBoss)
            {
                projetil.Configurar(_bossCorrupcaoCura, danoPorTiro, VelocidadeProjetilPadrao, elemento,
                    temElementoSecundario, elementoSecundario, curarAlvo: true);
            }
            else
            {
                projetil.Configurar(alvo, danoPorTiro, VelocidadeProjetilPadrao, elemento,
                    temElementoSecundario, elementoSecundario, curarAlvo: false);
            }
            CentralDeAvisos.AvisarTorreDisparou(this, alvo);
        }
    }
}
