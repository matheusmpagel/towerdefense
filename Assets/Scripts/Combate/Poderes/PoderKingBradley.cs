using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Olho Supremo: Vê tudo: cada ataque também acerta o inimigo com menos vida no alcance (50% do dano). A cada 6 ataques, 4 cortes seguidos no alvo.
    /// </summary>
    public class PoderKingBradley : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            var fraco = MaisFraco(InimigosNoAlcance());
            if (fraco != null && fraco != alvo) Ferir(fraco, Dano(0.5f));

            if (!CadaN(disparos, 6)) return;
            Anunciar();
            for (int k = 0; k < 4; k++)
                Ferir(alvo, Dano(0.3f));
        }
    }
}
