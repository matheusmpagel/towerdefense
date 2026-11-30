using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Determinação: A cada 20 ataques, teleporta atrás do inimigo com mais vida no alcance e causa 999999 de dano.
    /// </summary>
    public class PoderChara : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 20)) return;
            var forte = MaisForte(InimigosNoAlcance());
            if (forte == null) return;
            Anunciar();
            Ferir(forte, 999999);
        }
    }
}
