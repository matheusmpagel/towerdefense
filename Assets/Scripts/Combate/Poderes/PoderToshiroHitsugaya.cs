using UnityEngine;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Toshiro Hitsugaya (Bleach) — Daiguren Hyorinmaru:
    /// [Upg 1] Nevasca de Hyorinmaru: a cada 4 ataques, atinge todos os inimigos no alcance (0,85x dano) e reduz a velocidade em 40% por 2,5s.
    /// [Upg 3] Zero Absoluto: a cada 12 ataques, congela completamente todos no alcance por 2,0s (0,8s em Bosses) e causa 2,5x de dano glacial.
    /// </summary>
    public class PoderToshiroHitsugaya : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            var todos = InimigosNoAlcance();
            if (todos.Count == 0)
                return;

            // [Upg 3] Zero Absoluto a cada 12 ataques
            if (SegundoPoderDesbloqueado && CadaN(disparos, 12))
            {
                Anunciar();
                int danoGlacial = Dano(2.5f);
                for (int i = 0; i < todos.Count; i++)
                {
                    Inimigo inimigo = todos[i];
                    if (inimigo == null || !inimigo.EstaVivo) continue;
                    Ferir(inimigo, danoGlacial);
                    Parar(inimigo, inimigo.EhBoss ? 0.80f : 2.0f);
                }
                return;
            }

            // [Upg 1] Nevasca a cada 4 ataques
            if (CadaN(disparos, 4))
            {
                Anunciar();
                int danoNevasca = Dano(0.85f);
                for (int i = 0; i < todos.Count; i++)
                {
                    Inimigo inimigo = todos[i];
                    if (inimigo == null || !inimigo.EstaVivo) continue;
                    Ferir(inimigo, danoNevasca);
                    Lentidao(inimigo, 0.60f, 2.5f);
                }
            }
        }
    }
}
