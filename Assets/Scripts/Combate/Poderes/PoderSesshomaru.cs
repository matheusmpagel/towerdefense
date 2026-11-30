using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Bakusaiga: A cada 6 ataques, golpe de dano 2,5x que destrói em volta: quem estiver perto do alvo leva dano também.
    /// </summary>
    public class PoderSesshomaru : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 6)) return;
            Anunciar();
            Vector3 centro = alvo.transform.position;
            Ferir(alvo, Dano(2.5f));
            foreach (var x in Perto(centro, 1.5f))
                if (x != alvo) Ferir(x, Dano(0.8f));
        }
    }
}
