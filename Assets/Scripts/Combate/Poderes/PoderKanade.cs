using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Delay: Hand Sonic com Delay: meio segundo depois de cada golpe, uma imagem repete o ataque no mesmo alvo.
    /// </summary>
    public class PoderKanade : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            StartCoroutine(Eco(alvo));
            if (CadaN(disparos, 12)) Anunciar();
        }

        private IEnumerator Eco(Inimigo alvo)
        {
            yield return new WaitForSeconds(0.5f);
            if (jogoAtivo && alvo != null && alvo.EstaVivo)
                Ferir(alvo, Dano(0.8f));
        }
    }
}
