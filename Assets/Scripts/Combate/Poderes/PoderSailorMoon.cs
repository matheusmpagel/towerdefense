using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Moon Healing Escalation: Purifica na hora inimigos comuns com menos de 30% de vida. A cada 5 purificados, ganha 10 de ouro.
    /// </summary>
    public class PoderSailorMoon : PoderPersonagem
    {
        private int _purificados;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (alvo.EhBoss || alvo.EhCriaturaForte || FracaoVida(alvo) > 0.3f) return;
            Executar(alvo);
            _purificados++;
            if (!SegundoPoderDesbloqueado || !CadaN(_purificados, 5)) return;
            Anunciar();
            GanharOuro(10);
        }
    }
}
