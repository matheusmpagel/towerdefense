using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Piscar: A cada 5 ataques, quando ninguém está olhando, quebra o pescoço do inimigo comum mais avançado.
    /// </summary>
    public class PoderScp173 : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 5)) return;
            var lider = MaisAvancado(InimigosNoAlcance());
            if (lider == null || lider.EhBoss) return;
            Anunciar();
            Executar(lider);
        }
    }
}
