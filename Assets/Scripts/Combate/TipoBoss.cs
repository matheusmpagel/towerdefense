namespace TowerDefense.Combate
{
    /// <summary>
    /// Variações possíveis do Boss que aparece no final da última onda.
    /// </summary>
    public enum TipoBoss
    {
        Nenhum = 0,
        Invocador = 1,
        Mago = 2
    }

    public static class TipoBossExtensoes
    {
        public static string ObterNome(this TipoBoss tipo)
        {
            switch (tipo)
            {
                case TipoBoss.Invocador: return "Invocador";
                case TipoBoss.Mago: return "Mago";
                default: return string.Empty;
            }
        }
    }
}
