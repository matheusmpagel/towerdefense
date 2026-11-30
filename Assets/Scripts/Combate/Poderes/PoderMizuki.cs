using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Veneno da Serpente Branca: Cada ataque envenena o alvo (5 ticks de dano) e o deixa um pouco lento.
    /// </summary>
    public class PoderMizuki : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            StartCoroutine(Queimar(alvo, 5, 0.15f));
            Lentidao(alvo, 0.8f, 2.5f);
            if (CadaN(disparos, 15)) Anunciar();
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
