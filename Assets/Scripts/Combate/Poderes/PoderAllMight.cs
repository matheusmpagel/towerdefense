using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// United States of Smash: Uma vez por onda, guarda o golpe para o inimigo com mais vida no alcance (Boss ou alguém resistente) e causa dano 8x.
    /// </summary>
    public class PoderAllMight : PoderPersonagem
    {
        private bool _usadoNaOnda;

        protected override void AoOndaIniciada(int numero, int total)
        {
            _usadoNaOnda = false;
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_usadoNaOnda) return;
            var forte = MaisForte(InimigosNoAlcance());
            if (forte == null) return;
            if (!forte.EhBoss && forte.VidaAtual < torre.DanoPorTiro * 4) return;
            _usadoNaOnda = true;
            Anunciar();
            Ferir(forte, Dano(8f));
        }
    }
}
