using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TowerDefense.Combate;
using TowerDefense.Visual;

namespace TowerDefense.UI
{
    /// <summary>
    /// Referência reutilizável para o ícone circular de elemento (círculo na cor do elemento + símbolo branco no centro).
    /// </summary>
    public readonly struct BadgeElementoUI
    {
        public readonly GameObject Raiz;
        public readonly Image CirculoFundo;
        public readonly Image Simbolo;

        public BadgeElementoUI(GameObject raiz, Image circuloFundo, Image simbolo)
        {
            Raiz = raiz;
            CirculoFundo = circuloFundo;
            Simbolo = simbolo;
        }

        public void DefinirElemento(Elemento elemento)
        {
            DefinirElementos(elemento, false, Elemento.Neutro);
        }

        public void DefinirElementos(Elemento primario, bool temSecundario, Elemento secundario)
        {
            if (temSecundario)
            {
                if (CirculoFundo != null)
                {
                    CirculoFundo.sprite = FabricaSprites.ObterCirculoBicolor(primario.ObterCor(), secundario.ObterCor());
                    CirculoFundo.color = Color.white;
                }
                if (Simbolo != null)
                {
                    Simbolo.sprite = FabricaSprites.ObterSimboloDuplo(primario, secundario);
                    Simbolo.color = Color.white;
                }
            }
            else
            {
                if (CirculoFundo != null)
                {
                    CirculoFundo.sprite = FabricaSprites.Circulo;
                    CirculoFundo.color = primario.ObterCor();
                }
                if (Simbolo != null)
                {
                    Simbolo.sprite = FabricaSprites.ObterSimboloElemento(primario);
                    Simbolo.color = Color.white;
                }
            }
        }

        public void DefinirVisivel(bool visivel)
        {
            if (Raiz != null)
                Raiz.SetActive(visivel);
        }
    }

    /// <summary>
    /// Painel modal completo ("?") acessível tanto no Menu Principal quanto durante a partida.
    /// Apresenta abas de Elementos & Fraquezas, Atributos de Personagens, Cores/Modificadores de Inimigos e Bosses/Controles.
    /// 100% movido a eventos (sem Update()).
    /// </summary>
    public class PainelGuiaDoJogo : MonoBehaviour
    {
        private static readonly Elemento[] TodosOsElementos =
        {
            Elemento.Fogo,
            Elemento.Agua,
            Elemento.Gelo,
            Elemento.Raio,
            Elemento.Luz,
            Elemento.Escuridao,
            Elemento.Terra,
            Elemento.Vento,
            Elemento.Neutro
        };

        private static readonly Color CorAbaAtiva = new Color(0.18f, 0.54f, 0.86f, 1f);
        private static readonly Color CorAbaInativa = new Color(0.14f, 0.18f, 0.26f, 1f);

        private Font _fonte;
        private Action<bool> _aoAlternarAberto;
        private GameObject _raizOverlay;
        private readonly List<GameObject> _conteudosAbas = new List<GameObject>();
        private readonly List<Image> _fundosBotoesAbas = new List<Image>();

        public bool EstaAberto => _raizOverlay != null && _raizOverlay.activeSelf;

