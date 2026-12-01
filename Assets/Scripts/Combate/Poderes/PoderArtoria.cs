using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Excalibur: O primeiro ataque de cada onda é a Excalibur: dano 3x em todos no alcance. Avalon: uma vez por partida, quando a base é atingida, cura 2.
    /// </summary>
    public class PoderArtoria : PoderPersonagem
    {
        private bool _excaliburPronta = true;
        private bool _avalonUsada;

        protected override void AoOndaIniciada(int numero, int total)
        {
            _excaliburPronta = true;
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!_excaliburPronta) return;
            _excaliburPronta = false;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                Ferir(x, Dano(3f));
        }

        protected override void AoBaseAtingida(int dano)
        {
            if (!SegundoPoderDesbloqueado || _avalonUsada) return;
            _avalonUsada = true;
            CentralDeAvisos.AvisarPoderAtivado(torre, "Avalon");
            CurarBase(2);
        }
    }
}
