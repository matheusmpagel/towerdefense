using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Projétil simples disparado pela torre.
    /// Escuta eventos de morte/chegada do alvo para se encerrar de forma limpa se o alvo sumir no trajeto.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Projetil : MonoBehaviour
    {
        [SerializeField] private Color corVisual = new Color(1.0f, 0.88f, 0.25f, 1f);

        private Inimigo _alvo;
        private int _dano;
        private float _velocidade;
        private bool _encerrado;

        private void Awake()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr.sprite == null)
                sr.sprite = FabricaSprites.Circulo;
            sr.color = corVisual;
            sr.sortingOrder = 12;
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoMorreu += AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        public void Configurar(Inimigo alvo, int dano, float velocidade)
        {
            _alvo = alvo;
            _dano = dano;
            _velocidade = velocidade;
            _encerrado = false;
        }

        private void Update()
        {
            if (_encerrado) return;

            if (_alvo == null || !_alvo.EstaVivo)
            {
                Encerrar();
                return;
            }

            Vector3 destino = _alvo.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, destino, _velocidade * Time.deltaTime);

            if (Vector3.SqrMagnitude(transform.position - destino) <= 0.04f)
            {
                _alvo.ReceberDano(_dano);
                Encerrar();
            }
        }

        private void AoInimigoMorreu(Inimigo inimigo, int recompensa)
        {
            if (inimigo == _alvo)
                Encerrar();
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int danoNaBase)
        {
            if (inimigo == _alvo)
                Encerrar();
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            Encerrar();
        }

        private void Encerrar()
        {
            if (_encerrado) return;
            _encerrado = true;
            Destroy(gameObject);
        }
    }
}
