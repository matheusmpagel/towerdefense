using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Animação procedural opcional de idle (respiração/balanço 2D) e reação de golpe ao atacar.
    /// Escuta CentralDeAvisos.OnTorreDisparou para virar na direção do inimigo e dar um impulso de ataque.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AnimacaoIdlePersonagem : MonoBehaviour
    {
        [Header("Animação Idle")]
        [SerializeField] private bool animarIdle = false;
        [SerializeField] private float velocidadeRespiracao = 3.4f;
        [SerializeField] private float amplitudeVertical = 0.045f;
        [SerializeField] private float amplitudeBalancoGraus = 2.8f;

        [Header("Reação de Ataque")]
        [SerializeField] private bool spriteOlhaParaEsquerda = true;
        [SerializeField] private float forcaAvancoAtaque = 0.22f;
        [SerializeField] private float velocidadeRetornoAtaque = 9f;

        private Torre _torre;
        private SpriteRenderer _renderer;
        private Transform _indicadorAlcance;
        private Transform _sensorDeAlcance;
        private Vector3 _posicaoBase;
        private Vector3 _deslocamentoAtaque;
        private float _faseAleatoria;
        private float _tempoAtaque;
        private bool _emAnimacaoAtaque;

        private void Awake()
        {
            _torre = GetComponent<Torre>();
            _renderer = GetComponent<SpriteRenderer>();
            _posicaoBase = transform.position;
            _faseAleatoria = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Start()
        {
            _posicaoBase = transform.position;
            _indicadorAlcance = transform.Find("IndicadorAlcance");
            _sensorDeAlcance = transform.Find("SensorDeAlcance");
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnTorreDisparou += AoTorreDisparou;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnTorreDisparou -= AoTorreDisparou;
        }

        private void Update()
        {
            if (!animarIdle && !_emAnimacaoAtaque)
                return;

            float offsetY = 0f;
            float anguloIdle = 0f;
            if (animarIdle)
            {
                float t = Time.time * velocidadeRespiracao + _faseAleatoria;
                offsetY = Mathf.Sin(t) * amplitudeVertical;
                anguloIdle = Mathf.Sin(t * 0.5f) * amplitudeBalancoGraus;
            }

            if (_tempoAtaque > 0f)
            {
                _tempoAtaque = Mathf.Max(0f, _tempoAtaque - Time.deltaTime * velocidadeRetornoAtaque);
            }

            Vector3 impulso = _deslocamentoAtaque * _tempoAtaque;
            transform.position = _posicaoBase + new Vector3(impulso.x, offsetY + impulso.y, 0f);

            float direcaoGolpe = (_renderer != null && _renderer.flipX) ? -1f : 1f;
            float anguloAtaque = _tempoAtaque * 14f * direcaoGolpe;
            transform.rotation = Quaternion.Euler(0f, 0f, anguloIdle + anguloAtaque);

            ManterAlcanceEstatico();

            if (_tempoAtaque <= 0f)
                _emAnimacaoAtaque = false;
        }

        private void ManterAlcanceEstatico()
        {
            if (_indicadorAlcance == null)
                _indicadorAlcance = transform.Find("IndicadorAlcance");
            if (_indicadorAlcance != null)
                _indicadorAlcance.SetPositionAndRotation(_posicaoBase, Quaternion.identity);

            if (_sensorDeAlcance == null)
                _sensorDeAlcance = transform.Find("SensorDeAlcance");
            if (_sensorDeAlcance != null)
                _sensorDeAlcance.SetPositionAndRotation(_posicaoBase, Quaternion.identity);
        }

        private void AoTorreDisparou(Torre torre, Inimigo alvo)
        {
            if (_torre == null || torre != _torre || alvo == null)
                return;

            Vector3 direcao = alvo.transform.position - _posicaoBase;
            if (_renderer != null && Mathf.Abs(direcao.x) > 0.05f)
            {
                bool alvoADireita = direcao.x > 0f;
                _renderer.flipX = spriteOlhaParaEsquerda ? alvoADireita : !alvoADireita;
            }

            _deslocamentoAtaque = direcao.normalized * forcaAvancoAtaque;
            _tempoAtaque = 1f;
            _emAnimacaoAtaque = true;
        }
    }
}
