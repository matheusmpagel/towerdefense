using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Death Note: A cada 10 ataques escreve o nome do alvo no caderno: se for comum, ele morre 4 segundos depois, de ataque cardíaco.
    /// </summary>
    public class PoderLightYagami : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 10) || alvo.EhBoss || alvo.EhCriaturaForte) return;
            Anunciar();
            StartCoroutine(AtaqueCardiaco(alvo));
        }

        private IEnumerator AtaqueCardiaco(Inimigo alvo)
        {
            yield return new WaitForSeconds(4f);
            if (!jogoAtivo || alvo == null || !alvo.EstaVivo) yield break;
            CentralDeAvisos.PublicarLog($"[Poder] {alvo.NomeInimigo} morreu de ataque cardíaco");
            Executar(alvo);
        }
    }
}
