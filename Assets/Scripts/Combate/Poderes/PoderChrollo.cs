using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Indoor Fish: A cada 3 ataques solta um peixe de nen (até 3 ao mesmo tempo) que nada pela arena por 4s mordendo inimigos aleatórios.
    /// </summary>
    public class PoderChrollo : PoderPersonagem
    {
        private int _peixes;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_peixes < 3 && CadaN(disparos, 3)) StartCoroutine(Peixe());
        }

        private IEnumerator Peixe()
        {
            _peixes++;
            if (_peixes == 3) Anunciar();
            var espera = new WaitForSeconds(0.5f);
            for (int k = 0; k < 8 && jogoAtivo; k++)
            {
                yield return espera;
                var inimigos = InimigosNoAlcance();
                if (inimigos.Count > 0) Ferir(Aleatorio(inimigos), Dano(0.15f));
            }
            _peixes--;
        }
    }
}
