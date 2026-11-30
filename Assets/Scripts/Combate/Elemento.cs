using UnityEngine;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Elementos disponíveis para os personagens/torres (exibido como lista dropdown no Inspector).
    /// </summary>
    public enum Elemento
    {
        Fogo,
        Agua,
        Gelo,
        Raio,
        Luz,
        Escuridao,
        Terra,
        Vento
    }

    public static class ElementoExtensions
    {
        public static string ObterNome(this Elemento elemento)
        {
            return elemento switch
            {
                Elemento.Fogo => "Fogo",
                Elemento.Agua => "Água",
                Elemento.Gelo => "Gelo",
                Elemento.Raio => "Raio",
                Elemento.Luz => "Luz",
                Elemento.Escuridao => "Escuridão",
                Elemento.Terra => "Terra",
                Elemento.Vento => "Vento",
                _ => elemento.ToString()
            };
        }

        public static Color ObterCor(this Elemento elemento)
        {
            return elemento switch
            {
                Elemento.Fogo => new Color(1.00f, 0.38f, 0.22f, 1f),
                Elemento.Agua => new Color(0.24f, 0.64f, 1.00f, 1f),
                Elemento.Gelo => new Color(0.58f, 0.92f, 1.00f, 1f),
                Elemento.Raio => new Color(1.00f, 0.88f, 0.24f, 1f),
                Elemento.Luz => new Color(1.00f, 0.97f, 0.72f, 1f),
                Elemento.Escuridao => new Color(0.68f, 0.42f, 0.96f, 1f),
                Elemento.Terra => new Color(0.76f, 0.56f, 0.34f, 1f),
                Elemento.Vento => new Color(0.45f, 0.94f, 0.68f, 1f),
                _ => Color.white
            };
        }
    }
}
