using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Niten Ichi-ryu: Duas espadas: todo ataque golpeia o alvo uma segunda vez (40% do dano). Livro dos Cinco Anéis: +1 de dano a cada onda sobrevivida.
    /// </summary>
    public class PoderMusashi : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            Ferir(alvo, Dano(0.4f));
        }

        protected override void AoOndaIniciada(int numero, int total)
        {
            if (numero <= 1) return;
            torre.AumentarDano(1);
            Anunciar();
        }
    }
}
