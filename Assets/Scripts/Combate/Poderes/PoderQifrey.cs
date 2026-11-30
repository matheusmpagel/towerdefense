using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Magia de Desenho: A cada 4 ataques desenha um glifo aleatório: gelo (para todos por 1s), fogo (dano em todos) ou vento (deixa todos lentos).
    /// </summary>
    public class PoderQifrey : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 4)) return;
            var inimigos = InimigosNoAlcance();
            switch (Random.Range(0, 3))
            {
                case 0:
                    CentralDeAvisos.AvisarPoderAtivado(torre, "Glifo de Gelo");
                    foreach (var x in inimigos) Parar(x, 1f);
                    break;
                case 1:
                    CentralDeAvisos.AvisarPoderAtivado(torre, "Glifo de Fogo");
                    foreach (var x in inimigos) Ferir(x, Dano(0.6f));
                    break;
                default:
                    CentralDeAvisos.AvisarPoderAtivado(torre, "Glifo de Vento");
                    foreach (var x in inimigos) Lentidao(x, 0.5f, 2f);
                    break;
            }
        }
    }
}
