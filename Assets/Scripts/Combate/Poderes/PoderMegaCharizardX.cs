using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Chama Azul: Cada ataque queima o alvo por 2s. Se ele morrer queimando, explode e atinge quem estiver perto.
    /// </summary>
    public class PoderMegaCharizardX : PoderPersonagem
    {
        private readonly HashSet<Inimigo> _queimando = new HashSet<Inimigo>();

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_queimando.Add(alvo))
                StartCoroutine(QueimarAzul(alvo));
        }

        private IEnumerator QueimarAzul(Inimigo alvo)
        {
            yield return Queimar(alvo, 4, 0.12f);
            _queimando.Remove(alvo);
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (inimigo == null || !_queimando.Remove(inimigo)) return;
            Anunciar();
            foreach (var x in Perto(inimigo.transform.position, 1.5f))
                Ferir(x, Dano(0.6f));
        }
        private IEnumerator Queimar(Inimigo alvo, int ticks, float mult)
        {
            var espera = new WaitForSeconds(0.5f);
            for (int k = 0; k < ticks && jogoAtivo; k++)
            {
                yield return espera;
                if (alvo == null || !alvo.EstaVivo) yield break;
                Ferir(alvo, Dano(mult));
            }
        }
    }
}
