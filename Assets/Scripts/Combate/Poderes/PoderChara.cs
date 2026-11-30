using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Determinação: A cada 30 ataques, teleporta atrás do inimigo comum com mais vida no alcance e causa 999999 de dano (não funciona em Boss nem criatura forte).
    /// </summary>
    public class PoderChara : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 30)) return;
            var comuns = InimigosNoAlcance();
            comuns.RemoveAll(Resistente);
            var forte = MaisForte(comuns);
            if (forte == null) return;
            Anunciar();
            Ferir(forte, 999999);
        }
    }
}
