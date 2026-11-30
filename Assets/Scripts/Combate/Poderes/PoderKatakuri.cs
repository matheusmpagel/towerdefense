using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Observação do Futuro: Prevê quem vai chegar primeiro: a cada 6 ataques, prende no mochi o inimigo mais avançado por 2s e causa dano dobrado.
    /// </summary>
    public class PoderKatakuri : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 6)) return;
            var lider = MaisAvancado(InimigosNoAlcance());
            if (lider == null) return;
            Anunciar();
            Parar(lider, 2f);
            Ferir(lider, Dano(2f));
        }
    }
}
