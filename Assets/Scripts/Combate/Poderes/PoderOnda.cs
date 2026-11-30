using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Onda em área. A cada N disparos atinge todos no alcance e os deixa lentos.
    /// </summary>
    public class PoderOnda : PoderPersonagem
    {
        [SerializeField] protected int cadaNDisparos = 4;
        [SerializeField] protected float multiplicadorDano = 0.6f;
        [SerializeField] protected float fatorLentidao = 0.5f;
        [SerializeField] protected float duracaoLentidao = 2f;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, cadaNDisparos))
                return;

            Anunciar();
            foreach (var inimigo in InimigosNoAlcance())
            {
                if (multiplicadorDano > 0f)
                    Ferir(inimigo, Dano(multiplicadorDano));
                if (inimigo != null && inimigo.EstaVivo && fatorLentidao < 1f)
                    inimigo.AplicarLentidao(fatorLentidao, duracaoLentidao);
            }
        }
    }
}
