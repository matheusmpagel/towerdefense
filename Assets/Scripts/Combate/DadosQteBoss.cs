using UnityEngine;

namespace TowerDefense.Combate
{
    public enum TipoQteBoss
    {
        Nenhum = 0,
        OrbesVerdes = 1,      // Suguru Geto (5, 7 e 10 bolinhas verdes / Uzumaki)
        Setas = 2,            // Killua Zoldyck (10 setas em 8s; 20 setas em 15s)
        BarraEspaco = 3,      // Akainu (10, 15 e 30 cliques em ESPAÇO em 10s com barra de resistência)
        CristaisGelo = 4,     // Toshiro Hitsugaya (5, 8 e 10 cristais de gelo no mapa com borda congelada)
        FendasELetras = 5,    // Sephiroth (4 fendas roxas/brancas no mapa + 4 letras na tela em 10s, arena escurecida)
        Letras = 6            // Modo genérico de letras
    }

    public enum DirecaoSetaQte
    {
        Cima = 0,
        Baixo = 1,
        Esquerda = 2,
        Direita = 3
    }

    public sealed class DadosQteBoss
    {
        public Inimigo Boss;
        public TipoQteBoss Tipo;
        public string Titulo;
        public string Subtitulo;
        public Color CorTema;
        public int QuantidadeAlvo;
        public float DuracaoSegundos;
        public char[] Letras;
        public DirecaoSetaQte[] Setas;
        public bool BordaCongelada;
        public bool EscurecerArena;
        public string DestaqueGrande; // Ex.: "UZUMAKI" durante o QTE final do Suguru Geto
    }
}
