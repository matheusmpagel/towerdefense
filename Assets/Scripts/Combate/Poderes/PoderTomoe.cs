using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Fogo de Raposa: Duas chamas de raposa giram em volta: a cada ataque, atingem 2 inimigos aleatórios e os deixam queimando.
    /// </summary>
    public class PoderTomoe : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            var inimigos = InimigosNoAlcance();
            for (int k = 0; k < 2 && inimigos.Count > 0; k++)
            {
                var x = Aleatorio(inimigos);
                Ferir(x, Dano(0.35f));
                StartCoroutine(Queimar(x, 2, 0.2f));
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
