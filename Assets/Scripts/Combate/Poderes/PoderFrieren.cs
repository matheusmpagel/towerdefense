using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Mana Escondida: Esconde a mana: o primeiro ataque de cada onda causa dano 4x. A cada 3 ataques, Zoltraak extra (dano 3x contra Boss, como caçadora de demônios).
    /// </summary>
    public class PoderFrieren : PoderPersonagem
    {
        private bool _manaEscondida = true;

        protected override void AoOndaIniciada(int numero, int total)
        {
            _manaEscondida = true;
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, 3))
                Ferir(alvo, Dano(alvo.EhBoss ? 3f : 1.5f));

            if (SegundoPoderDesbloqueado && _manaEscondida)
            {
                _manaEscondida = false;
                Anunciar();
                Ferir(alvo, Dano(4f));
            }
        }
    }
}
