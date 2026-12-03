using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

using NodeWar.Backend;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Collections;
using NodeWar.Contracts;

namespace NodeWar.Network
{
    /// <summary>
    /// Raw UDP send/receive. Opens a socket, sends byte arrays to a remote endpoint,
    /// receives on a background thread, and queues incoming packets for main-thread consumption.
    /// No external dependencies. Built-in .NET sockets only.
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        private NodeWar.Contracts.INetworkServices services;

        public void UseServices(NodeWar.Contracts.INetworkServices networkServices)
        {
            services = networkServices ?? throw new System.ArgumentNullException(nameof(networkServices));
        }

        public const int DEFAULT_PORT = 7777;

        private UdpClient udpClient;
        private IPEndPoint remoteEndPoint;
        private Thread receiveThread;
        private volatile bool isRunning;

        // Thread-safe incoming packet queue
        private readonly object queueLock = new object();
        private Queue<byte[]> incomingQueue = new Queue<byte[]>();

        // Outbound packet queue -- buffers sends attempted before the transport is ready
        // (relay handshake not complete, DirectUDP remote endpoint not yet observed).
        private const int MAX_OUTGOING_QUEUE = 256;
        private readonly object outgoingQueueLock = new object();
        private readonly Queue<byte[]> outgoingQueue = new Queue<byte[]>();

        // Main-thread draft/gameplay handoff state. Retained until the next draft
        // or shutdown so a lost final ack can be recovered after DraftManager dies.
        private byte[] completedDraftAck;
        private readonly List<byte[]> deferredTickInputs = new List<byte[]>();

        // Connection state
        public bool IsConnected { get; private set; }
        public bool IsHost { get; private set; }

        public enum TransportMode { DirectUDP, UnityRelay }
        private TransportMode mode = TransportMode.DirectUDP;

        private NetworkDriver relayDriver;
        private NetworkConnection relayPeerConnection;
        private bool relayReady = false;

        public string JoinCode { get; private set; }
        public bool RelayReady => relayReady;
        /// <summary>Why the last relay setup failed; null if it succeeded or was cancelled.</summary>
        public string RelayError { get; private set; }

        // Every await in relay setup re-checks this; Shutdown/Destroy and a newer start make older setups stale.
        private readonly AttemptGate relayAttempt = new AttemptGate();

        /// <summary>
        /// Creates a relay allocation. Completes true once the host driver is listening; false on failure
        /// (see RelayError) or when cancelled by Shutdown/Destroy, in which case nothing is left behind.
        /// </summary>
        public async Task<bool> StartAsRelayHost()
        {
            int attempt = relayAttempt.Begin();
            mode = TransportMode.UnityRelay;
            IsHost = true;
            isRunning = true;
            relayReady = false;
            RelayError = null;

            try
            {
                await GameServices.EnsureReadyAsync();
                if (!relayAttempt.IsCurrent(attempt)) return false;

                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(1);
                if (!relayAttempt.IsCurrent(attempt)) return false;

                string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                if (!relayAttempt.IsCurrent(attempt)) return false;

                // DTLS, not plain UDP: packets are encrypted between each peer and
                // the Relay server. Both sides must agree (ProtocolVersion 3).
                var relayServerData = allocation.ToRelayServerData("dtls");
                var settings = new NetworkSettings();
                settings.WithRelayParameters(ref relayServerData);

                // No await below: the driver is created and owned in one step.
                JoinCode = code;
                relayDriver = NetworkDriver.Create(settings);
                relayDriver.Bind(NetworkEndpoint.AnyIpv4);
                relayDriver.Listen();

                relayReady = true;
                Debug.Log("[Net] Relay host ready. Code: " + JoinCode);
                return true;
            }
            catch (Exception e)
            {
                if (!relayAttempt.IsCurrent(attempt)) return false;
                if (relayDriver.IsCreated) relayDriver.Dispose();
                RelayError = e.Message;
                Debug.LogWarning("[Net] Relay host setup failed: " + e.Message);
                return false;
            }
        }

