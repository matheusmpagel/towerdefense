using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Geass: A cada 12 ataques dá uma ordem ao inimigo mais avançado: se for comum, morre; se for Boss ou criatura forte, fica parado por 3s.
    /// </summary>
    public class PoderLelouch : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 12)) return;
            var lider = MaisAvancado(InimigosNoAlcance());
            if (lider == null) return;
            Anunciar();
            if (lider.EhBoss || lider.EhCriaturaForte) Parar(lider, 3f);
            else Executar(lider);
        }
    }
}
