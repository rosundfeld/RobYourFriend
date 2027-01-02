using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Balde ensaboado do dono: pega do estoque, arremessa, e a poça fica no chão a partida toda.
    /// Quem entra nela andando escorrega, dono inclusive.
    /// </summary>
    public partial class MatchManager
    {
        private const float MinGroundNormal = 0.7f; // Acima de ~45° é parede.
        private const float SoapBelow = -0.4f;
        private const float SoapAbove = 0.6f; // Pulando passa por cima.

        private readonly NetworkVariable<int> soapStock = new();
        private readonly NetworkList<Vector3> soaps = new();
        private readonly NetworkList<Quaternion> soapTilts = new();
        private readonly NetworkVariable<int> bucketsOut = new();

        private readonly List<Bell> soapViews = new();
        private readonly List<GrabbableObject> buckets = new(); // Servidor.
        private readonly HashSet<(int, ulong)> onSoap = new(); // Servidor: escorrega só ao entrar.
        private readonly Dictionary<ulong, Vector3> lastPositions = new(); // Servidor.

        public int SoapStock => soapStock.Value;
        public int SoapsPlaced => soaps.Count;
        public int SoapsOwned => SoapStock + SoapsPlaced + bucketsOut.Value;
        public int SoapPrice => settings.soapCost;
        public int MaxSoaps => settings.maxSoaps;

        /// <summary>Tira um balde do estoque direto para a mão do dono.</summary>
        public void PlaceSoap()
        {
            if (SoapStock > 0) TakeBucketRpc();
        }

        private void ServerBuySoap(Player player)
        {
            if (player.Role != PlayerRole.Owner || SoapsOwned >= settings.maxSoaps || ownerCash.Value < settings.soapCost) return;

            ownerCash.Value -= settings.soapCost;
            soapStock.Value++;
        }

        [Rpc(SendTo.Server)]
        private void TakeBucketRpc(RpcParams rpcParams = default)
        {
            if (soapStock.Value <= 0 || Phase is not (MatchPhase.Shop or MatchPhase.Preparation or MatchPhase.Night)) return;
            if (!TryGetSender(rpcParams, out Player player) || player.Role != PlayerRole.Owner) return;
            if (!player.Stun.IsNormal || Van.IsSeated(player) || player.Carry.IsCarrying || player.Interaction.HeldObject != null) return;

            Vector3 position = player.Interaction.ViewPoint.position + player.transform.forward;
            GrabbableObject bucket = Instantiate(settings.bucketPrefab, position, Quaternion.identity);
            bucket.NetworkObject.Spawn(true);
            bucket.GetComponent<SoapBucket>().Match = this;
            bucket.ServerGive(player.Interaction);
            buckets.Add(bucket);
            soapStock.Value--;
            bucketsOut.Value = buckets.Count;
        }

        /// <summary>Servidor: derrama no chão sob o ponto de impacto. Falso se não houver chão ali.</summary>
        public bool ServerSpill(GrabbableObject bucket, Vector3 impact)
        {
            if (!IsServer) return false;
            // Na entrega não vira armadilha: o balde volta ao estoque, senão ficaria perdido lá dentro.
            if (IsNearDelivery(impact))
            {
                soapStock.Value++;
                RemoveBucket(bucket);
                return true;
            }
            if (!TryFindGround(impact, out RaycastHit ground)) return false;

            soaps.Add(ground.point);
            soapTilts.Add(Quaternion.FromToRotation(Vector3.up, ground.normal));
            // Quem já estava embaixo não escorrega parado: só quem entrar.
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (IsInSoap(soaps.Count - 1, playerObject.transform.position))
                    onSoap.Add((soaps.Count - 1, playerObject.NetworkObjectId));
            SpillRpc(soaps.Count - 1);
            RemoveBucket(bucket);
            return true;
        }

        private void RemoveBucket(GrabbableObject bucket)
        {
            buckets.Remove(bucket);
            bucketsOut.Value = buckets.Count;
            bucket.NetworkObject.Despawn();
        }

        private bool TryFindGround(Vector3 from, out RaycastHit ground)
        {
            ground = default;
            float nearest = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(from + Vector3.up * 0.5f, Vector3.down,
                         settings.groundDetectionDistance + 0.5f, settings.groundLayer, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.rigidbody != null || hit.normal.y < MinGroundNormal) continue;
                if (hit.collider.GetComponentInParent<Player>() != null) continue;

                nearest = hit.distance;
                ground = hit;
            }
            return nearest < float.MaxValue;
        }

        private bool IsInSoap(int index, Vector3 feet)
        {
            Vector3 local = Quaternion.Inverse(soapTilts[index]) * (feet - soaps[index]);
            return local.y > SoapBelow && local.y < SoapAbove
                && new Vector2(local.x, local.z).sqrMagnitude < settings.soapRadius * settings.soapRadius;
        }

        private void SyncSoaps()
        {
            int count = Mathf.Min(soaps.Count, soapTilts.Count);
            if (soapViews.Count > count) ClearSoaps();
            while (soapViews.Count < count)
            {
                Bell view = Instantiate(settings.soapPrefab, soaps[soapViews.Count], soapTilts[soapViews.Count]);
                // O prefab tem raio 1.
                view.transform.localScale = new Vector3(settings.soapRadius, 1f, settings.soapRadius);
                soapViews.Add(view);
            }
        }

        private void ClearSoaps()
        {
            foreach (Bell soap in soapViews)
                if (soap != null) Destroy(soap.gameObject);
            soapViews.Clear();
        }

        private void ServerResetSoaps()
        {
            foreach (GrabbableObject bucket in buckets)
                if (bucket != null && bucket.IsSpawned) bucket.NetworkObject.Despawn();
            buckets.Clear();
            bucketsOut.Value = 0;
            soapStock.Value = 0;
            soaps.Clear();
            soapTilts.Clear();
            onSoap.Clear();
            lastPositions.Clear();
        }

        private void ServerCheckSoaps()
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player)) continue;

                Vector3 position = player.transform.position;
                ulong id = player.NetworkObjectId;
                Vector3 moved = lastPositions.TryGetValue(id, out Vector3 last)
                    ? Vector3.ProjectOnPlane(position - last, Vector3.up) : Vector3.zero;
                lastPositions[id] = position;

                for (int i = 0; i < soaps.Count; i++)
                {
                    var key = (i, id);
                    if (!IsInSoap(i, position) || Van.IsSeated(player)) onSoap.Remove(key);
                    else if (onSoap.Add(key))
                        player.Stun.ServerKnockOut(moved.normalized * settings.soapSlipImpulse + Vector3.up * 2f,
                            duration: settings.slipDuration);
                }
            }
        }

        [Rpc(SendTo.Everyone)]
        private void SpillRpc(int index)
        {
            SyncSoaps();
            if (index < soapViews.Count) soapViews[index].Ring();
        }
    }
}
