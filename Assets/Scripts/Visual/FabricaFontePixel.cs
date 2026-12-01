using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Fornece estilo tipográfico pixelado 2D retrô sem depender de assets externos:
    /// - Fonte dinâmica monoespaçada com FilterMode.Point para botões/textos.
    /// - Gerador de Sprite pixel-art 5x7 autêntico para o título do jogo e cabeçalhos.
    /// </summary>
    public static class FabricaFontePixel
    {
        private static Font _fonteRetro;

        private static readonly Dictionary<char, string[]> Glifos5x7 = new Dictionary<char, string[]>
        {
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
            ['C'] = new[] { ".####", "#....", "#....", "#....", "#....", "#....", ".####" },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
            ['G'] = new[] { ".####", "#....", "#....", "#..##", "#...#", "#...#", ".####" },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['I'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" },
            ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#...#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#...#", "#.#.#", "##.##", "#...#" },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
            ['0'] = new[] { ".###.", "#..##", "#.#.#", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", "#####" },
            ['2'] = new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" },
            ['3'] = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
            ['4'] = new[] { "#...#", "#...#", "#...#", "#####", "....#", "....#", "....#" },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { ".###.", "#....", "####.", "#...#", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###." },
            ['-'] = new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." },
            ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
            [':'] = new[] { ".....", "..#..", "..#..", ".....", "..#..", "..#..", "....." },
            ['%'] = new[] { "##..#", "##.#.", "..#..", ".#...", "#.##.", "#.##.", "....." },
            ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", "..#..", "..#.." },
            [','] = new[] { ".....", ".....", ".....", ".....", "..#..", "..#..", ".#..." },
            ['/'] = new[] { "....#", "...#.", "...#.", "..#..", ".#...", ".#...", "#...." },
            ['+'] = new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." },
            ['('] = new[] { "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#." },
            [')'] = new[] { ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..." },
            [' '] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." }
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCache()
        {
            _fonteRetro = null;
        }

        public static Font ObterFonteRetro()
        {
            if (_fonteRetro != null)
                return _fonteRetro;

            string[] candidatas =
            {
                "Press Start 2P",
                "Silkscreen",
                "VT323",
                "Fixedsys",
                "Lucida Console",
                "Consolas",
                "Courier New"
            };

            _fonteRetro = Font.CreateDynamicFontFromOSFont(candidatas, 18);
            if (_fonteRetro == null)
                _fonteRetro = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (_fonteRetro != null && _fonteRetro.material != null && _fonteRetro.material.mainTexture != null)
                _fonteRetro.material.mainTexture.filterMode = FilterMode.Point;

            return _fonteRetro;
        }

        /// <summary>
        /// Gera um Sprite de texto pixel-art 5x7 ultra-nítido (FilterMode.Point) com sombra projetada.
        /// Ideal para o título "TOWER DEFENSE" e cabeçalhos retrô 2D.
        /// </summary>
        public static Sprite CriarSpriteTextoPixel(string texto, Color corTexto, Color corSombra)
        {
            string normalizado = NormalizarParaAscii(texto);
            int larguraGlifo = 5;
            int alturaGlifo = 7;
            int espacamento = 1;
            int margem = 2;

            int largura = Mathf.Max(1, normalizado.Length * (larguraGlifo + espacamento) - espacamento) + margem * 2 + 1;
            int altura = alturaGlifo + margem * 2 + 1;

            var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[largura * altura];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.clear;

            for (int c = 0; c < normalizado.Length; c++)
            {
                char ch = normalizado[c];
                if (!Glifos5x7.TryGetValue(ch, out var matriz))
                    matriz = Glifos5x7[' '];

                int baseX = margem + c * (larguraGlifo + espacamento);

                // Primeiro desenha a sombra (1px para direita e 1px para baixo)
                for (int row = 0; row < alturaGlifo; row++)
                {
                    for (int col = 0; col < larguraGlifo; col++)
                    {
                        if (matriz[row][col] != '#') continue;
                        int px = baseX + col + 1;
                        int py = margem + (alturaGlifo - 1 - row) - 1;
                        if (px >= 0 && px < largura && py >= 0 && py < altura)
                            pixels[py * largura + px] = corSombra;
                    }
                }

                // Depois desenha a letra principal por cima
                for (int row = 0; row < alturaGlifo; row++)
                {
                    for (int col = 0; col < larguraGlifo; col++)
                    {
                        if (matriz[row][col] != '#') continue;
                        int px = baseX + col;
                        int py = margem + (alturaGlifo - 1 - row);
                        if (px >= 0 && px < largura && py >= 0 && py < altura)
                            pixels[py * largura + px] = corTexto;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, largura, altura), new Vector2(0.5f, 0.5f), 1f);
        }

        private static string NormalizarParaAscii(string entrada)
        {
            if (string.IsNullOrEmpty(entrada))
                return " ";

            string upper = entrada.ToUpperInvariant();
            var chars = new char[upper.Length];
            for (int i = 0; i < upper.Length; i++)
            {
                chars[i] = upper[i] switch
                {
                    'Á' or 'À' or 'Â' or 'Ã' => 'A',
                    'É' or 'Ê' => 'E',
                    'Í' => 'I',
                    'Ó' or 'Ô' or 'Õ' => 'O',
                    'Ú' or 'Ü' => 'U',
                    'Ç' => 'C',
                    var outro => outro
                };
            }
            return new string(chars);
        }
    }
}
