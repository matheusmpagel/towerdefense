using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TowerDefense.Combate;
using TowerDefense.Combate.Poderes;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    /// <summary>
    /// Painel detalhado exibido ao clicar em qualquer torre no mapa.
    /// Mostra sprite, nome, categorias bem definidas (Elemento, Dano, Alcance, Cadência, Investido),
    /// botão de Upgrade (+20% em todos os atributos e -20% na cadência, até 3x), botão de Vender (50% do investido) e botão X.
    /// 100% movido a eventos da CentralDeAvisos (sem Update()).
    /// </summary>
    public class PainelInspecaoTorre : MonoBehaviour
    {
        private Font _fonte;
        private Torre _torreAtual;
        private int _ouroAtual;

        private GameObject _raizPainel;
        private Image _imagemSpriteTorre;
        private Text _textoNome;
        private Text _textoSubtituloUpgrades;
        private BadgeElementoUI _badgeElemento;

        private Text _valorDano;
        private Text _valorAlcance;
        private Text _valorCadencia;
        private Text _valorLimite;
        private Text _valorInvestido;
        private Text _valorNomePoder;
        private Text _valorDescricaoPoder;

        private Button _botaoUpgrade;
        private Image _fundoBotaoUpgrade;
        private Text _textoBotaoUpgrade;

        private Button _botaoVender;
        private Text _textoBotaoVender;

        public void Construir(Transform canvasPai, Font fonte, int ouroInicial)
        {
            _fonte = fonte;
            _ouroAtual = ouroInicial;

            // Painel principal ancorado no lado direito da tela
            _raizPainel = CriarPainel(canvasPai, "PainelDetalhesTorre",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 18f), new Vector2(404f, 548f), new Color(0.07f, 0.10f, 0.15f, 0.96f));

            // Borda superior decorativa
            CriarPainel(_raizPainel.transform, "FaixaTopo",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 5f), new Color(0.28f, 0.72f, 1.0f, 0.95f));

            // Botão X para fechar (canto superior direito)
            var (btnFechar, _) = CriarBotao(_raizPainel.transform, "BotaoFechar", "X",
                new Color(0.76f, 0.22f, 0.26f, 0.95f), 22,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-12f, -14f), new Vector2(40f, 40f),
                () => CentralDeAvisos.AvisarTorreSelecionada(null));
            btnFechar.name = "BotaoFecharX";

            // Quadro com Sprite da torre
            var molduraSprite = CriarPainel(_raizPainel.transform, "MolduraSprite",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -18f), new Vector2(74f, 74f), new Color(0.12f, 0.16f, 0.24f, 1f));

            var spriteObj = new GameObject("SpriteTorre");
            spriteObj.transform.SetParent(molduraSprite.transform, false);
            var spriteRect = spriteObj.AddComponent<RectTransform>();
            spriteRect.anchorMin = new Vector2(0.5f, 0.5f);
            spriteRect.anchorMax = new Vector2(0.5f, 0.5f);
            spriteRect.pivot = new Vector2(0.5f, 0.5f);
            spriteRect.sizeDelta = new Vector2(52f, 52f);
            _imagemSpriteTorre = spriteObj.AddComponent<Image>();
            _imagemSpriteTorre.preserveAspect = true;

            // Nome, contador de upgrades e círculo do elemento
            _textoNome = CriarTexto(_raizPainel.transform, "NomeTorre", "Torre", 24, TextAnchor.MiddleLeft,
                Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(104f, -20f), new Vector2(-216f, 34f));

            _textoSubtituloUpgrades = CriarTexto(_raizPainel.transform, "SubtituloUpgrades", "Upgrades: 0 / 3", 17,
                TextAnchor.MiddleLeft, new Color(0.55f, 0.82f, 1.0f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(104f, -54f), new Vector2(-216f, 26f));

            _badgeElemento = PainelGuiaDoJogo.CriarBadgeElemento(
                _raizPainel.transform, "BadgeElementoTorre",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-60f, -14f), 40f, Elemento.Raio);

            // Título da seção de atributos
            CriarTexto(_raizPainel.transform, "TituloAtributos", "ATRIBUTOS DA TORRE", 15, TextAnchor.MiddleLeft,
                new Color(0.62f, 0.72f, 0.85f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(-36f, 22f));

            // Categorias bem definidas de atributos
            float y = -128f;
            float passo = 34f;
            _valorDano = CriarLinhaAtributo(_raizPainel.transform, "DANO", new Color(1.0f, 0.48f, 0.36f, 1f), y);
            _valorAlcance = CriarLinhaAtributo(_raizPainel.transform, "ALCANCE", new Color(0.42f, 0.82f, 1.0f, 1f), y - passo * 1);
            _valorCadencia = CriarLinhaAtributo(_raizPainel.transform, "CADÊNCIA", new Color(1.0f, 0.86f, 0.38f, 1f), y - passo * 2);
            _valorLimite = CriarLinhaAtributo(_raizPainel.transform, "LIMITE NO MAPA", new Color(0.84f, 0.66f, 1.0f, 1f), y - passo * 3);
            _valorInvestido = CriarLinhaAtributo(_raizPainel.transform, "TOTAL INVESTIDO", new Color(1.0f, 0.80f, 0.26f, 1f), y - passo * 4);

            // Caixa com o Poder Passivo da torre
            var caixaPoder = CriarPainel(_raizPainel.transform, "PainelPoderTorre",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -304f), new Vector2(368f, 104f), new Color(0.10f, 0.14f, 0.22f, 0.96f));

            _valorNomePoder = CriarTexto(caixaPoder.transform, "NomePoderTorre", "PODER", 15, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.86f, 0.34f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -6f), new Vector2(-20f, 22f));
            _valorNomePoder.fontStyle = FontStyle.Bold;

            _valorDescricaoPoder = CriarTexto(caixaPoder.transform, "DescricaoPoderTorre", "-", 13, TextAnchor.UpperLeft,
                new Color(0.84f, 0.90f, 0.96f, 0.96f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -30f), new Vector2(-20f, -36f));

            // Descrição resumida do efeito do upgrade
            CriarTexto(_raizPainel.transform, "InfoUpgrade", "Upgrade: Dano/Alcance +20% | Cadência -20%", 13,
                TextAnchor.MiddleCenter, new Color(0.70f, 0.84f, 0.96f, 0.95f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -414f), new Vector2(368f, 18f));

            // Botão Upgrade principal (aplica direto em todos os atributos)
            (_botaoUpgrade, _textoBotaoUpgrade) = CriarBotao(_raizPainel.transform, "BotaoUpgrade",
                "Upgrade 1/3 ($50)", new Color(0.18f, 0.54f, 0.86f, 1f), 20,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -436f), new Vector2(368f, 44f),
                AoClicarUpgrade);
            _fundoBotaoUpgrade = _botaoUpgrade.GetComponent<Image>();

            // Botão Vender na base do painel
            (_botaoVender, _textoBotaoVender) = CriarBotao(_raizPainel.transform, "BotaoVender",
                "Vender (+$25)", new Color(0.74f, 0.24f, 0.24f, 1f), 20,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(368f, 42f),
                AoClicarVender);

            _raizPainel.SetActive(false);
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnTorreSelecionada += AoTorreSelecionada;
            CentralDeAvisos.OnTorreAtualizada += AoTorreAtualizada;
            CentralDeAvisos.OnTorreConstruida += AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreVendida += AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreDestruidaPorBoss += AoTorreDestruida;
            CentralDeAvisos.OnOuroAlterado += AoOuroAlterado;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnTorreSelecionada -= AoTorreSelecionada;
            CentralDeAvisos.OnTorreAtualizada -= AoTorreAtualizada;
            CentralDeAvisos.OnTorreConstruida -= AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreVendida -= AoQuantidadeTorresAlterada;
            CentralDeAvisos.OnTorreDestruidaPorBoss -= AoTorreDestruida;
            CentralDeAvisos.OnOuroAlterado -= AoOuroAlterado;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        private void AoQuantidadeTorresAlterada(Torre torre, int valor)
        {
            if (_torreAtual != null && _raizPainel != null && _raizPainel.activeSelf)
                AtualizarVisual();
        }

        private void AoTorreDestruida(Inimigo boss, Torre torre)
        {
            if (_torreAtual != null && _torreAtual != torre && _raizPainel != null && _raizPainel.activeSelf)
            {
                int ativas = Torre.ContarAtivasDoPersonagem(_torreAtual.NomePersonagem, ignorar: torre);
                _valorLimite.text = $"{ativas} / {_torreAtual.LimitePorMapa}";
            }
        }

        // --- Reações aos eventos ---

        private void AoTorreSelecionada(Torre torre)
        {
            _torreAtual = torre;

            if (_raizPainel == null) return;

            if (_torreAtual == null)
            {
                _raizPainel.SetActive(false);
                return;
            }

            _raizPainel.SetActive(true);
            AtualizarVisual();
        }

        private void AoTorreAtualizada(Torre torre, int custoUpgrade)
        {
            if (torre == _torreAtual && _torreAtual != null)
            {
                AtualizarVisual();
            }
        }

        private void AoOuroAlterado(int ouroAtual)
        {
            _ouroAtual = ouroAtual;
            if (_torreAtual != null && _raizPainel != null && _raizPainel.activeSelf)
                AtualizarEstadoBotoes();
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _torreAtual = null;
            if (_raizPainel != null)
                _raizPainel.SetActive(false);
        }

        // --- Ações dos botões ---

        private void AoClicarUpgrade()
        {
            if (_torreAtual == null || !_torreAtual.PodeFazerUpgrade)
                return;

            int custo = _torreAtual.CustoProximoUpgrade;
            if (_ouroAtual < custo)
            {
                CentralDeAvisos.PublicarLog($"[Upgrade] Ouro insuficiente! Precisa de ${custo}.");
                return;
            }

            _torreAtual.AplicarUpgrade();
        }

        private void AoClicarVender()
        {
            if (_torreAtual == null)
                return;

            _torreAtual.Vender();
        }

        // --- Atualização visual ---

        private void AtualizarVisual()
        {
            if (_torreAtual == null) return;

            _imagemSpriteTorre.sprite = _torreAtual.SpriteVisual;
            _imagemSpriteTorre.color = _torreAtual.CorBase;
            _textoNome.text = _torreAtual.NomePersonagem;
            _textoSubtituloUpgrades.text = $"Upgrades: {_torreAtual.UpgradesFeitos} / {Torre.MaxUpgrades}";

            _badgeElemento.DefinirElementos(_torreAtual.Elemento, _torreAtual.TemElementoSecundario, _torreAtual.ElementoSecundario);
            _valorDano.text = $"{_torreAtual.DanoPorTiro}";
            _valorAlcance.text = $"{_torreAtual.Alcance:0.00}";
            float tirosPorSegundo = _torreAtual.IntervaloDisparo > 0f ? 1f / _torreAtual.IntervaloDisparo : 0f;
            _valorCadencia.text = $"{_torreAtual.IntervaloDisparo:0.00}s ({tirosPorSegundo:0.0}/s)";
            int ativas = Torre.ContarAtivasDoPersonagem(_torreAtual.NomePersonagem);
            _valorLimite.text = $"{ativas} / {_torreAtual.LimitePorMapa}";
            _valorInvestido.text = $"${_torreAtual.TotalInvestido}";

            var poder = _torreAtual.GetComponent<PoderPersonagem>();
            if (poder != null)
            {
                string statusPoder;
                if (poder.TemSegundoPoder)
                {
                    if (poder.SegundoPoderDesbloqueado)
                    {
                        statusPoder = "[ATIVO 2/2]";
                        _valorNomePoder.color = new Color(0.32f, 0.94f, 0.56f, 1f);
                    }
                    else if (poder.PoderPrincipalDesbloqueado)
                    {
                        statusPoder = $"[1º ATIVO | 2º NO UPG {poder.NivelSegundoPoder}]";
                        _valorNomePoder.color = new Color(1.0f, 0.86f, 0.34f, 1f);
                    }
                    else
                    {
                        statusPoder = $"[UPG {poder.NivelDesbloqueio} e {poder.NivelSegundoPoder}]";
                        _valorNomePoder.color = new Color(0.66f, 0.72f, 0.82f, 1f);
                    }
                }
                else
                {
                    if (poder.PoderPrincipalDesbloqueado)
                    {
                        statusPoder = "[ATIVO]";
                        _valorNomePoder.color = new Color(0.32f, 0.94f, 0.56f, 1f);
                    }
                    else
                    {
                        statusPoder = $"[BLOQUEADO - UPG {poder.NivelDesbloqueio}]";
                        _valorNomePoder.color = new Color(0.66f, 0.72f, 0.82f, 1f);
                    }
                }

                _valorNomePoder.text = $"{poder.NomePoder} {statusPoder}";
                _valorDescricaoPoder.text = string.IsNullOrEmpty(poder.Descricao) ? "Habilidade passiva ativa." : poder.Descricao;
            }
            else
            {
                _valorNomePoder.color = new Color(0.66f, 0.72f, 0.82f, 1f);
                _valorNomePoder.text = "PODER: Nenhum";
                _valorDescricaoPoder.text = "Personagem sem habilidade passiva adicional.";
            }

            _textoBotaoVender.text = $"Vender  (+${_torreAtual.ValorVenda})";

            AtualizarEstadoBotoes();
        }

        private void AtualizarEstadoBotoes()
        {
            if (_torreAtual == null) return;

            if (!_torreAtual.PodeFazerUpgrade)
            {
                _botaoUpgrade.interactable = false;
                _textoBotaoUpgrade.text = $"Upgrade Máximo ({Torre.MaxUpgrades}/{Torre.MaxUpgrades})";
                _fundoBotaoUpgrade.color = new Color(0.24f, 0.28f, 0.34f, 0.9f);
                return;
            }

            int custo = _torreAtual.CustoProximoUpgrade;
            bool podePagar = _ouroAtual >= custo;
            _botaoUpgrade.interactable = podePagar;
            _textoBotaoUpgrade.text = $"Upgrade {_torreAtual.UpgradesFeitos + 1}/{Torre.MaxUpgrades}  (${custo})";
            _fundoBotaoUpgrade.color = podePagar
                ? new Color(0.18f, 0.56f, 0.88f, 1f)
                : new Color(0.32f, 0.30f, 0.34f, 0.85f);
        }

        // --- Auxiliares de UI ---

        private Text CriarLinhaAtributo(Transform pai, string categoria, Color corValor, float posY)
        {
            var linha = CriarPainel(pai, $"Linha_{categoria}",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, posY), new Vector2(368f, 30f), new Color(0.11f, 0.14f, 0.21f, 0.92f));

            CriarTexto(linha.transform, "Categoria", categoria, 16, TextAnchor.MiddleLeft,
                new Color(0.75f, 0.82f, 0.90f, 0.95f),
                new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 0.5f),
                new Vector2(12f, 0f), Vector2.zero);

            return CriarTexto(linha.transform, "Valor", "-", 17, TextAnchor.MiddleRight,
                corValor,
                new Vector2(0.45f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-12f, 0f), Vector2.zero);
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

        private Text CriarTexto(Transform pai, string nome, string conteudo, int tamanhoFonte,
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
            txt.alignment = alinhamento;
            txt.color = cor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private (Button, Text) CriarBotao(Transform pai, string nome, string rotulo, Color corFundo, int tamanhoFonte,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            UnityAction aoClicar)
        {
            var obj = CriarPainel(pai, nome, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, corFundo);
            var botao = obj.AddComponent<Button>();
            botao.onClick.AddListener(aoClicar);

            var txt = CriarTexto(obj.transform, "Rotulo", rotulo, tamanhoFonte, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            return (botao, txt);
        }
    }
}