        /// <summary>
        /// Cria um círculo colorido com o símbolo do respectivo elemento no centro.
        /// </summary>
        public static BadgeElementoUI CriarBadgeElemento(Transform pai, string nome,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos,
            float diametro, Elemento elemento, bool temElementoSecundario = false, Elemento elementoSecundario = Elemento.Neutro)
        {
            var raiz = new GameObject(nome);
            raiz.transform.SetParent(pai, false);
            var rectRaiz = raiz.AddComponent<RectTransform>();
            rectRaiz.anchorMin = anchorMin;
            rectRaiz.anchorMax = anchorMax;
            rectRaiz.pivot = pivot;
            rectRaiz.anchoredPosition = anchoredPos;
            rectRaiz.sizeDelta = new Vector2(diametro, diametro);

            var bordaImg = raiz.AddComponent<Image>();
            bordaImg.sprite = FabricaSprites.Circulo;
            bordaImg.color = new Color(0.74f, 0.84f, 0.95f, 0.92f);
            bordaImg.raycastTarget = false;

            float margem = Mathf.Max(2f, diametro * 0.07f);
            var fundoObj = new GameObject("CirculoCor");
            fundoObj.transform.SetParent(raiz.transform, false);
            var rectFundo = fundoObj.AddComponent<RectTransform>();
            rectFundo.anchorMin = Vector2.zero;
            rectFundo.anchorMax = Vector2.one;
            rectFundo.offsetMin = new Vector2(margem, margem);
            rectFundo.offsetMax = new Vector2(-margem, -margem);
            var fundoImg = fundoObj.AddComponent<Image>();
            fundoImg.raycastTarget = false;

            var simboloObj = new GameObject("Simbolo");
            simboloObj.transform.SetParent(fundoObj.transform, false);
            var rectSimbolo = simboloObj.AddComponent<RectTransform>();
            rectSimbolo.anchorMin = new Vector2(0.5f, 0.5f);
            rectSimbolo.anchorMax = new Vector2(0.5f, 0.5f);
            rectSimbolo.pivot = new Vector2(0.5f, 0.5f);
            float tamSimbolo = diametro * 0.72f;
            rectSimbolo.sizeDelta = new Vector2(tamSimbolo, tamSimbolo);
            var simboloImg = simboloObj.AddComponent<Image>();
            simboloImg.color = Color.white;
            simboloImg.preserveAspect = true;
            simboloImg.raycastTarget = false;

            var badge = new BadgeElementoUI(raiz, fundoImg, simboloImg);
            badge.DefinirElementos(elemento, temElementoSecundario, elementoSecundario);
            return badge;
        }

        public void Construir(Transform canvasPai, Font fonte, Action<bool> aoAlternarAberto = null)
        {
            _fonte = fonte != null ? fonte : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _aoAlternarAberto = aoAlternarAberto;

            _raizOverlay = new GameObject("OverlayGuiaDoJogo");
            _raizOverlay.transform.SetParent(canvasPai, false);
            var rectOverlay = _raizOverlay.AddComponent<RectTransform>();
            rectOverlay.anchorMin = Vector2.zero;
            rectOverlay.anchorMax = Vector2.one;
            rectOverlay.offsetMin = Vector2.zero;
            rectOverlay.offsetMax = Vector2.zero;

            // Fundo escuro como irmão atrás da janela (clicar fora fecha; clicar dentro não fecha)
            var fundoEscuroObj = CriarPainel(_raizOverlay.transform, "FundoEscuro",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.06f, 0.80f));
            var btnFundo = fundoEscuroObj.AddComponent<Button>();
            btnFundo.transition = Selectable.Transition.None;
            btnFundo.onClick.AddListener(Fechar);

            // Janela principal com moldura (ampliada para leitura confortável inclusive na versão Web)
            var bordaJanela = CriarPainel(_raizOverlay.transform, "JanelaGuia",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1720f, 980f), new Color(0.28f, 0.72f, 1.0f, 0.95f));

