using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Killua Zoldyck (Hunter x Hunter) — Kanmuru: Velocidade Divina:
    /// [Upg 1] Narukami: a cada 5 ataques, raio paralisa o alvo por 1,2s (0,4s em Bosses) e salta para até 2 inimigos próximos (0,8x).
    /// [Upg 3] Velocidade Divina: a cada 12 ataques, entra em Kanmuru por 5s — cada golpe causa +60% dano elétrico extra e atinge um inimigo adicional.
    /// </summary>
    public class PoderKilluaZoldyck : PoderPersonagem
    {
        private float _kanmuruAte;

        protected override void AoDisparar(Inimigo alvo)
        {
            // [Upg 3] Ativa modo Kanmuru a cada 12 ataques
            if (SegundoPoderDesbloqueado && CadaN(disparos, 12))
            {
                _kanmuruAte = Time.time + 5.0f;
                Anunciar();
            }

            // Bônus ativo durante Kanmuru
            if (SegundoPoderDesbloqueado && Time.time < _kanmuruAte)
            {
                Ferir(alvo, Dano(0.60f));
                var extras = InimigosNoAlcance();
                extras.Remove(alvo);
                Inimigo segundo = MaisAvancado(extras);
                if (segundo != null)
                    Ferir(segundo, Dano(0.75f));
            }

            // [Upg 1] Narukami a cada 5 ataques
            if (CadaN(disparos, 5))
            {
                Anunciar();
                Parar(alvo, alvo.EhBoss ? 0.40f : 1.20f);

                var lista = InimigosNoAlcance();
                lista.Remove(alvo);
                Vector3 origem = alvo.transform.position;

                var atingidos = new HashSet<Inimigo> { alvo };
                for (int salto = 0; salto < 2; salto++)
                {
                    Inimigo proximo = null;
                    float melhorDist = float.MaxValue;
                    for (int i = 0; i < lista.Count; i++)
                    {
                        Inimigo cand = lista[i];
                        if (cand == null || !cand.EstaVivo || atingidos.Contains(cand))
                            continue;
                        float dist = Vector2.Distance(origem, cand.transform.position);
                        if (dist < melhorDist)
                        {
                            melhorDist = dist;
                            proximo = cand;
                        }
                    }

                    if (proximo == null)
                        break;

                    atingidos.Add(proximo);
                    origem = proximo.transform.position;
                    Ferir(proximo, Dano(0.80f));
                    Lentidao(proximo, 0.60f, 1.2f);
                }
            }
        }
    }
}
