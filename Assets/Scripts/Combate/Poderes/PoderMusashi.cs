using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Niten Ichi-ryu: Duas espadas: todo ataque golpeia o alvo uma segunda vez. Livro dos Cinco Anéis: +2 de dano a cada onda sobrevivida.
    /// </summary>
    public class PoderMusashi : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            Ferir(alvo, Dano(0.6f));
        }

        protected override void AoOndaIniciada(int numero, int total)
        {
            if (!SegundoPoderDesbloqueado || numero <= 1) return;
            torre.AumentarDano(2);
            Anunciar();
        }
    }
}