            var miolo = CriarPainel(bordaJanela.transform, "MioloGuia",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-12f, -12f), new Color(0.08f, 0.11f, 0.17f, 0.98f));

            // Cabeçalho
            CriarTexto(miolo.transform, "TituloGuia", "GUIA DO JOGO", 38, FontStyle.Bold,
                TextAnchor.MiddleLeft, new Color(1.0f, 0.86f, 0.30f, 1f),
                new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -14f), new Vector2(0f, 46f));

            CriarTexto(miolo.transform, "SubtituloGuia",
                "Elementos (+50% fraqueza / -50% resistência), atributos dos personagens, modificadores de inimigos e chefes.",
                21, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.78f, 0.86f, 0.96f, 0.96f),
                new Vector2(0f, 1f), new Vector2(0.90f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -62f), new Vector2(0f, 30f));

            CriarBotao(miolo.transform, "BotaoFecharGuia", "X",
                new Color(0.78f, 0.22f, 0.26f, 1f), 30,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-22f, -18f), new Vector2(60f, 60f), Fechar);

            // Barra de abas
            var barraAbas = new GameObject("BarraAbas");
            barraAbas.transform.SetParent(miolo.transform, false);
            var rectAbas = barraAbas.AddComponent<RectTransform>();
            rectAbas.anchorMin = new Vector2(0f, 1f);
            rectAbas.anchorMax = new Vector2(1f, 1f);
            rectAbas.pivot = new Vector2(0.5f, 1f);
            rectAbas.anchoredPosition = new Vector2(0f, -106f);
            rectAbas.sizeDelta = new Vector2(-56f, 58f);

            var layoutAbas = barraAbas.AddComponent<HorizontalLayoutGroup>();
            layoutAbas.spacing = 14f;
            layoutAbas.childControlWidth = true;
            layoutAbas.childControlHeight = true;
            layoutAbas.childForceExpandWidth = true;
            layoutAbas.childForceExpandHeight = true;

            string[] nomesAbas = { "ELEMENTOS", "ATRIBUTOS", "INIMIGOS", "BOSSES E CONTROLES" };
            for (int i = 0; i < nomesAbas.Length; i++)
            {
                int idx = i;
                var (btn, _) = CriarBotao(barraAbas.transform, $"Aba_{i}", nomesAbas[i],
                    CorAbaInativa, 23,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero, () => SelecionarAba(idx));
                _fundosBotoesAbas.Add(btn.GetComponent<Image>());
            }

            // Container de conteúdo das abas
            var container = new GameObject("ConteudoAbas");
            container.transform.SetParent(miolo.transform, false);
            var rectContainer = container.AddComponent<RectTransform>();
            rectContainer.anchorMin = Vector2.zero;
            rectContainer.anchorMax = Vector2.one;
            rectContainer.offsetMin = new Vector2(28f, 22f);
            rectContainer.offsetMax = new Vector2(-28f, -178f);

            _conteudosAbas.Add(ConstruirAbaElementos(container.transform));
            _conteudosAbas.Add(ConstruirAbaAtributos(container.transform));
            _conteudosAbas.Add(ConstruirAbaInimigos(container.transform));
            _conteudosAbas.Add(ConstruirAbaBossesEControles(container.transform));

            SelecionarAba(0);
            _raizOverlay.SetActive(false);
        }

        public void Abrir()
        {
            if (_raizOverlay == null || _raizOverlay.activeSelf)
                return;

            _raizOverlay.transform.SetAsLastSibling();
            _raizOverlay.SetActive(true);
            _aoAlternarAberto?.Invoke(true);
        }

        public void Fechar()
        {
            if (_raizOverlay == null || !_raizOverlay.activeSelf)
                return;

            _raizOverlay.SetActive(false);
            _aoAlternarAberto?.Invoke(false);
        }

        public void Alternar()
        {
            if (EstaAberto)
                Fechar();
            else
                Abrir();
        }

        private void SelecionarAba(int indice)
        {
            for (int i = 0; i < _conteudosAbas.Count; i++)
            {
                if (_conteudosAbas[i] != null)
                    _conteudosAbas[i].SetActive(i == indice);
                if (i < _fundosBotoesAbas.Count && _fundosBotoesAbas[i] != null)
                    _fundosBotoesAbas[i].color = i == indice ? CorAbaAtiva : CorAbaInativa;
            }
        }

        // --- Aba 1: Elementos & Fraquezas ---

        private GameObject ConstruirAbaElementos(Transform pai)
        {
            var aba = CriarContainerAba(pai, "AbaElementos");

            var banner = CriarPainel(aba.transform, "BannerElementos",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 82f), new Color(0.12f, 0.16f, 0.25f, 0.95f));

            CriarTexto(banner.transform, "TextoBanner",
                "Inimigos exibem o símbolo do elemento; Bosses possuem uma AURA ELEMENTAL ao redor do sprite. " +
                "Fraqueza causa +50% DE DANO; resistência causa -50% DE DANO (exceto LUZ ↔ ESCURIDÃO, que apenas dão +50% um no outro sem resistência). " +
                "NEUTRO nunca tem vantagem nem desvantagem.",
                20, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.90f, 0.95f, 1.0f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-32f, -12f));

            var gridObj = new GameObject("GridElementos");
            gridObj.transform.SetParent(aba.transform, false);
            var gridRect = gridObj.AddComponent<RectTransform>();
            gridRect.anchorMin = Vector2.zero;
            gridRect.anchorMax = Vector2.one;
            gridRect.offsetMin = Vector2.zero;
            gridRect.offsetMax = new Vector2(0f, -94f);

            var grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(540f, 215f);
            grid.spacing = new Vector2(16f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            for (int i = 0; i < TodosOsElementos.Length; i++)
            {
                Elemento elem = TodosOsElementos[i];
                Elemento? fraqueza = elem.ObterFraqueza();

                var card = CriarPainel(gridObj.transform, $"CardElem_{elem}",
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero, new Color(0.11f, 0.15f, 0.22f, 0.96f));

                CriarBadgeElemento(card.transform, "BadgePrincipal",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f, -16f), 84f, elem);

                CriarTexto(card.transform, "NomeElem", elem.ObterNome().ToUpperInvariant(),
                    28, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(116f, -18f), new Vector2(-130f, 34f));

                CriarTexto(card.transform, "DescSimbolo", $"Símbolo: {elem.ObterNomeSimbolo()}",
                    20, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.80f, 0.88f, 0.96f, 0.96f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(116f, -56f), new Vector2(-130f, 28f));

                if (fraqueza.HasValue)
                {
                    Elemento alvoFraqueza = fraqueza.Value;

                    CriarTexto(card.transform, "RotuloFraqueza", "Fraco (+50%):",
                        20, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(1.0f, 0.80f, 0.36f, 1f),
                        new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(18f, 56f), new Vector2(158f, 34f));

                    CriarBadgeElemento(card.transform, "BadgeFraqueza",
                        new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(178f, 54f), 38f, alvoFraqueza);

                    CriarTexto(card.transform, "NomeFraqueza", alvoFraqueza.ObterNome(),
                        22, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                        new Vector2(226f, 56f), new Vector2(-240f, 34f));

                    bool reduzDano = elem.CausaDanoReduzidoEm(alvoFraqueza);
                    string textoInverso = reduzDano
                        ? $"Causa -50% dano em {alvoFraqueza.ObterNome()}"
                        : $"Troca mútua (+50% contra {alvoFraqueza.ObterNome()})";
                    Color corInverso = reduzDano
                        ? new Color(0.98f, 0.50f, 0.50f, 0.98f)
                        : new Color(0.64f, 0.88f, 1.00f, 0.98f);

                    CriarTexto(card.transform, "InfoInverso", textoInverso,
                        19, FontStyle.Bold, TextAnchor.MiddleLeft, corInverso,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                        new Vector2(18f, 14f), new Vector2(-34f, 30f));
                }
                else
                {
                    CriarTexto(card.transform, "InfoNeutro",
                        "Sem fraquezas e sem vantagens.\nSempre causa e recebe dano normal (100%).",
                        20, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.86f, 0.92f, 0.98f, 0.96f),
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                        new Vector2(18f, 18f), new Vector2(-34f, 68f));
                }
            }

            return aba;
        }

        // --- Aba 2: Atributos dos Personagens ---

        private GameObject ConstruirAbaAtributos(Transform pai)
        {
            var aba = CriarContainerAba(pai, "AbaAtributos");

            var listaObj = new GameObject("ListaAtributos");
            listaObj.transform.SetParent(aba.transform, false);
            var rect = listaObj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layout = listaObj.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            CriarLinhaExplicacao(listaObj.transform, "ELEMENTO (CÍRCULO COM SÍMBOLO)",
                new Color(0.45f, 0.86f, 1.00f, 1f),
                "Define o elemento dos ataques do personagem (círculo colorido com símbolo). " +
                "Causa +50% de dano em inimigos fracos contra este elemento, -50% se este elemento for fraco contra o inimigo, e dano normal com/contra Neutro.");

            CriarLinhaExplicacao(listaObj.transform, "CUSTO ($)",
                new Color(1.0f, 0.85f, 0.30f, 1f),
                "Ouro necessário para posicionar o personagem em um slot livre do mapa. " +
                "Você ganha ouro sempre que derrota inimigos.");

            CriarLinhaExplicacao(listaObj.transform, "DANO",
                new Color(1.0f, 0.48f, 0.36f, 1f),
                "Quantidade base de vida retirada do inimigo a cada golpe ou projétil. " +
                "Cada upgrade aumenta o Dano em +20%.");

            CriarLinhaExplicacao(listaObj.transform, "ALCANCE",
                new Color(0.42f, 0.82f, 1.0f, 1f),
                "Raio de detecção ao redor do personagem. Clique em qualquer torre no mapa para ver seu círculo de alcance. " +
                "Cada upgrade aumenta o Alcance em +20%.");

            CriarLinhaExplicacao(listaObj.transform, "CADÊNCIA",
                new Color(1.0f, 0.86f, 0.40f, 1f),
                "Intervalo em segundos entre ataques (e taxa de golpes por segundo). Quanto menor o intervalo, mais rápido ataca. " +
                "Cada upgrade reduz o intervalo em -20%.");

            CriarLinhaExplicacao(listaObj.transform, "UPGRADES (ATÉ 3x), PODERES, LIMITE (1-3) E VENDA (50%)",
                new Color(0.32f, 0.92f, 0.56f, 1f),
                "Poderes são liberados nos upgrades (1 e 3 para personagens com 2 poderes; 2 ou 3 para poder único). " +
                "Cada personagem tem limite de 1 a 3 cópias no mapa. Upgrades custam 1x, 2x e 3x; vender devolve 50% do investido.");

            return aba;
        }

        // --- Aba 3: Cores e Modificadores de Inimigos ---

        private GameObject ConstruirAbaInimigos(Transform pai)
        {
            var aba = CriarContainerAba(pai, "AbaInimigos");

            var banner = CriarPainel(aba.transform, "BannerInimigos",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 74f), new Color(0.12f, 0.16f, 0.25f, 0.95f));

            CriarTexto(banner.transform, "TextoBanner",
                "Cada inimigo faz 2 rolagens de 10% para ganhar modificadores. " +
                "Círculo metade/metade = 2 modificadores diferentes | Círculo maior = mesmo modificador duplicado!",
                21, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.90f, 0.95f, 1.0f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-32f, -12f));

            var gridObj = new GameObject("GridInimigos");
            gridObj.transform.SetParent(aba.transform, false);
            var gridRect = gridObj.AddComponent<RectTransform>();
            gridRect.anchorMin = Vector2.zero;
            gridRect.anchorMax = Vector2.one;
            gridRect.offsetMin = Vector2.zero;
            gridRect.offsetMax = new Vector2(0f, -86f);

            var grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(817f, 161f);
            grid.spacing = new Vector2(18f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            CriarCardInimigo(gridObj.transform, "VERMELHO — NORMAL",
                FabricaSprites.Circulo, ModificadorInimigoExtensoes.CorNormal, 72f,
                "Inimigo comum sem modificadores especiais. Segue o caminho até a base.");

            CriarCardInimigo(gridObj.transform, "VERDE — HEALER",
                FabricaSprites.Circulo, ModificadorInimigo.Healer.ObterCor(), 72f,
                "Regenera 10% da vida máxima por segundo (20%/s quando duplicado).");

            CriarCardInimigo(gridObj.transform, "AMARELO — DECELERADOR",
                FabricaSprites.Circulo, ModificadorInimigo.Decelerador.ObterCor(), 72f,
                "Começa com 2x velocidade e desacelera até 1x ao avançar (3x -> 2x se duplicado).");

            CriarCardInimigo(gridObj.transform, "LARANJA — EXPLOSIVO",
                FabricaSprites.Circulo, ModificadorInimigo.Explosivo.ObterCor(), 72f,
                "Ao morrer, explode e atordoa todas as torres próximas por 2s (4s se duplicado).");

            CriarCardInimigo(gridObj.transform, "ROXO — CLONADOR",
                FabricaSprites.Circulo, ModificadorInimigo.Clonador.ObterCor(), 72f,
                "Ao morrer, divide-se em 3 clones com 1/3 da vida (6 clones se duplicado).");

            CriarCardInimigo(gridObj.transform, "AZUL — ELITE",
                FabricaSprites.Circulo, ModificadorInimigo.Elite.ObterCor(), 72f,
                "Possui 2x vida e -30% velocidade (4x vida e -50% velocidade se duplicado).");

            CriarCardInimigo(gridObj.transform, "BICOLOR — DOIS MODIFICADORES",
                FabricaSprites.ObterCirculoBicolor(ModificadorInimigo.Healer.ObterCor(), ModificadorInimigo.Clonador.ObterCor()),
                Color.white, 72f,
                "Inimigo com 2 modificadores diferentes combinados ao mesmo tempo.");

            CriarCardInimigo(gridObj.transform, "CÍRCULO MAIOR — DUPLICADO",
                FabricaSprites.Circulo, ModificadorInimigo.Elite.ObterCor(), 96f,
                "Rolou o mesmo modificador duas vezes! Fica maior e com efeito dobrado/fortalecido.");

            return aba;
        }

        // --- Aba 4: Bosses & Controles ---

        private GameObject ConstruirAbaBossesEControles(Transform pai)
        {
            var aba = CriarContainerAba(pai, "AbaBosses");

            var listaObj = new GameObject("ListaBosses");
            listaObj.transform.SetParent(aba.transform, false);
            var rect = listaObj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layout = listaObj.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            CriarCardBoss(listaObj.transform, "CHEFES EXCLUSIVOS (150x VIDA • 25% VELOCIDADE • AURA ELEMENTAL)",
                new Color(1.0f, 0.42f, 0.42f, 1f),
                "Cada fase possui um Chefe exclusivo com 3s de Alerta, aura na cor do elemento e derrota imediata na base. " +
                "Derrotá-lo desbloqueia sua versão jogável imediatamente na aba Personagens!");

            CriarCardBoss(listaObj.transform, "FASE 1: SUGURU GETO (ESCURIDÃO)  |  FASE 2: KILLUA ZOLDYCK (RAIO)",
                new Color(0.68f, 0.52f, 1.0f, 1f),
                "Geto: Summoner a cada 15s + QTE de bolinhas verdes (5/7/10 com UZUMAKI em 25% que destrói 2 torres). " +
                "Killua: Stun (2s) no mais próximo a cada 5s + QTE de setas (10/15 em 8s → teleporte 20%; 20 em 15s → destrói 2 mais próximos).");

            CriarCardBoss(listaObj.transform, "FASE 3: AKAINU (FOGO)  |  FASE 4: TOSHIRO HITSUGAYA (GELO)",
                new Color(1.0f, 0.52f, 0.24f, 1f),
                "Akainu: 3 poças de lava (-40% cadência), Fúria Vulcânica (15%→30% vel.) + QTE de ESPAÇO (10/15/30 em 10s). " +
                "Toshiro: Nevasca + Armadura de Gelo (10% escudo, cura 3%/s) + QTE de cristais de gelo (5/8/10 em 8s).");

            CriarCardBoss(listaObj.transform, "FASE 5: SEPHIROTH (LUZ ↔ ESCURIDÃO)",
                new Color(1.0f, 0.90f, 0.44f, 1f),
                "Alterna Luz (imune a lentidão, cura 8%, cega 2 torres) e Trevas (2 portais com modificadores garantidos) a cada 15s; " +
                "Distorção faz 2 torres aleatórias curarem o Boss a cada ataque por 5s (75%/50%/25%). Em 35% HP: SUPERNOVA (4 fendas + 4 letras em 10s).");

            CriarLinhaExplicacao(listaObj.transform, "CONTROLES DA PARTIDA",
                new Color(1.0f, 0.86f, 0.34f, 1f),
                "[1 - 5] Personagem   |   [Clique] Construir/Upgrade   |   [Espaço] Iniciar / QTE Akainu   |   " +
                "[Setas / Letras] QTEs   |   [>>] 2x   |   [Botão Reiniciar] Reiniciar Fase   |   [ESC / Botão Direito] Cancelar.");

            return aba;
        }

        // --- Auxiliares internos de UI ---

        private GameObject CriarContainerAba(Transform pai, string nome)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return obj;
        }

        private void CriarLinhaExplicacao(Transform pai, string titulo, Color corTitulo, string descricao)
        {
            var card = CriarPainel(pai, $"Info_{titulo}",
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.11f, 0.15f, 0.22f, 0.96f));

            CriarPainel(card.transform, "BarraLateral",
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(8f, 0f), corTitulo);

            CriarTexto(card.transform, "Titulo", titulo, 24, FontStyle.Bold,
                TextAnchor.UpperLeft, corTitulo,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -12f), new Vector2(-40f, 32f));

            CriarTexto(card.transform, "Descricao", descricao, 20, FontStyle.Normal,
                TextAnchor.UpperLeft, new Color(0.88f, 0.92f, 0.98f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -48f), new Vector2(-40f, -58f));
        }

        private void CriarCardInimigo(Transform pai, string titulo, Sprite spriteCirculo, Color corCirculo,
            float tamanhoCirculo, string descricao)
        {
            var card = CriarPainel(pai, $"CardInimigo_{titulo}",
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.11f, 0.15f, 0.22f, 0.96f));

            var circuloObj = new GameObject("AmostraCirculo");
            circuloObj.transform.SetParent(card.transform, false);
            var rectCirc = circuloObj.AddComponent<RectTransform>();
            rectCirc.anchorMin = new Vector2(0f, 0.5f);
            rectCirc.anchorMax = new Vector2(0f, 0.5f);
            rectCirc.pivot = new Vector2(0.5f, 0.5f);
            rectCirc.anchoredPosition = new Vector2(68f, 0f);
            rectCirc.sizeDelta = new Vector2(tamanhoCirculo, tamanhoCirculo);
            var imgCirc = circuloObj.AddComponent<Image>();
            imgCirc.sprite = spriteCirculo;
            imgCirc.color = corCirculo;
            imgCirc.raycastTarget = false;

            CriarTexto(card.transform, "Titulo", titulo, 24, FontStyle.Bold,
                TextAnchor.UpperLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(132f, -16f), new Vector2(-148f, 32f));

            CriarTexto(card.transform, "Descricao", descricao, 20, FontStyle.Normal,
                TextAnchor.UpperLeft, new Color(0.86f, 0.91f, 0.97f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(132f, -54f), new Vector2(-148f, -66f));
        }

        private void CriarCardBoss(Transform pai, string titulo, Color corTitulo, string descricao)
        {
            var card = CriarPainel(pai, $"CardBoss_{titulo}",
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.11f, 0.15f, 0.22f, 0.96f));

            // Mini bola preta com contorno discreto
            var borda = new GameObject("IconeBossBorda");
            borda.transform.SetParent(card.transform, false);
            var rectBorda = borda.AddComponent<RectTransform>();
            rectBorda.anchorMin = new Vector2(0f, 0.5f);
            rectBorda.anchorMax = new Vector2(0f, 0.5f);
            rectBorda.pivot = new Vector2(0.5f, 0.5f);
            rectBorda.anchoredPosition = new Vector2(58f, 0f);
            rectBorda.sizeDelta = new Vector2(76f, 76f);
            var imgBorda = borda.AddComponent<Image>();
            imgBorda.sprite = FabricaSprites.Circulo;
            imgBorda.color = corTitulo;
            imgBorda.raycastTarget = false;

            var miolo = new GameObject("IconeBossPreto");
            miolo.transform.SetParent(borda.transform, false);
            var rectMiolo = miolo.AddComponent<RectTransform>();
            rectMiolo.anchorMin = Vector2.zero;
            rectMiolo.anchorMax = Vector2.one;
            rectMiolo.offsetMin = new Vector2(5f, 5f);
            rectMiolo.offsetMax = new Vector2(-5f, -5f);
            var imgMiolo = miolo.AddComponent<Image>();
            imgMiolo.sprite = FabricaSprites.Circulo;
            imgMiolo.color = new Color(0.03f, 0.03f, 0.05f, 1f);
            imgMiolo.raycastTarget = false;

            CriarTexto(card.transform, "Titulo", titulo, 25, FontStyle.Bold,
                TextAnchor.UpperLeft, corTitulo,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(116f, -14f), new Vector2(-134f, 34f));

            CriarTexto(card.transform, "Descricao", descricao, 20, FontStyle.Normal,
                TextAnchor.UpperLeft, new Color(0.88f, 0.92f, 0.98f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(116f, -54f), new Vector2(-134f, -66f));
        }

        private GameObject CriarPainel(Transform pai, string nome, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color cor)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var img = obj.AddComponent<Image>();
            img.color = cor;
            return obj;
        }

        private Text CriarTexto(Transform pai, string nome, string conteudo, int tamanhoFonte, FontStyle estilo,
            TextAnchor alinhamento, Color cor, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var txt = obj.AddComponent<Text>();
            txt.font = _fonte;
            txt.text = conteudo;
            txt.fontSize = tamanhoFonte;
            txt.fontStyle = estilo;
            txt.alignment = alinhamento;
            txt.color = cor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private (Button, Text) CriarBotao(Transform pai, string nome, string rotulo, Color corFundo, int tamanhoFonte,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            UnityAction aoClicar)
        {
            var obj = CriarPainel(pai, nome, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, corFundo);
            var botao = obj.AddComponent<Button>();
            botao.onClick.AddListener(aoClicar);

            var txt = CriarTexto(obj.transform, "Rotulo", rotulo, tamanhoFonte, FontStyle.Bold,
                TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            return (botao, txt);
        }
    }
}
