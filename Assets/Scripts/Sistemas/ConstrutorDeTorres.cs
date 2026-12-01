using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Mapa;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Interpreta entradas do jogador (New Input System) para:
    /// - Selecionar personagens/torres da barra inferior (cliques ou teclas 1-5)
    /// - Construir o personagem selecionado em slots livres usando seu Prefab
    /// - Clicar em torres existentes para exibir/ocultar o alcance (Range) via CentralDeAvisos
    /// </summary>
    public class ConstrutorDeTorres : MonoBehaviour
    {
        public const string CaminhoPrefabTorrePadrao = "Prefabs/CloudStrife";

        [Header("Personagens (Prefabs de Torres)")]
        [SerializeField] private List<Torre> personagensDisponiveis = new List<Torre>();
        [SerializeField] private GerenciadorDeOndas gerenciadorDeOndas;

        private Camera _cameraPrincipal;
        private SlotConstrucao _slotDestacado;
        private Torre _personagemSelecionado;
        private Torre _torreInspecionada;
        private int _ouroDisponivel;
        private int _contadorTorres;
        private bool _jogoEncerrado;
        private bool _qteAtivo;
        private bool _qteOrbesAtivo;
        private bool _usandoFallbackRuntime;
        private Torre _torreFallbackTemplate;

        public IReadOnlyList<Torre> PersonagensDisponiveis => personagensDisponiveis;
        public Torre PersonagemSelecionado => _personagemSelecionado;

        public void Configurar(GerenciadorDeOndas ondas)
        {
            gerenciadorDeOndas = ondas;
        }

        private void Awake()
        {
            _cameraPrincipal = Camera.main;
            GarantirPersonagensCarregados();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnOuroAlterado += AoOuroAlterado;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
            CentralDeAvisos.OnTorreSelecionada += AoTorreSelecionada;
            CentralDeAvisos.OnQteIniciado += AoQteIniciado;
            CentralDeAvisos.OnQteOrbesIniciado += AoQteOrbesIniciado;
            CentralDeAvisos.OnQteSolicitado += AoQteSolicitado;
            CentralDeAvisos.OnQteConcluido += AoQteConcluido;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnOuroAlterado -= AoOuroAlterado;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            CentralDeAvisos.OnTorreSelecionada -= AoTorreSelecionada;
            CentralDeAvisos.OnQteIniciado -= AoQteIniciado;
            CentralDeAvisos.OnQteOrbesIniciado -= AoQteOrbesIniciado;
            CentralDeAvisos.OnQteSolicitado -= AoQteSolicitado;
            CentralDeAvisos.OnQteConcluido -= AoQteConcluido;
        }

        private void OnDestroy()
        {
            if (_usandoFallbackRuntime && _torreFallbackTemplate != null)
                Destroy(_torreFallbackTemplate.gameObject);
        }

        private void GarantirPersonagensCarregados()
        {
            // Prioriza os personagens equipados pelo jogador na tela de Seleção de Personagens
            var equipados = GerenciadorDeEquipe.Equipados;
            if (equipados != null && equipados.Count > 0)
            {
                personagensDisponiveis.Clear();
                for (int i = 0; i < equipados.Count; i++)
                {
                    if (equipados[i] != null)
                        personagensDisponiveis.Add(equipados[i]);
                }
                return;
            }

            personagensDisponiveis.RemoveAll(p => p == null);

            if (personagensDisponiveis.Count == 0)
            {
                var prefabPadrao = Resources.Load<Torre>(CaminhoPrefabTorrePadrao);
                if (prefabPadrao != null)
                {
                    personagensDisponiveis.Add(prefabPadrao);
                }
                else
                {
                    // Fallback seguro caso os prefabs ainda não tenham sido gerados no Editor
                    var templateObj = new GameObject("PersonagemPadrao_Fallback");
                    templateObj.SetActive(false);
                    _torreFallbackTemplate = templateObj.AddComponent<Torre>();
                    _usandoFallbackRuntime = true;
                    personagensDisponiveis.Add(_torreFallbackTemplate);
                }
            }
        }

        public void AlternarSelecaoPersonagem(int indice)
        {
            if (_jogoEncerrado || indice < 0 || indice >= personagensDisponiveis.Count)
                return;

            Torre escolhido = personagensDisponiveis[indice];
            if (_personagemSelecionado == escolhido)
            {
                CancelarSelecaoPersonagem();
                return;
            }

            _personagemSelecionado = escolhido;
            // Oculta alcance de torre inspecionada ao entrar no modo de colocação
            if (_torreInspecionada != null)
                CentralDeAvisos.AvisarTorreSelecionada(null);

            CentralDeAvisos.AvisarPersonagemSelecionado(_personagemSelecionado);
            CentralDeAvisos.PublicarLog($"[Personagem] {_personagemSelecionado.NomePersonagem} selecionado ({_personagemSelecionado.CustoOuro} ouro)");
        }

        public void CancelarSelecaoPersonagem()
        {
            if (_personagemSelecionado == null)
                return;

            _personagemSelecionado = null;
            LimparDestaqueSlot();
            CentralDeAvisos.AvisarPersonagemSelecionado(null);
        }

        private void AoOuroAlterado(int ouroAtual)
        {
            _ouroDisponivel = ouroAtual;
            AtualizarDestaqueSlotAtual();
        }

        private void AoTorreSelecionada(Torre torre)
        {
            _torreInspecionada = torre;
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoEncerrado = true;
            _qteAtivo = false;
            _qteOrbesAtivo = false;
            _personagemSelecionado = null;
            LimparDestaqueSlot();
            CentralDeAvisos.AvisarPersonagemSelecionado(null);
            CentralDeAvisos.AvisarTorreSelecionada(null);
        }

        private void AoQteIniciado(Inimigo boss, char[] letras, float duracaoSegundos)
        {
            _qteAtivo = true;
        }

        private void AoQteOrbesIniciado(Inimigo boss, int quantidadeOrbes, float duracaoSegundos)
        {
            _qteOrbesAtivo = true;
            LimparDestaqueSlot();
        }

        private void AoQteSolicitado(DadosQteBoss dados)
        {
            if (dados == null) return;
            _qteAtivo = true;
            _qteOrbesAtivo = dados.Tipo == TipoQteBoss.OrbesVerdes
                || dados.Tipo == TipoQteBoss.CristaisGelo
                || dados.Tipo == TipoQteBoss.FendasELetras;
            LimparDestaqueSlot();
        }

        private void AoQteConcluido(Inimigo boss, bool sucesso)
        {
            _qteAtivo = false;
            _qteOrbesAtivo = false;
        }

        private void Update()
        {
            ProcessarAtalhosTeclado();

            if (_jogoEncerrado || _qteOrbesAtivo)
                return;

            ProcessarMouse();
        }

        private void ProcessarAtalhosTeclado()
        {
            if (_qteAtivo)
                return;

            var teclado = Keyboard.current;
            if (teclado == null) return;

            if (teclado.spaceKey.wasPressedThisFrame && !_jogoEncerrado)
            {
                if (gerenciadorDeOndas == null)
                    gerenciadorDeOndas = FindAnyObjectByType<GerenciadorDeOndas>();
                gerenciadorDeOndas?.IniciarProximaOnda();
            }

            if (_jogoEncerrado)
                return;

            if (teclado.escapeKey.wasPressedThisFrame)
            {
                CancelarSelecaoPersonagem();
                CentralDeAvisos.AvisarTorreSelecionada(null);
            }

            // Atalhos numéricos [1..5] para a barra de personagens
            if (teclado.digit1Key.wasPressedThisFrame) AlternarSelecaoPersonagem(0);
            else if (teclado.digit2Key.wasPressedThisFrame) AlternarSelecaoPersonagem(1);
            else if (teclado.digit3Key.wasPressedThisFrame) AlternarSelecaoPersonagem(2);
            else if (teclado.digit4Key.wasPressedThisFrame) AlternarSelecaoPersonagem(3);
            else if (teclado.digit5Key.wasPressedThisFrame) AlternarSelecaoPersonagem(4);
        }

        private void ProcessarMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (_cameraPrincipal == null)
                _cameraPrincipal = Camera.main;
            if (_cameraPrincipal == null) return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                CancelarSelecaoPersonagem();
                CentralDeAvisos.AvisarTorreSelecionada(null);
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                LimparDestaqueSlot();
                return;
            }

            Vector2 posTela = mouse.position.ReadValue();
            Vector3 posMundo = _cameraPrincipal.ScreenToWorldPoint(new Vector3(posTela.x, posTela.y, -_cameraPrincipal.transform.position.z));

            // Destaque de slots apenas quando há um personagem selecionado para colocação
            SlotConstrucao slotSobCursor = _personagemSelecionado != null ? EncontrarSlotLivreEm(posMundo) : null;
            if (slotSobCursor != _slotDestacado)
            {
                LimparDestaqueSlot();
                _slotDestacado = slotSobCursor;
                AtualizarDestaqueSlotAtual();
            }

            if (!mouse.leftButton.wasPressedThisFrame)
                return;

            // 1. Clique em torre já construída -> alterna exibição do alcance (Range)
            Torre torreClicada = EncontrarTorreEm(posMundo);
            if (torreClicada != null)
            {
                Torre proximoAlvo = (_torreInspecionada == torreClicada) ? null : torreClicada;
                CentralDeAvisos.AvisarTorreSelecionada(proximoAlvo);
                return;
            }

            // 2. Clique em slot livre -> constrói o personagem selecionado
            SlotConstrucao slotClicado = EncontrarSlotLivreEm(posMundo);
            if (slotClicado != null)
            {
                if (_personagemSelecionado != null)
                {
                    TentarConstruirTorre(slotClicado, _personagemSelecionado);
                }
                else
                {
                    CentralDeAvisos.AvisarTorreSelecionada(null);
                    CentralDeAvisos.PublicarLog("[Dica] Escolha um personagem na barra inferior (ou tecla 1) para posicionar.");
                }
                return;
            }

            // 3. Clique no vazio -> oculta alcance de qualquer torre selecionada
            if (_torreInspecionada != null)
                CentralDeAvisos.AvisarTorreSelecionada(null);
        }

        private SlotConstrucao EncontrarSlotLivreEm(Vector2 posMundo)
        {
            Collider2D[] colisores = Physics2D.OverlapPointAll(posMundo);
            for (int i = 0; i < colisores.Length; i++)
            {
                if (colisores[i].TryGetComponent<SlotConstrucao>(out var slot) && !slot.EstaOcupado)
                    return slot;
            }
            return null;
        }

        private Torre EncontrarTorreEm(Vector2 posMundo)
        {
            Collider2D[] colisores = Physics2D.OverlapPointAll(posMundo);
            for (int i = 0; i < colisores.Length; i++)
            {
                if (colisores[i].TryGetComponent<Torre>(out var torre))
                    return torre;
            }
            return null;
        }

        private void TentarConstruirTorre(SlotConstrucao slot, Torre prefabPersonagem)
        {
            int colocadas = Torre.ContarAtivasDoPersonagem(prefabPersonagem.NomePersonagem);
            int limite = prefabPersonagem.LimitePorMapa;
            if (colocadas >= limite)
            {
                CentralDeAvisos.PublicarLog($"[Limite] {prefabPersonagem.NomePersonagem} atingiu o limite no mapa ({colocadas}/{limite})!");
                return;
            }

            int custo = prefabPersonagem.CustoOuro;
            if (_ouroDisponivel < custo)
            {
                CentralDeAvisos.PublicarLog($"[Economia] Ouro insuficiente! {prefabPersonagem.NomePersonagem} custa {custo} ouro.");
                return;
            }

            _contadorTorres++;
            Torre novaTorre = Instantiate(prefabPersonagem, slot.transform.position, Quaternion.identity);
            novaTorre.gameObject.SetActive(true);
            novaTorre.name = $"{prefabPersonagem.NomePersonagem}_{_contadorTorres}";
            novaTorre.transform.localScale = Vector3.one;
            novaTorre.VincularSlot(slot);

            slot.MarcarOcupado();
            _slotDestacado = null;

            CentralDeAvisos.AvisarTorreConstruida(novaTorre, custo);
        }

        private void AtualizarDestaqueSlotAtual()
        {
            if (_slotDestacado == null)
                return;

            bool podeConstruir = false;
            if (_personagemSelecionado != null)
            {
                bool temOuro = _ouroDisponivel >= _personagemSelecionado.CustoOuro;
                bool dentroDoLimite = Torre.ContarAtivasDoPersonagem(_personagemSelecionado.NomePersonagem) < _personagemSelecionado.LimitePorMapa;
                podeConstruir = temOuro && dentroDoLimite;
            }
            _slotDestacado.DefinirDestaque(_personagemSelecionado != null, podeConstruir);
        }

        private void LimparDestaqueSlot()
        {
            if (_slotDestacado != null)
            {
                _slotDestacado.DefinirDestaque(false, false);
                _slotDestacado = null;
            }
        }
    }
}
