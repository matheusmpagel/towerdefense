using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Leque do Vento: A cada 8 ataques, um vendaval deixa todos no alcance lentos e 5 rajadas acertam inimigos aleatórios.
    /// </summary>
    public class PoderDivindadeDoVento : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 8)) return;
            Anunciar();
            var inimigos = InimigosNoAlcance();
            foreach (var x in inimigos)
                Lentidao(x, 0.6f, 2f);
            for (int k = 0; k < 5 && inimigos.Count > 0; k++)
                Ferir(Aleatorio(inimigos), Dano(0.6f));
        }
    }
}
