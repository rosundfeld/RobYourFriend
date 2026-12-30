using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Objeto que pode ser segurado por um jogador por vez.
    /// O servidor é o único que escreve quem segura; todas as telas derivam o resto desse valor,
    /// o que também cobre quem entra depois.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class GrabbableObject : NetworkBehaviour, IInteractable
    {
        private const ulong NoHolder = ulong.MaxValue;

        private readonly NetworkVariable<ulong> holderId = new(NoHolder);

        private Rigidbody body;
        private Collider[] colliders;
        private PlayerInteraction holder;
        private bool isHeld;

        public bool IsHeld => holderId.Value != NoHolder;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
        }

        public override void OnNetworkDespawn()
        {
            if (holder != null) holder.ClearHeldObject(this);
        }

        public void Interact(PlayerInteraction player) => GrabRpc();

        public void RequestDrop() => DropRpc(transform.position);

        // LateUpdate: roda depois do NetworkTransform, então o objeto segurado gruda na mão sem atraso.
        private void LateUpdate()
        {
            if (!IsSpawned) return;

            RefreshHolder();
            if (holder != null)
                transform.SetPositionAndRotation(holder.HoldPoint.position, holder.HoldPoint.rotation);
        }

        private void RefreshHolder()
        {
            PlayerInteraction next = FindHolder();

            // Quem segurava saiu da partida: solta o objeto.
            if (IsServer && next == null && IsHeld) holderId.Value = NoHolder;

            // isHeld cobre o caso do jogador destruído, que o Unity compara como igual a null.
            if (next == holder && isHeld == (next != null)) return;

            if (holder != null) holder.ClearHeldObject(this);
            holder = next;
            isHeld = next != null;
            if (holder != null) holder.SetHeldObject(this);

            // shortcut: segurado não colide (atravessa parede); trocar por mola física na carga em dupla (M1/M2).
            foreach (Collider part in colliders) part.enabled = !isHeld;
            if (IsServer) body.isKinematic = isHeld;
        }

        private PlayerInteraction FindHolder()
        {
            if (!IsHeld) return null;

            return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(holderId.Value, out NetworkObject player)
                ? player.GetComponent<PlayerInteraction>()
                : null;
        }

        [Rpc(SendTo.Server)]
        private void GrabRpc(RpcParams rpcParams = default)
        {
            if (IsHeld) return; // Quem chegou primeiro ao servidor leva.

            // O jogador vem do remetente da mensagem, nunca de um parâmetro que o cliente escolhe.
            if (!NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient client)) return;
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerInteraction player)) return;
            if (player.HeldObject != null || !player.IsWithinReach(transform.position)) return;

            holderId.Value = player.NetworkObjectId;
            RefreshHolder(); // Na hora, para um segundo pedido no mesmo quadro já ver a mão ocupada.
        }

        [Rpc(SendTo.Server)]
        private void DropRpc(Vector3 releasePosition, RpcParams rpcParams = default)
        {
            if (holder == null || holder.OwnerClientId != rpcParams.Receive.SenderClientId) return;

            PlayerInteraction previous = holder;
            holderId.Value = NoHolder;
            RefreshHolder();

            // Solta onde o dono via o objeto, desde que seja perto dele.
            if (previous.IsWithinReach(releasePosition)) transform.position = releasePosition;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }
}
