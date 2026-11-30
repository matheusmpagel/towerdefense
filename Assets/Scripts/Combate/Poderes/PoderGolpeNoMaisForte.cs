using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// De tempos em tempos, golpe absurdo no inimigo com mais vida no alcance.
    /// </summary>
    public class PoderGolpeNoMaisForte : PoderPersonagem
    {
        [SerializeField] private int cadaNDisparos = 20;
        [SerializeField] private int dano = 999999;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, cadaNDisparos))
                return;

            Inimigo maisForte = null;
            foreach (var inimigo in InimigosNoAlcance())
            {
                if (maisForte == null || inimigo.VidaAtual > maisForte.VidaAtual)
                    maisForte = inimigo;
            }

            if (maisForte == null) return;
            Anunciar();
            Ferir(maisForte, dano);
        }
    }
}
