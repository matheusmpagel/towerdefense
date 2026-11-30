using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Senbonzakura Kageyoshi: A cada 4 ataques, mil pétalas cortam todos no alcance três vezes seguidas.
    /// </summary>
    public class PoderByakuya : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, 4)) StartCoroutine(Petalas());
        }

        private IEnumerator Petalas()
        {
            Anunciar();
            var espera = new WaitForSeconds(0.3f);
            for (int k = 0; k < 3 && jogoAtivo; k++)
            {
                foreach (var x in InimigosNoAlcance())
                    Ferir(x, Dano(0.3f));
                yield return espera;
            }
        }
    }
}
