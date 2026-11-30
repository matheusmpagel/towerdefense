using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Alquimia das Chamas: Cada estalo explode em volta do alvo. Inútil na chuva: contra inimigos de Água a explosão quase não faz efeito.
    /// </summary>
    public class PoderRoyMustang : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            Vector3 centro = alvo.transform.position;
            bool chuva = alvo.TemElemento && alvo.ElementoAtual == Elemento.Agua;
            float mult = chuva ? 0.15f : 0.5f;
            foreach (var x in Perto(centro, 1.2f))
                if (x != alvo) Ferir(x, Dano(mult));
            if (CadaN(disparos, 10)) Anunciar();
        }
    }
}
