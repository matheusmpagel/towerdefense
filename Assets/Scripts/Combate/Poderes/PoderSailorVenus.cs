using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Love-Me Chain: A corrente salta do alvo para o inimigo mais próximo, até 3 saltos, perdendo força a cada salto.
    /// </summary>
    public class PoderSailorVenus : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            var atingidos = new HashSet<Inimigo> { alvo };
            Vector3 posicao = alvo.transform.position;
            float mult = 0.7f;

            for (int salto = 0; salto < 3; salto++)
            {
                Inimigo proximo = null;
                float melhor = 2f;
                foreach (var x in InimigosNoAlcance())
                {
                    if (atingidos.Contains(x)) continue;
                    float d = Vector2.Distance(x.transform.position, posicao);
                    if (d < melhor) { melhor = d; proximo = x; }
                }
                if (proximo == null) break;

                posicao = proximo.transform.position;
                atingidos.Add(proximo);
                Ferir(proximo, Dano(mult));
                mult *= 0.7f;
            }
            if (CadaN(disparos, 12)) Anunciar();
        }
    }
}
