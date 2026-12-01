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
            CentralDeAvisos.OnPosInimigoChegouNaBase += AoPosInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
            CentralDeAvisos.OnBaseCurada += AoBaseCurada;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnPosInimigoChegouNaBase -= AoPosInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            CentralDeAvisos.OnBaseCurada -= AoBaseCurada;
        }

        private void Start()
        {
            CentralDeAvisos.AvisarVidaBaseAlterada(_vidaAtual, vidaMaxima);
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int danoNaBase)
        {
            if (_encerrado) return;

            if (inimigo != null && inimigo.DerrotaImediataNaBase)
            {
                _vidaAtual = 0;
                CentralDeAvisos.AvisarVidaBaseAlterada(_vidaAtual, vidaMaxima);
                _encerrado = true;
                CentralDeAvisos.AvisarJogoEncerrado(false);
                return;
            }

            _vidaAtual = Mathf.Max(0, _vidaAtual - danoNaBase);
            CentralDeAvisos.AvisarVidaBaseAlterada(_vidaAtual, vidaMaxima);
        }

        /// <summary>
        /// Roda imediatamente após todos os ouvintes de OnInimigoChegouNaBase (permitindo que poderes reativos
        /// como Kirishima/Artoria/Madoka devolvam vida antes de declarar derrota em golpes não-Boss).
        /// </summary>
        private void AoPosInimigoChegouNaBase()
        {
            if (_encerrado) return;

            if (_vidaAtual <= 0)
            {
                _encerrado = true;
                CentralDeAvisos.AvisarJogoEncerrado(false);
            }
        }

        private void AoBaseCurada(int quantidade)
        {
            if (_encerrado || quantidade <= 0) return;

            _vidaAtual = Mathf.Min(vidaMaxima, _vidaAtual + quantidade);
            CentralDeAvisos.AvisarVidaBaseAlterada(_vidaAtual, vidaMaxima);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _encerrado = true;
        }
    }
}
