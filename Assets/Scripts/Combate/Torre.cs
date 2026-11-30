using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Torre/Personagem configurável via Prefab ([SerializeField]) e representada por um quadrado.
    /// REGRA DE OURO: Não possui Update() nem faz polling procurando inimigos.
    /// Escuta exclusivamente a CentralDeAvisos e só exibe seu alcance quando selecionada via evento.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class Torre : MonoBehaviour
    {
        [Header("Identidade (Personagem)")]
        [SerializeField] private string nomePersonagem = "Guardião";
        [SerializeField] private int custoOuro = 50;
        [SerializeField] private Color corBase = new Color(0.22f, 0.56f, 0.94f, 1f);
        [SerializeField] private Color corAtirando = new Color(0.35f, 0.78f, 1.0f, 1f);

        [Header("Atributos de Combate")]
        [SerializeField] private float alcance = 3.2f;
        [SerializeField] private float intervaloDisparo = 0.65f;
        [SerializeField] private int danoPorTiro = 15;
        [SerializeField] private float velocidadeProjetil = 12f;
        [SerializeField] private Projetil prefabProjetil;

        private readonly List<Inimigo> _alvosNoAlcance = new List<Inimigo>();
        private Coroutine _rotinaDisparo;
        private float _proximoDisparoPermitido;
        private bool _jogoAtivo = true;

        private SpriteRenderer _renderer;
        private GameObject _indicadorAlcanceObj;

        public string NomePersonagem => nomePersonagem;
        public int CustoOuro => custoOuro;
        public Color CorBase => corBase;
        public float Alcance => alcance;
        public float IntervaloDisparo => intervaloDisparo;
        public int DanoPorTiro => danoPorTiro;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer.sprite == null)
                _renderer.sprite = FabricaSprites.Quadrado;
            _renderer.color = corBase;
            _renderer.sortingOrder = 5;

            var col = GetComponent<BoxCollider2D>();
            col.size = Vector2.one;
            col.isTrigger = true;

            GarantirVisualAlcance();
            GarantirSensorDeAlcance();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoEntrouNoAlcance += AoInimigoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSaiuDoAlcance += AoInimigoSaiuDoAlcance;
            CentralDeAvisos.OnInimigoMorreu += AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnTorreSelecionada += AoTorreSelecionada;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoEntrouNoAlcance -= AoInimigoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSaiuDoAlcance -= AoInimigoSaiuDoAlcance;
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnTorreSelecionada -= AoTorreSelecionada;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            PararCicloSeNecessario();
        }

        private void GarantirSensorDeAlcance()
        {
            Transform existente = transform.Find("SensorDeAlcance");
            GameObject sensorObj = existente != null ? existente.gameObject : new GameObject("SensorDeAlcance");
            sensorObj.transform.SetParent(transform, false);
            sensorObj.transform.localPosition = Vector3.zero;
            sensorObj.transform.localScale = Vector3.one;

            var sensor = sensorObj.GetComponent<SensorDeAlcance>();
            if (sensor == null)
                sensor = sensorObj.AddComponent<SensorDeAlcance>();
            sensor.Configurar(this, alcance);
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

            // Começa oculto: só aparece quando o jogador clicar nesta torre
            _indicadorAlcanceObj.SetActive(false);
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

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoAtivo = false;
            _alvosNoAlcance.Clear();
            PararCicloSeNecessario();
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
            if (_rotinaDisparo == null && _jogoAtivo && _alvosNoAlcance.Count > 0)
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

            if (_renderer != null)
                _renderer.color = corBase;
        }

        private IEnumerator CicloDeDisparo()
        {
            var espera = new WaitForSeconds(intervaloDisparo);

            while (_jogoAtivo && _alvosNoAlcance.Count > 0)
            {
                float restanteCooldown = _proximoDisparoPermitido - Time.time;
                if (restanteCooldown > 0f)
                    yield return new WaitForSeconds(restanteCooldown);

                if (!_jogoAtivo || _alvosNoAlcance.Count == 0)
                    break;

                Inimigo alvo = SelecionarAlvoMaisAvancado();
                if (alvo == null)
                {
                    _alvosNoAlcance.Clear();
                    break;
                }

                DispararEm(alvo);
                _proximoDisparoPermitido = Time.time + intervaloDisparo;
                yield return espera;
            }

            _rotinaDisparo = null;
            if (_renderer != null)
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

            projetil.Configurar(alvo, danoPorTiro, velocidadeProjetil);
            CentralDeAvisos.AvisarTorreDisparou(this, alvo);
        }
    }
}
