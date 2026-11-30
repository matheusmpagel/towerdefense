using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Sensor puramente reativo acoplado ao alcance da torre.
    /// NÃO possui Update(): apenas reage aos callbacks físicos de entrada/saída do Unity
    /// e publica o acontecimento na CentralDeAvisos.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class SensorDeAlcance : MonoBehaviour
    {
        private Torre _torreDona;
        private CircleCollider2D _colisor;

        public void Configurar(Torre torreDona, float raioAlcance)
        {
            _torreDona = torreDona;
            _colisor = GetComponent<CircleCollider2D>();
            _colisor.isTrigger = true;
            _colisor.radius = raioAlcance;
        }

        public void AtualizarRaio(float novoRaio)
        {
            if (_colisor == null)
                _colisor = GetComponent<CircleCollider2D>();
            if (_colisor != null)
                _colisor.radius = novoRaio;
        }

        private void OnTriggerEnter2D(Collider2D outro)
        {
            if (_torreDona == null) return;
            if (outro.TryGetComponent<Inimigo>(out var inimigo) && inimigo.EstaVivo)
            {
                CentralDeAvisos.AvisarInimigoEntrouNoAlcance(_torreDona, inimigo);
            }
        }

        private void OnTriggerExit2D(Collider2D outro)
        {
            if (_torreDona == null) return;
            if (outro.TryGetComponent<Inimigo>(out var inimigo))
            {
                CentralDeAvisos.AvisarInimigoSaiuDoAlcance(_torreDona, inimigo);
            }
        }
    }
}
