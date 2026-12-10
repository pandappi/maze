using System;
using System.Net;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace MazeParty.Polarity
{
    internal struct LanInput
    {
        public Vector2 Move;
        public float Yaw;
        public float Pitch;
        public bool Jump;
        public bool Sprint;
        public bool Interact;
        public Pole Shot;
    }

    internal sealed class PolarityLan
    {
        private const string InputMessage = "polarity/input/v1";
        private const string StateMessage = "polarity/state/v5";
        private const ushort Port = 7777;
        private const int InputBytes = 20;

        private readonly NetworkManager manager;
        private readonly UnityTransport transport;
        private ulong? remote;
        private LanInput input;
        private float lastInputAt;
        public readonly GameObject Root;
        public float StartedAt { get; private set; }
        public bool Hosting => manager.IsHost;
        public bool Joining => manager.IsClient && !manager.IsHost;
        public bool Running => manager.IsListening;
        public bool Ready => Hosting ? remote.HasValue : manager.IsConnectedClient;
        public CrewMember RemoteMember { get; private set; }
        public event Action Connected;
        public event Action Disconnected;
        public event Action<FastBufferReader> StateReceived;

        public PolarityLan()
        {
            Root = new GameObject("Polarity LAN");
            transport = Root.AddComponent<UnityTransport>();
            manager = Root.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
                ConnectionApproval = true,
                ProtocolVersion = 5,
                TickRate = 30
            };
            manager.ConnectionApprovalCallback = (request, response) =>
            {
                bool validMember = request.Payload != null && request.Payload.Length == 1 && PolarityCrew.IsValid(request.Payload[0]);
                bool self = request.ClientNetworkId == NetworkManager.ServerClientId;
                response.Approved = self || (validMember && manager.ConnectedClientsIds.Count < 2);
                if (!self && response.Approved) RemoteMember = (CrewMember)request.Payload[0];
                response.CreatePlayerObject = false;
                if (!response.Approved)
                {
                    response.Reason = "This prototype supports two players.";
                }
            };
            manager.OnClientConnectedCallback += ClientConnected;
            manager.OnClientDisconnectCallback += ClientDisconnected;
        }

        public bool Start(bool host, string address, CrewMember member)
        {
            if (!IPAddress.TryParse(address.Trim(), out IPAddress ip)
                || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            {
                return false;
            }

            remote = null;
            input = default;
            StartedAt = Time.unscaledTime;
            transport.SetConnectionData(ip.ToString(), Port, host ? "0.0.0.0" : null);
            manager.NetworkConfig.ConnectionData = new[] { (byte)member };
            bool started = host ? manager.StartHost() : manager.StartClient();
            if (started)
            {
                CustomMessagingManager messages = manager.CustomMessagingManager;
                messages.RegisterNamedMessageHandler(InputMessage, ReceiveInput);
                messages.RegisterNamedMessageHandler(StateMessage, (id, reader) =>
                {
                    if (Joining && id == NetworkManager.ServerClientId)
                    {
                        StateReceived?.Invoke(reader);
                    }
                });
            }
            return started;
        }

        public void Stop()
        {
            remote = null;
            if (manager.IsListening)
            {
                manager.Shutdown();
            }
        }

        public void SendInput(LanInput request)
        {
            using var writer = new FastBufferWriter(InputBytes, Allocator.Temp);
            writer.WriteValueSafe(request.Move);
            writer.WriteValueSafe(request.Yaw);
            writer.WriteValueSafe(request.Pitch);
            byte flags = (byte)((request.Jump ? 1 : 0) | (request.Sprint ? 2 : 0) | (request.Interact ? 4 : 0));
            writer.WriteValueSafe(flags);
            writer.WriteValueSafe((byte)request.Shot);
            manager.CustomMessagingManager.SendNamedMessage(InputMessage, NetworkManager.ServerClientId, writer);
        }

        public LanInput TakeInput()
        {
            if (Time.unscaledTime - lastInputAt > 0.35f)
            {
                input.Move = Vector2.zero;
                input.Sprint = false;
            }
            LanInput result = input;
            input.Jump = input.Interact = false;
            input.Shot = Pole.Neutral;
            return result;
        }

        public void SendState(FastBufferWriter writer)
        {
            if (remote.HasValue)
            {
                manager.CustomMessagingManager.SendNamedMessage(StateMessage, remote.Value, writer,
                    NetworkDelivery.UnreliableSequenced);
            }
        }

        private void ClientConnected(ulong id)
        {
            if (Hosting && id != NetworkManager.ServerClientId)
            {
                remote = id;
                input = default;
                Connected?.Invoke();
            }
        }

        private void ClientDisconnected(ulong id)
        {
            if (Hosting && remote == id)
            {
                remote = null;
                input = default;
                Disconnected?.Invoke();
            }
            else if (!Hosting)
            {
                Disconnected?.Invoke();
            }
        }

        private void ReceiveInput(ulong id, FastBufferReader reader)
        {
            if (!Hosting || remote != id || reader.Length < 18)
            {
                return;
            }
            reader.ReadValueSafe(out Vector2 move);
            reader.ReadValueSafe(out float yaw);
            reader.ReadValueSafe(out float pitch);
            reader.ReadValueSafe(out byte flags);
            reader.ReadValueSafe(out byte shot);
            if (!float.IsFinite(move.x) || !float.IsFinite(move.y) || !float.IsFinite(yaw) || !float.IsFinite(pitch))
            {
                return;
            }
            input.Move = Vector2.ClampMagnitude(move, 1f);
            input.Yaw = Mathf.Repeat(yaw, 360f);
            input.Pitch = Mathf.Clamp(pitch, -76f, 72f);
            input.Jump |= (flags & 1) != 0;
            input.Sprint = (flags & 2) != 0;
            input.Interact |= (flags & 4) != 0;
            if (input.Shot == Pole.Neutral && (shot == (byte)Pole.North || shot == (byte)Pole.South))
            {
                input.Shot = (Pole)shot;
            }
            lastInputAt = Time.unscaledTime;
        }
    }
}
