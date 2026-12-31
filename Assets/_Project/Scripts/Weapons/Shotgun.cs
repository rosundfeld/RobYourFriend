using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Shotgun do dono: um tiro, recarga manual (R). Qualquer acerto nocauteia. Só o servidor dispara.
    /// A munição fica no Player: trocar de ferramenta ou cair não recarrega.
    /// </summary>
    [RequireComponent(typeof(OwnerInventory))]
    public class Shotgun : NetworkBehaviour
    {
        private const float KickSeconds = 0.2f;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        [Header("Visual")]
        [Tooltip("Gira no coice e na recarga.")]
        [SerializeField] private Transform visual;
        [SerializeField] private Light muzzleFlash;

        private readonly NetworkVariable<bool> loaded = new(true);
        private readonly NetworkVariable<bool> reloading = new();
        private readonly Dictionary<PlayerStun, bool> hits = new(); // Alvo e se algum chumbo pegou na cabeça.

        private OwnerInventory inventory;
        private Player player;
        private float reloadEndTime;
        private float shotTime = -10f; // Local, só visual.
        private float reloadSeenAt; // Local, só para a barra de recarga.

        public bool IsLoaded => loaded.Value;
        public bool IsReloading => reloading.Value;
        public float ReloadProgress => reloading.Value ? Mathf.Clamp01((Time.time - reloadSeenAt) / settings.shotgunReloadSeconds) : 0f;

        private void Awake()
        {
            inventory = GetComponent<OwnerInventory>();
            player = GetComponent<Player>();
        }

        public override void OnNetworkSpawn()
        {
            reloading.OnValueChanged += Reloading_OnValueChanged;
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnAttackAction += GameInput_OnAttackAction;
        }

        public override void OnNetworkDespawn()
        {
            reloading.OnValueChanged -= Reloading_OnValueChanged;
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnAttackAction -= GameInput_OnAttackAction;
        }

        public void RequestFire(Vector3 direction) => FireRpc(direction);
        public void RequestReload() => ReloadRpc();

        /// <summary>Servidor: noite nova, arma carregada.</summary>
        public void ServerRefill()
        {
            if (!IsServer) return;

            loaded.Value = true;
            reloading.Value = false;
        }

        private void GameInput_OnAttackAction()
        {
            if (inventory.IsEquipped(OwnerTool.Shotgun)) RequestFire(player.Interaction.ViewPoint.forward);
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner && GameInput.Instance != null && GameInput.Instance.WasReloadPressed()
                && inventory.IsEquipped(OwnerTool.Shotgun)) RequestReload();
            Animate();
            if (!IsServer || !reloading.Value) return;

            // Trocou de ferramenta ou caiu no meio: a recarga se perde.
            if (!inventory.IsEquipped(OwnerTool.Shotgun))
            {
                reloading.Value = false;
            }
            else if (Time.time >= reloadEndTime)
            {
                loaded.Value = true;
                reloading.Value = false;
            }
        }

        private void Animate()
        {
            float kick = Mathf.Clamp01(1f - (Time.time - shotTime) / KickSeconds);
            muzzleFlash.enabled = Time.time - shotTime < 0.06f;
            // Recarga: cano abaixado.
            float angle = reloading.Value ? 45f : -kick * settings.shotgunRecoilDegrees * 2f;
            visual.localRotation = Quaternion.RotateTowards(visual.localRotation,
                Quaternion.Euler(angle, 0f, 0f), 720f * Time.deltaTime);
        }

        private void Reloading_OnValueChanged(bool _, bool isReloading)
        {
            if (!isReloading) return;

            reloadSeenAt = Time.time;
            Sfx.Play(SfxKind.Reload, transform.position);
        }

        private bool CanShoot(RpcParams rpcParams) =>
            rpcParams.Receive.SenderClientId == OwnerClientId && inventory.IsEquipped(OwnerTool.Shotgun);

        [Rpc(SendTo.Server)]
        private void ReloadRpc(RpcParams rpcParams = default)
        {
            if (loaded.Value || reloading.Value || !CanShoot(rpcParams)) return;

            reloadEndTime = Time.time + settings.shotgunReloadSeconds;
            reloading.Value = true;
        }

        [Rpc(SendTo.Server)]
        private void FireRpc(Vector3 direction, RpcParams rpcParams = default)
        {
            if (!CanShoot(rpcParams) || !loaded.Value || reloading.Value) return;
            if (!(direction.sqrMagnitude > 0.5f && direction.sqrMagnitude < 1.5f)) return;

            loaded.Value = false;
            Vector3 origin = player.Interaction.ViewPoint.position;
            Quaternion aim = Quaternion.LookRotation(direction);
            hits.Clear();
            for (int i = 0; i < settings.shotgunPellets; i++)
            {
                Vector2 spread = Random.insideUnitCircle * settings.shotgunSpread;
                if (!Physics.Raycast(origin, aim * Quaternion.Euler(spread.x, spread.y, 0f) * Vector3.forward,
                        out RaycastHit hit, settings.shotgunRange, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;

                if (hit.collider.TryGetComponent(out Chicken chicken))
                    chicken.ServerKnockOut(direction.normalized * settings.shotgunImpulse * 0.6f + Vector3.up);
                Player target = hit.collider.GetComponentInParent<Player>();
                if (target == null || target == player) continue;
                hits.TryGetValue(target.Stun, out bool head);
                hits[target.Stun] = head || target.Stun.IsHead(hit.point);
            }

            Vector3 impulse = Vector3.ProjectOnPlane(direction, Vector3.up).normalized * settings.shotgunImpulse
                              + Vector3.up * 2f;
            foreach (KeyValuePair<PlayerStun, bool> hit in hits)
                if (hit.Key.ServerKnockOut(impulse, hit.Value))
                    player.GetComponent<PlayerGrabber>().HitRpc(hit.Value);
            ShotRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void ShotRpc()
        {
            shotTime = Time.time;
            Sfx.Play(SfxKind.Shot, transform.position, 1f);
            if (IsOwner) player.Camera.Kick(settings.shotgunRecoilDegrees);
        }
    }
}
