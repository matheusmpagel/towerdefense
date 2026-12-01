using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Expansão de Domínio: A cada 20 ataques, Autoencarnação da Perfeição: todos os inimigos comuns no alcance perdem 15% da vida máxima. A cada 4 abates, +1 de dano.
    /// </summary>
    public class PoderMahito : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!SegundoPoderDesbloqueado || !CadaN(disparos, 20)) return;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                if (!x.EhBoss && !x.EhCriaturaForte) Ferir(x, Mathf.Max(1, x.VidaMaximaEfetiva * 15 / 100));
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (CadaN(abates, 4)) torre.AumentarDano(1);
        }
    }
}
