using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Uma vez por partida, apaga todos os inimigos comuns no alcance quando houver muitos.
    /// </summary>
    public class PoderApagar : PoderPersonagem
    {
        [SerializeField] private int minimoDeInimigos = 5;

        private bool _usado;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_usado)
                return;

            var inimigos = InimigosNoAlcance();
            if (inimigos.Count < minimoDeInimigos)
                return;

            _usado = true;
            Anunciar();
            foreach (var inimigo in inimigos)
            {
                if (!inimigo.EhBoss)
                    Ferir(inimigo, inimigo.VidaAtual * 10 + 1);
            }
        }
    }
}
