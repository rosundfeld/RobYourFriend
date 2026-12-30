using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Zona de entrega: saque inteiro dentro e solto por um tempo é depositado e some.
    /// Só o servidor soma. O dono não entra na zona.
    /// </summary>
    public class Kombi : NetworkBehaviour
    {
        [Header("Configuração")]
        [SerializeField] private MatchSettingsSO settings;

        [Header("Ajuste")]
        [Tooltip("Raio da zona, em metros, a partir deste objeto.")]
        [SerializeField] private float radius = 2.5f;

        private readonly NetworkVariable<int> total = new();
        private readonly Collider[] found = new Collider[64];
        // Tempo de cada saque dentro da zona; o segundo é o rascunho do quadro atual.
        private Dictionary<GrabbableObject, float> inside = new();
        private Dictionary<GrabbableObject, float> next = new();

        public int Total => total.Value;
        public int Goal => settings.lootGoal;
        public bool IsGoalReached => total.Value >= settings.lootGoal;

        private void Update()
        {
            if (!IsSpawned) return;

            KeepOwnerOut();
            if (IsServer && (MatchManager.Instance == null || MatchManager.Instance.IsPlaying)) ServerDeposit();
        }

        public bool Contains(Vector3 point) =>
            Vector3.ProjectOnPlane(point - transform.position, Vector3.up).magnitude <= radius;

        public void ServerReset()
        {
            if (!IsServer) return;

            total.Value = 0;
            inside.Clear();
        }

        private void ServerDeposit()
        {
            // Objeto segurado está com os colisores desligados: a busca já o ignora.
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, found,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            next.Clear();
            for (int i = 0; i < count; i++)
            {
                if (found[i].attachedRigidbody == null) continue;
                if (!found[i].attachedRigidbody.TryGetComponent(out GrabbableObject loot)) continue;
                if (next.ContainsKey(loot) || !loot.IsSpawned || !loot.IsServer || loot.IsHeld || loot.Value <= 0) continue;
                if (!IsFullyInside(found[i].bounds)) continue;

                inside.TryGetValue(loot, out float seconds);
                seconds += Time.deltaTime;
                if (seconds < settings.depositSeconds)
                {
                    next.Add(loot, seconds);
                    continue;
                }

                total.Value += loot.Value;
                loot.NetworkObject.Despawn(); // Sumiu: não há como contar duas vezes nem recuperar.
            }
            (inside, next) = (next, inside);
        }

        private bool IsFullyInside(Bounds bounds)
        {
            Vector3 offset = bounds.center - transform.position;
            float reach = new Vector2(offset.x, offset.z).magnitude
                          + Mathf.Max(bounds.extents.x, bounds.extents.z);
            return reach <= radius;
        }

        // Quem move o personagem é o dono dele: cada tela só empurra o próprio jogador.
        private void KeepOwnerOut()
        {
            NetworkObject playerObject = NetworkManager.LocalClient?.PlayerObject;
            if (playerObject == null || !playerObject.TryGetComponent(out Player player)) return;
            if (player.Role != PlayerRole.Owner || !player.Controller.enabled) return;

            Vector3 offset = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
            float overlap = radius + player.Controller.radius - offset.magnitude;
            if (overlap <= 0f) return;

            Vector3 outward = offset.sqrMagnitude > 0.01f ? offset.normalized : Vector3.forward;
            player.Controller.Move(outward * overlap);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
