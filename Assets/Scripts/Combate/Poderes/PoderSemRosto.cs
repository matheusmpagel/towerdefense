using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Devorar: Cada abate é devorado: +1 de dano (até +30). A cada 5 abates, cospe 5 de ouro.
    /// </summary>
    public class PoderSemRosto : PoderPersonagem
    {
        private int _bonus;

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (_bonus < 30)
            {
                _bonus++;
                torre.AumentarDano(1);
            }
            if (!SegundoPoderDesbloqueado || !CadaN(abates, 5)) return;
            Anunciar();
            GanharOuro(5);
        }
    }
}
