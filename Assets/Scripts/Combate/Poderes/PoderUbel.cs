using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Corte Imaginário: Corta o que acredita que pode cortar: dano 3x extra em inimigos comuns, nenhum dano extra em Boss e criaturas fortes.
    /// </summary>
    public class PoderUbel : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (alvo.EhBoss || alvo.EhCriaturaForte) return;
            Ferir(alvo, Dano(3f));
            if (CadaN(disparos, 10)) Anunciar();
        }
    }
}
