using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Time Pokémon: Reveza os pokémons a cada ataque: Pikachu (choque que paralisa), Charizard (queimadura) e Blastoise (jato que deixa lentos em volta).
    /// </summary>
    public class PoderRed : PoderPersonagem
    {
        private int _pokemon;

        protected override void AoDisparar(Inimigo alvo)
        {
            _pokemon = (_pokemon + 1) % 3;
            switch (_pokemon)
            {
                case 0:
                    Ferir(alvo, Dano(0.5f));
                    Parar(alvo, 0.3f);
                    break;
                case 1:
                    StartCoroutine(Queimar(alvo, 3, 0.25f));
                    break;
                default:
                    foreach (var x in Perto(alvo.transform.position, 1.2f))
                        Lentidao(x, 0.5f, 1.5f);
                    break;
            }
            if (CadaN(disparos, 12)) Anunciar();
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
