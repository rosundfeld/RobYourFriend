using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Vivox;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Voz por proximidade (Vivox) no canal da sala. O ouvido e a boca ficam na câmera do jogador,
    /// então nocauteado e preso continuam falando de onde estão.
    /// Precisa do login no Unity Services já feito.
    /// </summary>
    [Serializable]
    public class VoiceChat
    {
        private const float PositionInterval = 0.15f;

        [Tooltip("Metros em que a voz chega a zero.")]
        [Range(5, 60)][SerializeField] private int audibleDistance = 20;
        [Tooltip("Até esta distância a voz sai no volume máximo.")]
        [Range(1, 10)][SerializeField] private int fullVolumeDistance = 2;
        [Tooltip("Quão rápido o volume cai entre as duas distâncias.")]
        [Range(0.1f, 3f)][SerializeField] private float fade = 1f;

        private string wantedChannel;
        private float nextPositionTime;

        public string Status { get; private set; } = string.Empty;

        public async Task JoinAsync(string channel)
        {
            wantedChannel = channel;
            Status = "Voz: conectando...";
            try
            {
                if (!VivoxService.Instance.IsLoggedIn)
                {
                    await VivoxService.Instance.InitializeAsync();
                    await VivoxService.Instance.LoginAsync();
                }
                // A partida pode ter acabado enquanto o login respondia.
                if (wantedChannel != channel) return;

                var properties = new Channel3DProperties(audibleDistance, fullVolumeDistance, fade, AudioFadeModel.LinearByDistance);
                await VivoxService.Instance.JoinPositionalChannelAsync(channel, ChatCapability.AudioOnly, properties);
                if (wantedChannel != channel) await VivoxService.Instance.LeaveChannelAsync(channel);
                else Status = "Voz: ligada";
            }
            catch (Exception exception)
            {
                // Sem voz o jogo continua.
                Debug.LogWarning($"Voz indisponível: {exception}");
                Status = "Voz: indisponível (ver Console)";
            }
        }

        public async Task LeaveAsync()
        {
            if (wantedChannel == null) return;

            wantedChannel = null;
            Status = string.Empty;
            try
            {
                if (VivoxService.Instance.IsLoggedIn) await VivoxService.Instance.LeaveAllChannelsAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Erro ao sair da voz: {exception}");
            }
        }

        /// <summary>Chamar todo quadro: envia a posição do jogador local ao canal.</summary>
        public void Tick()
        {
            if (wantedChannel == null || Time.unscaledTime < nextPositionTime) return;
            if (!VivoxService.Instance.ActiveChannels.ContainsKey(wantedChannel)) return;

            NetworkObject localObject = NetworkManager.Singleton.LocalClient?.PlayerObject;
            if (localObject == null || !localObject.TryGetComponent(out Player player)) return;

            nextPositionTime = Time.unscaledTime + PositionInterval;
            VivoxService.Instance.Set3DPosition(player.Camera.gameObject, wantedChannel);
        }
    }
}
