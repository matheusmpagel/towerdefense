using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Lei dos Ciclos: Flechas que também acertam um segundo inimigo. Uma vez por partida, depois de a base ser atingida 3 vezes, cura 3 e purifica todos os inimigos comuns no alcance.
    /// </summary>
    public class PoderMadoka : PoderPersonagem
    {
        private int _golpesNaBase;
        private bool _usada;

        protected override void AoDisparar(Inimigo alvo)
        {
            foreach (var x in InimigosNoAlcance())
            {
                if (x == alvo) continue;
                Ferir(x, Dano(0.5f));
                break;
            }
        }

        protected override void AoBaseAtingida(int dano)
        {
            if (!SegundoPoderDesbloqueado) return;
            _golpesNaBase++;
            if (_usada || _golpesNaBase < 3) return;
            _usada = true;
            Anunciar();
            CurarBase(3);
            foreach (var x in InimigosNoAlcance())
                if (!x.EhBoss && !x.EhCriaturaForte) Executar(x);
        }
    }
}
