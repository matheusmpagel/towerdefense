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
        Vento,
        Neutro
    }

    public static class ElementoExtensions
    {
        public const float MultiplicadorFraqueza = 1.5f;
        public const float MultiplicadorResistencia = 0.5f;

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
                Elemento.Neutro => "Neutro",
                _ => elemento.ToString()
            };
        }

        public static string ObterNomeSimbolo(this Elemento elemento)
        {
            return elemento switch
            {
                Elemento.Fogo => "Chama",
                Elemento.Agua => "Gota",
                Elemento.Gelo => "Floco de neve",
                Elemento.Raio => "Raio",
                Elemento.Luz => "Sol",
                Elemento.Escuridao => "Lua crescente",
                Elemento.Terra => "Montanha",
                Elemento.Vento => "Espiral",
                Elemento.Neutro => "Estrela de 4 pontas",
                _ => string.Empty
            };
        }

        public static Color ObterCor(this Elemento elemento)
        {
            return elemento switch
            {
                Elemento.Fogo => new Color(0.92f, 0.20f, 0.18f, 1f),      // Vermelho
                Elemento.Agua => new Color(0.12f, 0.34f, 0.78f, 1f),      // Azul escuro
                Elemento.Gelo => new Color(0.45f, 0.86f, 1.00f, 1f),      // Azul claro
                Elemento.Raio => new Color(0.98f, 0.82f, 0.14f, 1f),      // Amarelo
                Elemento.Luz => new Color(1.00f, 0.97f, 0.72f, 1f),       // Amarelo clarinho
                Elemento.Escuridao => new Color(0.36f, 0.14f, 0.56f, 1f), // Roxo escuro
                Elemento.Terra => new Color(0.56f, 0.36f, 0.18f, 1f),     // Marrom
                Elemento.Vento => new Color(0.16f, 0.84f, 0.72f, 1f),     // Verde ciano
                Elemento.Neutro => Color.white,                            // Branco
                _ => Color.white
            };
        }

        /// <summary>
        /// Retorna o elemento ao qual este elemento é fraco (+50% de dano recebido),
        /// ou null caso seja Neutro (sem fraquezas nem vantagens).
        /// Tabela inicial configurável conforme o balanceamento desejado.
        /// </summary>
        public static Elemento? ObterFraqueza(this Elemento elemento)
        {
            return elemento switch
            {
                Elemento.Fogo => Elemento.Agua,
                Elemento.Agua => Elemento.Raio,
                Elemento.Gelo => Elemento.Fogo,
                Elemento.Raio => Elemento.Terra,
                Elemento.Luz => Elemento.Escuridao,
                Elemento.Escuridao => Elemento.Luz,
                Elemento.Terra => Elemento.Vento,
                Elemento.Vento => Elemento.Gelo,
                Elemento.Neutro => null,
                _ => null
            };
        }

        public static bool EhFracoContra(this Elemento elementoDefensor, Elemento elementoAtacante)
        {
            if (elementoDefensor == Elemento.Neutro || elementoAtacante == Elemento.Neutro)
                return false;

            return elementoDefensor.ObterFraqueza() == elementoAtacante;
        }

        /// <summary>
        /// Caminho inverso: retorna true quando o atacante é fraco contra o defensor (e o defensor não é fraco contra o atacante),
        /// resultando em 50% menos dano.
        /// </summary>
        public static bool CausaDanoReduzidoEm(this Elemento elementoAtacante, Elemento elementoDefensor)
        {
            if (elementoAtacante == Elemento.Neutro || elementoDefensor == Elemento.Neutro)
                return false;

            if (elementoDefensor.EhFracoContra(elementoAtacante))
                return false;

            return elementoAtacante.EhFracoContra(elementoDefensor);
        }

        /// <summary>
        /// Calcula o multiplicador de dano elemental entre atacante e defensor:
        /// - 1.5x (+50%) se o defensor for fraco contra o atacante (inclui Luz ↔ Escuridão, sem resistência entre si);
        /// - 0.5x (-50%) se o atacante for fraco contra o defensor (e o defensor não for fraco contra o atacante);
        /// - 1.0x nos demais casos (incluindo qualquer combate envolvendo Neutro).
        /// </summary>
        public static float ObterMultiplicadorDano(Elemento elementoAtacante, Elemento elementoDefensor)
        {
            if (elementoAtacante == Elemento.Neutro || elementoDefensor == Elemento.Neutro)
                return 1.0f;

            if (elementoDefensor.EhFracoContra(elementoAtacante))
                return MultiplicadorFraqueza;

            if (elementoAtacante.EhFracoContra(elementoDefensor))
                return MultiplicadorResistencia;

            return 1.0f;
        }

        /// <summary>
        /// Versão para personagens de elemento duplo (ex.: Sephiroth Luz + Escuridão):
        /// utiliza o melhor multiplicador entre os dois elementos do atacante.
        /// </summary>
        public static float ObterMultiplicadorDano(Elemento elementoPrimario, bool temSecundario, Elemento elementoSecundario, Elemento elementoDefensor)
        {
            float mult1 = ObterMultiplicadorDano(elementoPrimario, elementoDefensor);
            if (!temSecundario)
                return mult1;

            float mult2 = ObterMultiplicadorDano(elementoSecundario, elementoDefensor);
            return Mathf.Max(mult1, mult2);
        }
    }
}
