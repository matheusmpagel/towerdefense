using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Determinação: A cada 20 ataques, teleporta atrás do inimigo comum com mais vida no alcance e causa 999999 de dano (não afeta Bosses).
    /// </summary>
    public class PoderChara : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 20)) return;
            var candidatos = InimigosNoAlcance();
            candidatos.RemoveAll(x => x.EhBoss || x.EhCriaturaForte);
            var forte = MaisForte(candidatos);
            if (forte == null) return;
            Anunciar();
            Ferir(forte, 999999);
        }
    }
}
