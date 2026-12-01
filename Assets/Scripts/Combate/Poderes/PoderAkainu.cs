using System.Collections;
using UnityEngine;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Akainu (One Piece) — Magu Magu no Mi: Ryusei Kazan:
    /// [Upg 1] Poça de Magma: cada ataque queima o alvo (3 ticks) e reduz sua velocidade em 25% por 2s; +30% de dano em alvos com menos de 50% de vida.
    /// [Upg 3] Ryusei Kazan: a cada 8 ataques, 4 meteoros de magma caem em inimigos do alcance causando 2,2x dano em área (raio 2.2) cada.
    /// </summary>
    public class PoderAkainu : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            // [Upg 1] Queimadura + lentidão + Fúria Vulcânica (<50% HP)
            Lentidao(alvo, 0.75f, 2.0f);
            if (FracaoVida(alvo) < 0.50f)
                Ferir(alvo, Dano(0.30f));

            StartCoroutine(Queimar(alvo));

            // [Upg 3] Chuva de Meteoros de Magma (Ryusei Kazan)
            if (SegundoPoderDesbloqueado && CadaN(disparos, 8))
            {
                Anunciar();
                StartCoroutine(ChuvaDeMeteoros());
            }
        }

        private IEnumerator Queimar(Inimigo alvo)
        {
            int danoTick = Dano(0.22f);
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.65f);
                if (!jogoAtivo || alvo == null || !alvo.EstaVivo)
                    yield break;
                Ferir(alvo, danoTick);
            }
        }

        private IEnumerator ChuvaDeMeteoros()
        {
            int danoMeteoro = Dano(2.2f);
            for (int i = 0; i < 4; i++)
            {
                if (!jogoAtivo) yield break;

                var lista = InimigosNoAlcance();
                Inimigo alvoMeteoro = Aleatorio(lista);
                if (alvoMeteoro != null && alvoMeteoro.EstaVivo)
                {
                    Vector3 centro = alvoMeteoro.transform.position;
                    foreach (var x in Perto(centro, 2.2f))
                    {
                        Ferir(x, danoMeteoro);
                        Lentidao(x, 0.70f, 1.5f);
                    }
                }

                yield return new WaitForSeconds(0.20f);
            }
        }
    }
}
