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
    /// Interpreta entradas do jogador (New Input System) para construir torres em slots livres,
    /// iniciar ondas (Espaço) e reiniciar o jogo (R).
    /// Mantém o ouro em cache reagindo ao evento OnOuroAlterado da CentralDeAvisos.
    /// </summary>
    public class ConstrutorDeTorres : MonoBehaviour
    {
        [SerializeField] private int custoTorre = 50;
        [SerializeField] private GerenciadorDeOndas gerenciadorDeOndas;

        private Camera _cameraPrincipal;
        private SlotConstrucao _slotDestacado;
        private int _ouroDisponivel;
        private int _contadorTorres;
        private bool _jogoEncerrado;

        public int CustoTorre => custoTorre;

        public void Configurar(GerenciadorDeOndas ondas)
        {
            gerenciadorDeOndas = ondas;
        }

        private void Awake()
        {
            _cameraPrincipal = Camera.main;
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnOuroAlterado += AoOuroAlterado;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnOuroAlterado -= AoOuroAlterado;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        private void AoOuroAlterado(int ouroAtual)
        {
            _ouroDisponivel = ouroAtual;
            if (_slotDestacado != null)
                _slotDestacado.DefinirDestaque(true, _ouroDisponivel >= custoTorre);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoEncerrado = true;
            LimparDestaque();
        }

        private void Update()
        {
            ProcessarAtalhosTeclado();

            if (_jogoEncerrado)
                return;

            ProcessarMouse();
        }

        private void ProcessarAtalhosTeclado()
        {
            var teclado = Keyboard.current;
            if (teclado == null) return;

            if (teclado.spaceKey.wasPressedThisFrame && !_jogoEncerrado)
            {
                if (gerenciadorDeOndas == null)
                    gerenciadorDeOndas = FindFirstObjectByType<GerenciadorDeOndas>();
                gerenciadorDeOndas?.IniciarProximaOnda();
            }

            if (teclado.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void ProcessarMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (_cameraPrincipal == null)
                _cameraPrincipal = Camera.main;
            if (_cameraPrincipal == null) return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                LimparDestaque();
                return;
            }

            Vector2 posTela = mouse.position.ReadValue();
            Vector3 posMundo = _cameraPrincipal.ScreenToWorldPoint(new Vector3(posTela.x, posTela.y, -_cameraPrincipal.transform.position.z));

            SlotConstrucao slotSobCursor = EncontrarSlotEm(posMundo);

            if (slotSobCursor != _slotDestacado)
            {
                LimparDestaque();
                _slotDestacado = slotSobCursor;
                if (_slotDestacado != null)
                    _slotDestacado.DefinirDestaque(true, _ouroDisponivel >= custoTorre);
            }

            if (mouse.leftButton.wasPressedThisFrame && slotSobCursor != null && !slotSobCursor.EstaOcupado)
            {
                TentarConstruirTorre(slotSobCursor);
            }
        }

        private SlotConstrucao EncontrarSlotEm(Vector2 posMundo)
        {
            // Usa OverlapPointAll para que sensores de alcance de torres vizinhas nunca bloqueiem o clique no slot.
            Collider2D[] colisores = Physics2D.OverlapPointAll(posMundo);
            for (int i = 0; i < colisores.Length; i++)
            {
                if (colisores[i].TryGetComponent<SlotConstrucao>(out var slot) && !slot.EstaOcupado)
                    return slot;
            }
            return null;
        }

        private void TentarConstruirTorre(SlotConstrucao slot)
        {
            if (_ouroDisponivel < custoTorre)
            {
                CentralDeAvisos.PublicarLog($"[Economia] Ouro insuficiente! Precisa de {custoTorre} ouro.");
                return;
            }

            _contadorTorres++;
            var torreObj = new GameObject($"Torre_{_contadorTorres}");
            torreObj.transform.position = slot.transform.position;
            torreObj.transform.localScale = Vector3.one;

            var torre = torreObj.AddComponent<Torre>();
            slot.MarcarOcupado();
            _slotDestacado = null;

            CentralDeAvisos.AvisarTorreConstruida(torre, custoTorre);
        }

        private void LimparDestaque()
        {
            if (_slotDestacado != null)
            {
                _slotDestacado.DefinirDestaque(false, false);
                _slotDestacado = null;
            }
        }
    }
}
