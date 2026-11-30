using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Sequência rápida de golpes. A cada N disparos desfere vários golpes seguidos;
    /// se o alvo cair, passa para o próximo no alcance.
    /// </summary>
    public class PoderCombo : PoderPersonagem
    {
        [SerializeField] private int cadaNDisparos = 5;
        [SerializeField] private int golpes = 6;
        [SerializeField] private float intervaloEntreGolpes = 0.08f;
        [SerializeField] private float multiplicadorPorGolpe = 0.5f;

        private bool _emCombo;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!_emCombo && CadaN(disparos, cadaNDisparos))
                StartCoroutine(RotinaCombo(alvo));
        }

        private IEnumerator RotinaCombo(Inimigo alvo)
        {
            _emCombo = true;
            Anunciar();
            var espera = new WaitForSeconds(intervaloEntreGolpes);

            for (int i = 0; i < golpes && jogoAtivo; i++)
            {
                if (alvo == null || !alvo.EstaVivo)
                {
                    var restantes = InimigosNoAlcance();
                    if (restantes.Count == 0) break;
                    alvo = restantes[0];
                }

                Ferir(alvo, Dano(multiplicadorPorGolpe));
                yield return espera;
            }

            _emCombo = false;
        }
    }
}
