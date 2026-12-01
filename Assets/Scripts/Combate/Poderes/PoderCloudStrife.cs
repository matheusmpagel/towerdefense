using System.Collections;
using UnityEngine;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Omnislash (Limit Break): Cada ataque enche 10% do Limit (e 25% quando a base é atingida).
    /// Em 100%, desfere 7 cortes rápidos de 0,8x de dano; se o alvo cair, salta para o inimigo mais avançado no alcance.
    /// </summary>
    public class PoderCloudStrife : PoderPersonagem
    {
        private int _limit;
        private bool _executando;

        protected override void OnDisable()
        {
            base.OnDisable();
            _executando = false;
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            CarregarLimit(10, alvo);
        }

        protected override void AoBaseAtingida(int dano)
        {
            CarregarLimit(25, MaisAvancado(InimigosNoAlcance()));
        }

        private void CarregarLimit(int quantidade, Inimigo alvoInicial)
        {
            if (_executando) return;

            _limit = Mathf.Min(100, _limit + quantidade);
            if (_limit < 100) return;

            Inimigo alvo = (alvoInicial != null && alvoInicial.EstaVivo)
                ? alvoInicial
                : MaisAvancado(InimigosNoAlcance());
            if (alvo == null) return;

            _limit = 0;
            StartCoroutine(ExecutarOmnislash(alvo));
        }

        private IEnumerator ExecutarOmnislash(Inimigo alvoAtual)
        {
            _executando = true;
            Anunciar();
            var espera = new WaitForSeconds(0.08f);

            for (int k = 0; k < 7 && jogoAtivo; k++)
            {
                if (alvoAtual == null || !alvoAtual.EstaVivo)
                {
                    alvoAtual = MaisAvancado(InimigosNoAlcance());
                    if (alvoAtual == null) break;
                }

                Ferir(alvoAtual, Dano(0.8f));
                yield return espera;
            }

            _executando = false;
        }
    }
}
