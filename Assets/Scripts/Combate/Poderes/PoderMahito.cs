using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Expansão de Domínio: A cada 20 ataques, Autoencarnação da Perfeição: todos os inimigos comuns no alcance perdem 10% da vida máxima. A cada 4 abates, +1 de dano (até +10).
    /// </summary>
    public class PoderMahito : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 20)) return;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                if (!Resistente(x)) Ferir(x, Mathf.Max(1, x.VidaMaximaEfetiva / 10));
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (CadaN(abates, 4) && abates <= 40) torre.AumentarDano(1);
        }
    }
}
