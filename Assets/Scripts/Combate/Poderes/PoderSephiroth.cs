using System.Collections;
using UnityEngine;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Sephiroth (Final Fantasy VII) — Anjo de Uma Asa & Supernova (Elemento Duplo: Luz + Escuridão):
    /// [Upg 1] Octaslash: a cada 5 ataques, desfere 4 cortes rápidos de Luz e Trevas (0,9x cada), saltando para o próximo alvo se cair.
    /// [Upg 3] Supernova: a cada 15 ataques, colapsa o vazio sobre todos os inimigos no alcance causando 3,8x dano e 45% de lentidão por 3s.
    /// </summary>
    public class PoderSephiroth : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            // [Upg 3] Supernova a cada 15 ataques
            if (SegundoPoderDesbloqueado && CadaN(disparos, 15))
            {
                Anunciar();
                var todos = InimigosNoAlcance();
                int danoSupernova = Dano(3.8f);
                for (int i = 0; i < todos.Count; i++)
                {
                    Inimigo inimigo = todos[i];
                    if (inimigo == null || !inimigo.EstaVivo) continue;
                    Ferir(inimigo, danoSupernova);
                    Lentidao(inimigo, 0.55f, 3.0f);
                }
                return;
            }

            // [Upg 1] Octaslash a cada 5 ataques
            if (CadaN(disparos, 5))
            {
                Anunciar();
                StartCoroutine(ExecutarOctaslash(alvo));
            }
        }

        private IEnumerator ExecutarOctaslash(Inimigo alvoInicial)
        {
            Inimigo atual = alvoInicial;
            int danoCorte = Dano(0.90f);

            for (int i = 0; i < 4; i++)
            {
                if (!jogoAtivo) yield break;

                if (atual == null || !atual.EstaVivo)
                    atual = MaisAvancado(InimigosNoAlcance());
                if (atual == null)
                    yield break;

                Ferir(atual, danoCorte);
                yield return new WaitForSeconds(0.11f);
            }
        }
    }
}
