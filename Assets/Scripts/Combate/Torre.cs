using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Torre única do jogo (representada por um quadrado).
    /// REGRA DE OURO: Não possui Update() nem faz polling procurando inimigos.
    /// Escuta exclusivamente a CentralDeAvisos e só ativa sua coroutine de disparo
    /// enquanto houver alvos registrados pelos eventos de alcance.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Torre : MonoBehaviour
    {
        [Header("Atributos")]
        [SerializeField] private float alcance = 2.8f;
        [SerializeField] private float intervaloDisparo = 0.65f;
        [SerializeField] private int danoPorTiro = 15;
        [SerializeField] private float velocidadeProjetil = 10f;

        private readonly List<Inimigo> _alvosNoAlcance = new List<Inimigo>();
        private Coroutine _rotinaDisparo;
        private float _proximoDisparoPermitido;
        private bool _jogoAtivo = true;

        private SpriteRenderer _renderer;
        private Color _corBase = new Color(0.22f, 0.56f, 0.94f, 1f);
        private Color _corAtirando = new Color(0.35f, 0.78f, 1.0f, 1f);

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _renderer.sprite = FabricaSprites.Quadrado;
            _renderer.color = _corBase;
            _renderer.sortingOrder = 5;

            CriarVisualAlcance();
            CriarSensorDeAlcance();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoEntrouNoAlcance += AoInimigoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSaiuDoAlcance += AoInimigoSaiuDoAlcance;
            CentralDeAvisos.OnInimigoMorreu += AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoEntrouNoAlcance -= AoInimigoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSaiuDoAlcance -= AoInimigoSaiuDoAlcance;
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            PararCicloSeNecessario();
        }

        private void CriarSensorDeAlcance()
        {
            var sensorObj = new GameObject("SensorDeAlcance");
            sensorObj.transform.SetParent(transform, false);
            sensorObj.transform.localPosition = Vector3.zero;
            sensorObj.transform.localScale = Vector3.one;

            var sensor = sensorObj.AddComponent<SensorDeAlcance>();
            sensor.Configurar(this, alcance);
        }

        private void CriarVisualAlcance()
        {
            var anelObj = new GameObject("IndicadorAlcance");
            anelObj.transform.SetParent(transform, false);
            anelObj.transform.localPosition = Vector3.zero;
            anelObj.transform.localScale = new Vector3(alcance, alcance, 1f);

            var anelSr = anelObj.AddComponent<SpriteRenderer>();
            anelSr.sprite = FabricaSprites.AnelAlcance;
            anelSr.color = new Color(0.35f, 0.75f, 1f, 0.45f);
            anelSr.sortingOrder = 2;
        }

        // --- Reações aos eventos da Central de Avisos ---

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
                _renderer.color = _corBase;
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
                _renderer.color = _corBase;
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
                _renderer.color = _corAtirando;

            var projObj = new GameObject("Projetil");
            projObj.transform.position = transform.position;
            projObj.transform.localScale = new Vector3(0.22f, 0.22f, 1f);

            var projetil = projObj.AddComponent<Projetil>();
            projetil.Configurar(alvo, danoPorTiro, velocidadeProjetil);

            CentralDeAvisos.AvisarTorreDisparou(this, alvo);
        }
    }
}
