using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Fogo de Raposa: Uma chama de raposa gira em volta: a cada ataque, atinge 1 inimigo aleatório e os deixam queimando.
    /// </summary>
    public class PoderTomoe : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            var inimigos = InimigosNoAlcance();
            for (int k = 0; k < 1 && inimigos.Count > 0; k++)
            {
                var x = Aleatorio(inimigos);
                Ferir(x, Dano(0.25f));
                StartCoroutine(Queimar(x, 2, 0.1f));
            }
            if (CadaN(disparos, 12)) Anunciar();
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
