using System;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Connects players and carries messages between them; everything about the game itself is in
    /// <see cref="Multiplayer"/>. One player hosts and the rest connect to them, either through Unity's relay with a join
    /// code (works from anywhere, needs the project linked to a Unity account) or directly by network address (same
    /// computer or home network, needs nothing). Clients only talk to the host, which passes messages on.
    /// </summary>
    public sealed class Connection
    {
        public const int MaxPlayers = 8;
        const ushort Port = 7777;
        const string Channel = "OfficeSupply";
        const int MaxPayload = 1000;

        /// <summary>A message arrived: who sent it, what kind it is, its contents.</summary>
        public event Action<ulong, byte, byte[]> Received;
        public event Action Connected;
        /// <summary>The connection ended without us asking.</summary>
        public event Action Lost;
        /// <summary>Host only: a player has gone.</summary>
        public event Action<ulong> PlayerLeft;

        public bool Online { get; private set; }
        public bool Busy { get; private set; }
        public bool IsHost => Online && manager != null && manager.IsHost;
        public ulong MyId => manager != null ? manager.LocalClientId : 0;
        /// <summary>What others type to join.</summary>
        public string Code { get; private set; }
        public string Status { get; private set; } = "";

        NetworkManager manager;
        UnityTransport transport;
        ISession session;

        // ------------------------------------------------------------------ starting and stopping
        public Task HostWithCode() => Try("Starting a game…", async () =>
        {
            await SignIn();
            Prepare();
            session = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = MaxPlayers }.WithRelayNetwork());
            Code = session.Code;
        });

        public Task JoinWithCode(string code) => Try("Joining…", async () =>
        {
            await SignIn();
            Prepare();
            session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
            Code = session.Code;
        });

        public Task HostLocally() => Try("Starting a game…", () =>
        {
            Prepare();
            transport.SetConnectionData("127.0.0.1", Port, "0.0.0.0");
            if (!manager.StartHost()) throw new Exception("Couldn't start. Is another game already being hosted on this computer?");
            Code = "";
            return Task.CompletedTask;
        });

        public Task JoinLocally(string address) => Try("Joining…", () =>
        {
            Prepare();
            transport.SetConnectionData(address, Port);
            if (!manager.StartClient()) throw new Exception("Couldn't start connecting.");
            Code = "";
            return Task.CompletedTask;
        });

        public async Task Leave()
        {
            var leaving = session;
            Forget();
            Status = "";
            if (leaving == null) return;
            try { await leaving.LeaveAsync(); }
            catch (Exception e) { Debug.LogWarning("[Multiplayer] Leaving: " + e.Message); }
        }

        async Task Try(string status, Func<Task> action)
        {
            if (Busy || Online) return;
            Busy = true;
            Status = status;
            try
            {
                await action();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Multiplayer] " + e);
                await Leave();
                Status = Explain(e);
            }
            finally { Busy = false; }
        }

        static string Explain(Exception e)
        {
            if (e is SessionException s && s.Error == SessionError.SessionNotFound) return "No game has that code.";
            return e.Message;
        }

        static async Task SignIn()
        {
            if (string.IsNullOrEmpty(Application.cloudProjectId))
                throw new Exception("This project isn't linked to Unity yet: in the editor, open Edit > Project Settings > Services.");
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // Each copy of the project signs in as someone different, so two can play on one computer
                uint hash = 2166136261;
                foreach (char c in Application.dataPath) hash = (hash ^ c) * 16777619;
                await UnityServices.InitializeAsync(new InitializationOptions().SetProfile("p" + hash.ToString("x")));
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        void Prepare()
        {
            Forget();
            var go = new GameObject("Network");
            transport = go.AddComponent<UnityTransport>();
            manager = go.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig { NetworkTransport = transport, EnableSceneManagement = false };
            manager.SetSingleton();
            manager.OnServerStarted += Listen;
            manager.OnClientStarted += Listen;
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
        }

        void Forget()
        {
            Online = false;
            Code = null;
            session = null;
            if (manager == null) return;
            var old = manager;
            manager = null;
            transport = null;
            old.OnServerStarted -= Listen;
            old.OnClientStarted -= Listen;
            old.OnClientConnectedCallback -= OnConnected;
            old.OnClientDisconnectCallback -= OnDisconnected;
            old.Shutdown();
            UnityEngine.Object.Destroy(old.gameObject);
        }

        void Listen() => manager.CustomMessagingManager.RegisterNamedMessageHandler(Channel, OnMessage);

        void OnConnected(ulong id)
        {
            if (id != manager.LocalClientId) return;        // the host also hears about everyone else
            Online = true;
            Status = "";
            Connected?.Invoke();
        }

        void OnDisconnected(ulong id)
        {
            if (manager.IsServer && id != manager.LocalClientId) { PlayerLeft?.Invoke(id); return; }
            bool wasOnline = Online;
            string reason = manager.DisconnectReason;
            Later(wasOnline, reason);
        }

        async void Later(bool wasOnline, string reason)
        {
            await Task.Yield();                             // not while the network manager is still telling us
            await Leave();
            Status = wasOnline ? "The game ended." : string.IsNullOrEmpty(reason) ? "Couldn't connect." : reason;
            if (wasOnline) Lost?.Invoke();
        }

        // ------------------------------------------------------------------ messages
        /// <summary>Sends to everyone else. Unreliable ones may be lost: for things sent many times a second.</summary>
        public void Send(byte kind, byte[] data, bool reliable) => Pass(MyId, kind, data, reliable, null);

        /// <summary>Host only: sends to one player, as if from <paramref name="from"/>.</summary>
        public void SendTo(ulong to, ulong from, byte kind, byte[] data) => Pass(from, kind, data, true, to);

        void Pass(ulong from, byte kind, byte[] data, bool reliable, ulong? only)
        {
            if (!Online || manager == null || manager.ShutdownInProgress || data.Length > MaxPayload) return;
            using var writer = new FastBufferWriter(data.Length + 16, Allocator.Temp);
            writer.WriteValueSafe(from);
            writer.WriteValueSafe(kind);
            writer.WriteValueSafe(reliable);
            writer.WriteValueSafe((ushort)data.Length);
            writer.WriteBytesSafe(data, data.Length);
            var how = reliable ? NetworkDelivery.ReliableSequenced : NetworkDelivery.Unreliable;
            var messages = manager.CustomMessagingManager;
            if (!manager.IsServer) messages.SendNamedMessage(Channel, NetworkManager.ServerClientId, writer, how);
            else
                foreach (ulong id in manager.ConnectedClientsIds)
                    if (id != manager.LocalClientId && id != from && (only == null || only == id)) messages.SendNamedMessage(Channel, id, writer, how);
        }

        void OnMessage(ulong sender, FastBufferReader reader)
        {
            ulong from;
            byte kind;
            bool reliable;
            byte[] data;
            try
            {
                reader.ReadValueSafe(out from);
                reader.ReadValueSafe(out kind);
                reader.ReadValueSafe(out reliable);
                reader.ReadValueSafe(out ushort length);
                if (length > MaxPayload) return;
                data = new byte[length];
                reader.ReadBytesSafe(ref data, length);
            }
            catch (Exception) { return; }                   // cut short or not ours
            if (manager == null) return;
            if (manager.IsServer)
            {
                from = sender;                              // players can only speak for themselves
                Pass(from, kind, data, reliable, null);
            }
            Received?.Invoke(from, kind, data);
        }
    }
}
