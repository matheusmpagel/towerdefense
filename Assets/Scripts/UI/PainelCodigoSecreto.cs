using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TowerDefense.Sistemas;

namespace TowerDefense.UI
{
    /// <summary>
    /// Botão vermelho secreto no canto inferior direito da Tela de Personagens
    /// e página modal "DIGITE CÓDIGO SECRETO" para resgate de personagens ocultos.
    /// </summary>
    public class PainelCodigoSecreto : MonoBehaviour
    {
        private Font _fonte;
        private GameObject _paginaCodigo;
        private InputField _campoCodigo;
        private Text _textoFeedback;

        public void Construir(Transform telaPersonagensPai, Font fonte)
        {
            _fonte = fonte;

            // Botão vermelho secreto discreto no canto inferior direito da Tela de Personagens
            var bordaSecreta = CriarPainel(telaPersonagensPai, "BotaoCodigoSecreto",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, 24f), new Vector2(30f, 30f), new Color(0.95f, 0.24f, 0.28f, 0.85f));

            var mioloSecreto = CriarPainel(bordaSecreta.transform, "Miolo",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-4f, -4f), new Color(0.68f, 0.10f, 0.14f, 0.92f));

            var btnSecreto = bordaSecreta.AddComponent<Button>();
            btnSecreto.targetGraphic = mioloSecreto.GetComponent<Image>();
            btnSecreto.onClick.AddListener(Abrir);

            ConstruirPaginaCodigo(telaPersonagensPai);
        }

        private void ConstruirPaginaCodigo(Transform pai)
        {
            // Overlay escuro cobrindo toda a tela de personagens
            _paginaCodigo = CriarPainel(pai, "PaginaCodigoSecreto",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.06f, 0.90f));

            // Moldura central com borda vermelha
            var borda = CriarPainel(_paginaCodigo.transform, "MolduraCodigoSecreto",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(760f, 440f), new Color(0.90f, 0.20f, 0.26f, 0.96f));

            var fundo = CriarPainel(borda.transform, "FundoInterno",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-10f, -10f), new Color(0.08f, 0.09f, 0.14f, 0.98f));

            // Botão X no canto superior direito
            CriarBotao(fundo.transform, "BotaoFecharX", "X",
                new Color(0.72f, 0.18f, 0.22f, 1f), 24,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -16f), new Vector2(46f, 46f), Fechar);

            // Título
            var titulo = CriarTexto(fundo.transform, "TituloCodigoSecreto", "DIGITE CÓDIGO SECRETO", 34,
                TextAnchor.MiddleCenter, new Color(1.0f, 0.36f, 0.40f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -42f), new Vector2(-100f, 48f));
            titulo.fontStyle = FontStyle.Bold;

            CriarTexto(fundo.transform, "SubtituloCodigoSecreto",
                "Insira um código secreto para liberar personagens ocultos.", 19,
                TextAnchor.MiddleCenter, new Color(0.80f, 0.85f, 0.92f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(-80f, 30f));

            // Caixa do InputField
            var bordaInput = CriarPainel(fundo.transform, "BordaCampoCodigo",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 14f), new Vector2(560f, 68f), new Color(0.86f, 0.26f, 0.32f, 0.95f));

            var fundoInput = CriarPainel(bordaInput.transform, "CampoCodigo",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-6f, -6f), new Color(0.13f, 0.15f, 0.22f, 1f));

            var textoInput = CriarTexto(fundoInput.transform, "TextoDigitado", "", 28,
                TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-24f, -8f));
            textoInput.supportRichText = false;

            var placeholder = CriarTexto(fundoInput.transform, "Placeholder", "DIGITE O CÓDIGO AQUI...", 24,
                TextAnchor.MiddleCenter, new Color(0.52f, 0.58f, 0.68f, 0.75f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-24f, -8f));
            placeholder.fontStyle = FontStyle.Italic;

            _campoCodigo = fundoInput.AddComponent<InputField>();
            _campoCodigo.textComponent = textoInput;
            _campoCodigo.placeholder = placeholder;
            _campoCodigo.characterLimit = 32;
            _campoCodigo.contentType = InputField.ContentType.Alphanumeric;
            _campoCodigo.caretColor = new Color(1.0f, 0.45f, 0.48f, 1f);
            _campoCodigo.selectionColor = new Color(0.85f, 0.22f, 0.28f, 0.45f);
            _campoCodigo.onSubmit.AddListener(_ => AoConfirmarCodigo());

            // Feedback de validação
            _textoFeedback = CriarTexto(fundo.transform, "TextoFeedback", "", 19,
                TextAnchor.MiddleCenter, new Color(1.0f, 0.78f, 0.34f, 1f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -48f), new Vector2(-60f, 34f));

            // Botões CONFIRMAR e VOLTAR
            CriarBotao(fundo.transform, "BotaoConfirmar", "CONFIRMAR",
                new Color(0.80f, 0.18f, 0.24f, 1f), 24,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-120f, 38f), new Vector2(220f, 58f), AoConfirmarCodigo);

            CriarBotao(fundo.transform, "BotaoVoltar", "VOLTAR",
                new Color(0.24f, 0.28f, 0.38f, 1f), 24,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(120f, 38f), new Vector2(220f, 58f), Fechar);

            _paginaCodigo.SetActive(false);
        }

        public void Abrir()
        {
            if (_paginaCodigo == null) return;

            _paginaCodigo.SetActive(true);
            _paginaCodigo.transform.SetAsLastSibling();

            if (_textoFeedback != null)
                _textoFeedback.text = "";

            if (_campoCodigo != null)
            {
                _campoCodigo.text = "";
                _campoCodigo.ActivateInputField();
                _campoCodigo.Select();
            }
        }

        public void Fechar()
        {
            if (_paginaCodigo != null)
                _paginaCodigo.SetActive(false);
        }

        private void AoConfirmarCodigo()
        {
            if (_campoCodigo == null) return;

            string codigo = _campoCodigo.text != null ? _campoCodigo.text.Trim().ToUpperInvariant() : "";
            if (string.IsNullOrEmpty(codigo))
            {
                DefinirFeedback("Digite um código antes de confirmar.", new Color(1.0f, 0.78f, 0.34f, 1f));
                return;
            }

            if (GerenciadorDeEquipe.TentarResgatarCodigoSecreto(codigo, out string nomeLiberado, out bool jaEstava))
            {
                string msg = jaEstava
                    ? $"Personagem secreto '{nomeLiberado}' já está liberado na loja!"
                    : $"PERSONAGEM SECRETO LIBERADO: {nomeLiberado}! (Filtro: PERSONAGEM SECRETA)";
                DefinirFeedback(msg, new Color(0.28f, 0.96f, 0.50f, 1f));
                _campoCodigo.text = "";
            }
            else
            {
                DefinirFeedback("Código inválido ou não reconhecido.", new Color(1.0f, 0.38f, 0.40f, 1f));
            }
        }

        private void DefinirFeedback(string mensagem, Color cor)
        {
            if (_textoFeedback == null) return;
            _textoFeedback.text = mensagem;
            _textoFeedback.color = cor;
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

        private void CriarBotao(Transform pai, string nome, string rotulo, Color corFundo, int tamanhoFonte,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            UnityAction aoClicar)
        {
            var obj = CriarPainel(pai, nome, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, corFundo);
            var botao = obj.AddComponent<Button>();
            botao.onClick.AddListener(aoClicar);

            CriarTexto(obj.transform, "Rotulo", rotulo, tamanhoFonte, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
        }
    }
}
