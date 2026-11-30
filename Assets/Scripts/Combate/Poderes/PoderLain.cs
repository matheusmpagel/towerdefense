using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Erase: Uma vez por partida, quando houver 5 ou mais inimigos no alcance, apaga todos os inimigos comuns de uma vez (Boss e criaturas fortes resistem).
    /// </summary>
    public class PoderLain : PoderPersonagem
    {
        private bool _usado;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_usado) return;
            var inimigos = InimigosNoAlcance();
            if (inimigos.Count < 5) return;
            _usado = true;
            Anunciar();
            foreach (var x in inimigos)
                if (!Resistente(x)) Executar(x);
        }
    }
}
