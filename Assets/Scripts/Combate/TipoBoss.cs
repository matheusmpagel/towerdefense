using UnityEngine;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Os 5 Bosses exclusivos de cada fase do Tower Defense.
    /// Cada um possui mecânicas próprias, QTE dedicado, aura elemental e versão jogável liberada na loja ao ser derrotado.
    /// </summary>
    public enum TipoBoss
    {
        Nenhum = 0,
        SuguruGeto = 1,
        KilluaZoldyck = 2,
        Akainu = 3,
        ToshiroHitsugaya = 4,
        Sephiroth = 5
    }

    public static class TipoBossExtensoes
    {
        public static string ObterNome(this TipoBoss tipo)
        {
            return tipo switch
            {
                TipoBoss.SuguruGeto => "Suguru Geto",
                TipoBoss.KilluaZoldyck => "Killua Zoldyck",
                TipoBoss.Akainu => "Akainu",
                TipoBoss.ToshiroHitsugaya => "Toshiro Hitsugaya",
                TipoBoss.Sephiroth => "Sephiroth",
                _ => string.Empty
            };
        }

        public static string ObterNomePrefab(this TipoBoss tipo)
        {
            return tipo switch
            {
                TipoBoss.SuguruGeto => "SuguruGeto",
                TipoBoss.KilluaZoldyck => "KilluaZoldyck",
                TipoBoss.Akainu => "Akainu",
                TipoBoss.ToshiroHitsugaya => "ToshiroHitsugaya",
                TipoBoss.Sephiroth => "Sephiroth",
                _ => string.Empty
            };
        }

        public static int ObterNumeroFase(this TipoBoss tipo)
        {
            return tipo switch
            {
                TipoBoss.SuguruGeto => 1,
                TipoBoss.KilluaZoldyck => 2,
                TipoBoss.Akainu => 3,
                TipoBoss.ToshiroHitsugaya => 4,
                TipoBoss.Sephiroth => 5,
                _ => 0
            };
        }

        public static Elemento ObterElementoInicial(this TipoBoss tipo)
        {
            return tipo switch
            {
                TipoBoss.SuguruGeto => Elemento.Escuridao,
                TipoBoss.KilluaZoldyck => Elemento.Raio,
                TipoBoss.Akainu => Elemento.Fogo,
                TipoBoss.ToshiroHitsugaya => Elemento.Gelo,
                TipoBoss.Sephiroth => Elemento.Luz,
                _ => Elemento.Neutro
            };
        }

        public static Color ObterCorTema(this TipoBoss tipo)
        {
            return tipo switch
            {
                TipoBoss.SuguruGeto => new Color(0.66f, 0.32f, 1.00f, 1f),
                TipoBoss.KilluaZoldyck => new Color(0.42f, 0.90f, 1.00f, 1f),
                TipoBoss.Akainu => new Color(1.00f, 0.34f, 0.14f, 1f),
                TipoBoss.ToshiroHitsugaya => new Color(0.54f, 0.94f, 1.00f, 1f),
                TipoBoss.Sephiroth => new Color(0.95f, 0.88f, 1.00f, 1f),
                _ => Color.white
            };
        }

        public static TipoBoss ObterBossDaFase(int numeroFase)
        {
            return numeroFase switch
            {
                1 => TipoBoss.SuguruGeto,
                2 => TipoBoss.KilluaZoldyck,
                3 => TipoBoss.Akainu,
                4 => TipoBoss.ToshiroHitsugaya,
                _ => TipoBoss.Sephiroth
            };
        }

        public static TipoBoss ObterBossPorNomePrefab(string nomePrefab)
        {
            if (string.IsNullOrEmpty(nomePrefab))
                return TipoBoss.Nenhum;

            return nomePrefab switch
            {
                "SuguruGeto" => TipoBoss.SuguruGeto,
                "KilluaZoldyck" => TipoBoss.KilluaZoldyck,
                "Akainu" => TipoBoss.Akainu,
                "ToshiroHitsugaya" => TipoBoss.ToshiroHitsugaya,
                "Sephiroth" => TipoBoss.Sephiroth,
                _ => TipoBoss.Nenhum
            };
        }
    }
}
