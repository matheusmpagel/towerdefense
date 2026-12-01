using UnityEngine;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Suguru Geto (Jujutsu Kaisen) — Manipulação de Maldições & Uzumaki:
    /// [Upg 1] Absorve maldições por abate (até 12); a cada 4 ataques, solta espíritos amaldiçoados em até 3 inimigos no alcance (dano + lentidão).
    /// [Upg 3] Uzumaki: com 12 maldições acumuladas, dispara o espiral Uzumaki no alvo mais forte (3,5x dano + 2x em área) e consome as cargas.
    /// </summary>
    public class PoderSuguruGeto : PoderPersonagem
    {
        private const int MaxMaldicoes = 12;
        private int _maldicoes;

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (_maldicoes < MaxMaldicoes)
                _maldicoes++;
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            var lista = InimigosNoAlcance();
            if (lista.Count == 0)
                return;

            // [Upg 3] Uzumaki quando atingir 12 maldições acumuladas
            if (SegundoPoderDesbloqueado && _maldicoes >= MaxMaldicoes)
            {
                _maldicoes = 0;
                Inimigo foco = MaisForte(lista) ?? alvo;
                if (foco != null && foco.EstaVivo)
                {
                    Anunciar();
                    Vector3 centro = foco.transform.position;
                    Ferir(foco, Dano(3.5f));
                    foreach (var inimigo in Perto(centro, 2.8f))
                    {
                        if (inimigo != foco)
                            Ferir(inimigo, Dano(2.0f));
                        Lentidao(inimigo, 0.65f, 2.0f);
                    }
                }
                return;
            }

            // [Upg 1] A cada 4 ataques, enxame de maldições atinge até 3 inimigos e aplica lentidão
            if (CadaN(disparos, 4))
            {
                Anunciar();
                int golpes = Mathf.Min(3, lista.Count);
                float bonusCarga = 1f + _maldicoes * 0.04f;
                for (int i = 0; i < golpes; i++)
                {
                    Inimigo escolhido = Aleatorio(lista);
                    if (escolhido == null) break;
                    lista.Remove(escolhido);
                    Ferir(escolhido, Dano(0.85f * bonusCarga));
                    Lentidao(escolhido, 0.70f, 1.5f);
                }
            }
        }
    }
}
