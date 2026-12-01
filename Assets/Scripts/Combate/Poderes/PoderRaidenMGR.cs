using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Zandatsu: Quando o alvo fica abaixo de 30% de vida, corta e elimina na hora; os 3 ataques seguintes causam dano dobrado.
    /// </summary>
    public class PoderRaidenMGR : PoderPersonagem
    {
        private int _turbinados;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_turbinados > 0)
            {
                _turbinados--;
                Ferir(alvo, Dano(1f));
            }

            if (!alvo.EstaVivo || alvo.EhBoss || alvo.EhCriaturaForte || FracaoVida(alvo) > 0.3f) return;
            Anunciar();
            Executar(alvo);
            if (SegundoPoderDesbloqueado)
                _turbinados = 3;
        }
    }
}
