using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Estratagemas: A cada 8 ataques chama um estratagema, em rodízio: Orbital 380mm (dano 3x em todos), Napalm (queima todos) e Reabastecimento (+15 de ouro).
    /// </summary>
    public class PoderHelldiver : PoderPersonagem
    {
        private int _estrategema;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 8)) return;
            _estrategema = (_estrategema + 1) % 3;
            var inimigos = InimigosNoAlcance();
            switch (_estrategema)
            {
                case 1:
                    CentralDeAvisos.AvisarPoderAtivado(torre, "Orbital 380mm");
                    foreach (var x in inimigos) Ferir(x, Dano(3f));
                    break;
                case 2:
                    CentralDeAvisos.AvisarPoderAtivado(torre, "Ataque de Napalm");
                    foreach (var x in inimigos) StartCoroutine(Queimar(x, 4, 0.3f));
                    break;
                default:
                    CentralDeAvisos.AvisarPoderAtivado(torre, "Reabastecimento");
                    GanharOuro(15);
                    break;
            }
        }
        private IEnumerator Queimar(Inimigo alvo, int ticks, float mult)
        {
            var espera = new WaitForSeconds(0.5f);
            for (int k = 0; k < ticks && jogoAtivo; k++)
            {
                yield return espera;
                if (alvo == null || !alvo.EstaVivo) yield break;
                Ferir(alvo, Dano(mult));
            }
        }
    }
}
