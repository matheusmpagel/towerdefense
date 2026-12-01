using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Maremoto: A cada 5 ataques, onda em todos no alcance que deixa lentos. Senhor dos Mares: +1 de dano a cada onda vencida.
    /// </summary>
    public class PoderPoseidon : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!SegundoPoderDesbloqueado || !CadaN(disparos, 5)) return;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
            {
                Ferir(x, Dano(0.6f));
                Lentidao(x, 0.5f, 2f);
            }
        }

        protected override void AoOndaIniciada(int numero, int total)
        {
            if (numero > 1) torre.AumentarDano(1);
        }
    }
}
