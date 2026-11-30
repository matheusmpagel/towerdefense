using UnityEngine;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Tipos de modificadores aleatórios que um inimigo pode receber ao spawnar (até 2 rolagens independentes).
    /// </summary>
    public enum ModificadorInimigo
    {
        Nenhum = 0,
        Healer = 1,
        Decelerador = 2,
        Explosivo = 3,
        Clonador = 4,
        Elite = 5
    }

    public static class ModificadorInimigoExtensoes
    {
        public static readonly Color CorNormal = new Color(0.90f, 0.25f, 0.28f, 1f);

        public static string ObterNome(this ModificadorInimigo modificador)
        {
            switch (modificador)
            {
                case ModificadorInimigo.Healer: return "Healer";
                case ModificadorInimigo.Decelerador: return "Decelerador";
                case ModificadorInimigo.Explosivo: return "Explosivo";
                case ModificadorInimigo.Clonador: return "Clonador";
                case ModificadorInimigo.Elite: return "Elite";
                default: return "Normal";
            }
        }

        public static Color ObterCor(this ModificadorInimigo modificador)
        {
            switch (modificador)
            {
                case ModificadorInimigo.Healer: return new Color(0.20f, 0.86f, 0.34f, 1f);      // Verde
                case ModificadorInimigo.Decelerador: return new Color(0.98f, 0.86f, 0.16f, 1f); // Amarelo
                case ModificadorInimigo.Explosivo: return new Color(0.98f, 0.48f, 0.12f, 1f);   // Laranja
                case ModificadorInimigo.Clonador: return new Color(0.68f, 0.28f, 0.94f, 1f);    // Roxo
                case ModificadorInimigo.Elite: return new Color(0.20f, 0.56f, 0.96f, 1f);       // Azul
                default: return CorNormal;                                                       // Vermelho
            }
        }
    }
}