        /// <summary>Joins a relay allocation. Same completion contract as StartAsRelayHost.</summary>
        public async Task<bool> StartAsRelayClient(string joinCode)
        {
            int attempt = relayAttempt.Begin();
            mode = TransportMode.UnityRelay;
            IsHost = false;
            isRunning = true;
            relayReady = false;
            RelayError = null;
            JoinCode = joinCode;

            try
            {
                await GameServices.EnsureReadyAsync();
                if (!relayAttempt.IsCurrent(attempt)) return false;

                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
                if (!relayAttempt.IsCurrent(attempt)) return false;

                var relayServerData = joinAllocation.ToRelayServerData("dtls");
                var settings = new NetworkSettings();
                settings.WithRelayParameters(ref relayServerData);

                relayDriver = NetworkDriver.Create(settings);
                relayDriver.Bind(NetworkEndpoint.AnyIpv4);
                relayPeerConnection = relayDriver.Connect();

                relayReady = true;
                Debug.Log("[Net] Relay client connecting.");
                return true;
            }
            catch (Exception e)
            {
                if (!relayAttempt.IsCurrent(attempt)) return false;
                if (relayDriver.IsCreated) relayDriver.Dispose();
                RelayError = e.Message;
                Debug.LogWarning("[Net] Relay join failed: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Open socket as host. Listens on the specified port.
        /// Remote endpoint is set when first packet arrives (handshake).
        /// </summary>
        public void StartAsHost(int port = DEFAULT_PORT)
        {
            IsHost = true;
            udpClient = new UdpClient(port);
            StartReceiveThread();
            Debug.Log("[Net] Hosting on port " + port);
        }

        /// <summary>
        /// Open socket as client. Connects to remote host IP and port.
        /// </summary>
        public void StartAsClient(string remoteIP, int port = DEFAULT_PORT)
        {
            IsHost = false;
            udpClient = new UdpClient(0); // bind to any available local port
            remoteEndPoint = new IPEndPoint(IPAddress.Parse(remoteIP), port);
            IsConnected = true;
            StartReceiveThread();
            Debug.Log("[Net] Connecting to " + remoteIP + ":" + port);
        }

        /// <summary>
        /// Send raw bytes to the remote endpoint. If the underlying transport connection
        /// is not yet established, the packet is buffered and flushed once it comes up
        /// (see FlushOutgoing, called from ReceiveAll).
        /// </summary>
        public void Send(byte[] data)
        {
            if (DroppingOutgoing) return;

            if (!IsSendReady())
            {
                EnqueueOutgoing(data);
                return;
            }

            SendImmediate(data);
        }

        /// <summary>
        /// True when the active transport has a live connection to send on right now.
        /// </summary>
        private bool IsSendReady()
        {
            if (mode == TransportMode.DirectUDP)
                return udpClient != null && remoteEndPoint != null;

            return relayDriver.IsCreated && IsConnected && relayPeerConnection != default;
        }

        /// <summary>
        /// Sends without any readiness check -- callers must confirm IsSendReady() first.
        /// Returns false on failure so the flush loop can stop and preserve ordering.
        /// </summary>
        private bool SendImmediate(byte[] data)
        {
            if (mode == TransportMode.DirectUDP)
            {
                try
                {
                    udpClient.Send(data, data.Length, remoteEndPoint);
                    return true;
                }
                catch (SocketException e)
                {
                    Debug.LogWarning("[Net] Send failed: " + e.Message);
                    return false;
                }
            }

            int beginStatus = relayDriver.BeginSend(relayPeerConnection, out var writer);
            if (beginStatus != 0)
            {
                Debug.LogWarning("[Net] Relay BeginSend failed with status " + beginStatus);
                return false;
            }

            var nativeData = new NativeArray<byte>(data, Allocator.Temp);
            writer.WriteBytes(nativeData);
            nativeData.Dispose();

            int endStatus = relayDriver.EndSend(writer);
            if (endStatus < 0)
            {
                Debug.LogWarning("[Net] Relay EndSend failed with status " + endStatus);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Puts every packet sent this frame on the wire now. Unity Transport
        /// only queues a send; left alone it goes out at the next frame's
        /// ScheduleUpdate in ReceiveAll, adding up to a frame to every packet's
        /// latency, and a slow frame (the Editor's run to 200 ms) is the whole
        /// input delay. DirectUDP sends synchronously and has nothing to flush.
        /// </summary>
        public void Flush()
        {
            if (mode != TransportMode.UnityRelay || !relayDriver.IsCreated || !relayReady) return;
            relayDriver.ScheduleFlushSend(default).Complete();
        }

        /// <summary>
        /// Buffers a packet sent before the connection was ready. On overflow, drops the
        /// incoming packet (queue is left untouched) and warns, rather than growing unbounded.
        /// </summary>
        private void EnqueueOutgoing(byte[] data)
        {
            lock (outgoingQueueLock)
            {
                if (outgoingQueue.Count >= MAX_OUTGOING_QUEUE)
                {
                    Debug.LogWarning("[Net] Outbound queue full (" + MAX_OUTGOING_QUEUE + "), dropping packet.");
                    return;
                }
                outgoingQueue.Enqueue(data);
            }
        }

        /// <summary>
        /// Sends everything buffered while the connection was not yet ready. Called from
        /// ReceiveAll (main thread) once per frame, after connection-state updates, so
        /// queued packets go out the same frame the link comes up. Stops on the first
        /// failure and leaves the remainder queued so send order is preserved.
        /// </summary>
        private void FlushOutgoing()
        {
            lock (outgoingQueueLock)
            {
                while (outgoingQueue.Count > 0)
                {
                    if (!IsSendReady()) break;
                    byte[] next = outgoingQueue.Peek();
                    if (!SendImmediate(next)) break;
                    outgoingQueue.Dequeue();
                }
            }
        }

        /// <summary>
        /// Drain all packets received since last call. Returns empty array if none.
        /// Call from main thread only (Update loop). During draft, deferTickInputs
        /// preserves early gameplay packets for the next non-draft consumer.
        /// </summary>
        public byte[][] ReceiveAll(bool deferTickInputs = false)
        {
            byte[][] received = ReceiveTransportPackets();
            // A simulated drop still drains the transport, so nothing arrives late.
            if (DroppingIncoming) received = Array.Empty<byte[]>();
            // Common case, every frame: nothing arrived and nothing to flush. Skip the allocations.
            if (received.Length == 0 && (deferTickInputs || deferredTickInputs.Count == 0))
                return received;
            var packets = new List<byte[]>();
            if (!deferTickInputs)
            {
                packets.AddRange(deferredTickInputs);
                deferredTickInputs.Clear();
            }
            bool retryReceived = false;
            foreach (byte[] packet in received)
            {
                if (packet == null || packet.Length == 0) continue;
                PacketType type = InputSerializer.ReadPacketType(packet);
                if (completedDraftAck != null && (type == PacketType.DraftReady ||
                    type == PacketType.DraftLoadout || type == PacketType.DraftPlacement))
                    retryReceived = true;

                if (deferTickInputs && type == PacketType.TickInput)
                    deferredTickInputs.Add(packet);
                else
                    packets.Add(packet);
            }
            if (retryReceived) Send(completedDraftAck);
            return packets.ToArray();
        }

        public void ResetDraftDelivery()
        {
            completedDraftAck = null;
            deferredTickInputs.Clear();
        }

        public void CompleteDraftDelivery(byte[] acknowledgement)
        {
            completedDraftAck = acknowledgement;
            Send(completedDraftAck);
        }

        private byte[][] ReceiveTransportPackets()
        {
            if (mode == TransportMode.DirectUDP)
            {
                // remoteEndPoint may have just been set by the receive thread; flush
                // regardless of whether there are inbound packets this frame.
                byte[][] result = Array.Empty<byte[]>();
                lock (queueLock)
                {
                    if (incomingQueue.Count > 0)
                    {
                        result = incomingQueue.ToArray();
                        incomingQueue.Clear();
                    }
                }
                FlushOutgoing();
                return result;
            }

            if (!relayDriver.IsCreated || !relayReady) return Array.Empty<byte[]>();

            relayDriver.ScheduleUpdate().Complete();

            // Host: accept incoming connection
            if (IsHost)
            {
                NetworkConnection incoming;
                while ((incoming = relayDriver.Accept()) != default)
                {
                    relayPeerConnection = incoming;
                    IsConnected = true;
                    Debug.Log("[Net] Relay peer connected.");
                }
            }

            if (relayPeerConnection == default) return Array.Empty<byte[]>();

            // Check connection state (client)
            if (!IsHost && !IsConnected)
            {
                var state = relayDriver.GetConnectionState(relayPeerConnection);
                if (state == NetworkConnection.State.Connected)
                {
                    IsConnected = true;
                    Debug.Log("[Net] Relay connected to host.");
                }
            }

            var packets = new List<byte[]>();
            NetworkEvent.Type evt;
            DataStreamReader reader;

            while ((evt = relayDriver.PopEventForConnection(relayPeerConnection, out reader)) != NetworkEvent.Type.Empty)
            {
                switch (evt)
                {
                    case NetworkEvent.Type.Data:
                        var nativeData = new NativeArray<byte>(reader.Length, Allocator.Temp);
                        reader.ReadBytes(nativeData);
                        packets.Add(nativeData.ToArray());
                        nativeData.Dispose();
                        break;
                    case NetworkEvent.Type.Connect:
                        IsConnected = true;
                        Debug.Log("[Net] Relay connect event.");
                        break;
                    case NetworkEvent.Type.Disconnect:
                        IsConnected = false;
                        relayPeerConnection = default;
                        Debug.Log("[Net] Relay disconnected.");
                        break;
                }
            }

            // All connection-state updates for this frame (Accept/GetConnectionState/Connect
            // event) are settled by this point -- flush now so queued packets go out the
            // same frame the link comes up.
            FlushOutgoing();

            return packets.ToArray();
        }

        /// <summary>
        /// Returns the local IP address (first IPv4 non-loopback) for display in lobby.
        /// </summary>
        public static string GetLocalIPAddress()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                for (int i = 0; i < host.AddressList.Length; i++)
                {
                    if (host.AddressList[i].AddressFamily == AddressFamily.InterNetwork)
                    {
                        string ip = host.AddressList[i].ToString();
                        if (!ip.StartsWith("127."))
                            return ip;
                    }
                }
            }
            catch (Exception) { }
            return "127.0.0.1";
        }

        public void Shutdown()
        {
            relayAttempt.Invalidate(); // a relay setup still awaiting must not build a driver after this
            relayReady = false;
            ResetDraftDelivery();
            isRunning = false;
            IsConnected = false;

            if (mode == TransportMode.DirectUDP)
            {
                if (udpClient != null) { udpClient.Close(); udpClient = null; }
                if (receiveThread != null && receiveThread.IsAlive) { receiveThread.Join(500); receiveThread = null; }
            }
            else
            {
                if (relayDriver.IsCreated) relayDriver.Dispose();
            }

            lock (outgoingQueueLock)
            {
                outgoingQueue.Clear();
            }

            Debug.Log("[Net] Shutdown.");
        }

        // --- Internal ---

        private void StartReceiveThread()
        {
            isRunning = true;
            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();
        }

        private void ReceiveLoop()
        {
            while (isRunning)
            {
                try
                {
                    IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = udpClient.Receive(ref sender);

                    // Host: lock onto first sender as remote endpoint
                    if (IsHost && remoteEndPoint == null)
                    {
                        remoteEndPoint = sender;
                        IsConnected = true;
                        Debug.Log("[Net] Remote connected from " + sender.Address + ":" + sender.Port);
                    }

                    // The socket listens on every address, so anyone who knows the
                    // port can send to it. Only the peer this match is with counts.
                    IPEndPoint peer = remoteEndPoint;
                    if (peer == null || !peer.Equals(sender)) continue;

                    lock (queueLock)
                    {
                        incomingQueue.Enqueue(data);
                    }
                }
                catch (SocketException)
                {
                    // Socket closed during Receive -- expected on shutdown
                    if (!isRunning) break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
            }
        }

        // --- Simulated network drops (Editor and Development Builds only) ---
        //
        // F8 drops every packet both ways for 1.5 s, F9 for 5 s, F10 for 20 s, on
        // this copy of the game, and fails its ranked server calls for as long:
        // this copy has lost its connection. Hold Shift to drop only what this
        // copy sends to its peer, which is one-way loss on the peer link. For testing the speculative window (8.2e) and
        // the disconnect hold (8.2c) without touching a real network. One key
        // per stage: F8 stays inside the speculation window (banner only), F9
        // runs past it into a hold, F10 past the hold's 10 s into the claim. Both
        // copies keep running, unlike a paused window. Unity Transport's own
        // keep-alive is untouched, so a 20 s drop stays under its timeout.

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private float dropIncomingUntil;
        private float dropOutgoingUntil;

        private bool DroppingIncoming => Time.realtimeSinceStartup < dropIncomingUntil;
        private bool DroppingOutgoing => Time.realtimeSinceStartup < dropOutgoingUntil;

        private void Update()
        {
            // A both-ways drop is this copy losing its connection: the server
            // calls fail too, so the other copy sees this one go absent.
            BackendServices.SimulatedOffline = DroppingIncoming;

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            float seconds = keyboard.f8Key.wasPressedThisFrame ? 1.5f
                : keyboard.f9Key.wasPressedThisFrame ? 5f
                : keyboard.f10Key.wasPressedThisFrame ? 20f
                : 0f;
            if (seconds <= 0f) return;

            bool oneWay = keyboard.shiftKey.isPressed;
            float until = Time.realtimeSinceStartup + seconds;
            dropOutgoingUntil = until;
            if (!oneWay) dropIncomingUntil = until;
            Debug.LogWarning("[Net] Simulated drop: " + (oneWay ? "outgoing only" : "both ways, server calls too") +
                             " for " + seconds + " s.");
        }
#else
        private bool DroppingIncoming => false;
        private bool DroppingOutgoing => false;
#endif

        private void OnDestroy()
        {
            Shutdown();
        }

        private void OnApplicationQuit()
        {
            Shutdown();
        }
    }
}