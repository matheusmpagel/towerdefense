using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Judgment Cut End: A cada 12 ataques, para por meio segundo e corta todos no alcance (dano 2x). Depois de cada uso fica mais forte: +2 de dano.
    /// </summary>
    public class PoderVergil : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, 12)) StartCoroutine(Corte());
        }

        private IEnumerator Corte()
        {
            Anunciar();
            yield return new WaitForSeconds(0.5f);
            if (!jogoAtivo) yield break;
            foreach (var x in InimigosNoAlcance())
                Ferir(x, Dano(2f));
            torre.AumentarDano(2);
        }
    }
}
