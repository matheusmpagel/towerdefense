using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Moon Healing Escalation: Purifica na hora inimigos comuns com menos de 20% de vida. A cada 5 purificados, ganha 10 de ouro.
    /// </summary>
    public class PoderSailorMoon : PoderPersonagem
    {
        private int _purificados;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (Resistente(alvo) || FracaoVida(alvo) > 0.2f) return;
            Executar(alvo);
            _purificados++;
            if (!CadaN(_purificados, 5)) return;
            Anunciar();
            GanharOuro(10);
        }
    }
}
