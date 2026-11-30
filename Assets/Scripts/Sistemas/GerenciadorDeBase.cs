using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Gerencia a vida da base de forma 100% orientada a eventos.
    /// Não possui Update(): escuta OnInimigoChegouNaBase e declara derrota se a vida zerar.
    /// </summary>
    public class GerenciadorDeBase : MonoBehaviour
    {
        [SerializeField] private int vidaMaxima = 10;

        private int _vidaAtual;
        private bool _encerrado;

        private void Awake()
        {
            _vidaAtual = vidaMaxima;
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        private void Start()
        {
            CentralDeAvisos.AvisarVidaBaseAlterada(_vidaAtual, vidaMaxima);
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int danoNaBase)
        {
            if (_encerrado) return;

            if (inimigo != null && inimigo.DerrotaImediataNaBase)
                _vidaAtual = 0;
            else
                _vidaAtual = Mathf.Max(0, _vidaAtual - danoNaBase);

            CentralDeAvisos.AvisarVidaBaseAlterada(_vidaAtual, vidaMaxima);

            if (_vidaAtual <= 0)
            {
                _encerrado = true;
                CentralDeAvisos.AvisarJogoEncerrado(false);
            }
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _encerrado = true;
        }
    }
}
