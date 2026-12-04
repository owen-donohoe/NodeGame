using System;
using UnityEngine;

namespace NodeWar.Network
{
    internal sealed class NetworkManagerTransport : ILockstepTransport
    {
        private readonly NetworkManager manager;

        public NetworkManagerTransport(NetworkManager manager)
        {
            if (manager == null) throw new ArgumentNullException(nameof(manager));
            this.manager = manager;
        }

        public void Send(byte[] data)
        {
            manager.Send(data);
        }

        public byte[][] ReceiveAll()
        {
            return manager.ReceiveAll();
        }

        public void Flush()
        {
            manager.Flush();
        }
    }

    internal static class UnityLockstepLog
    {
        public static void Write(LockstepLogLevel level, string message)
        {
            switch (level)
            {
                case LockstepLogLevel.Warning: Debug.LogWarning(message); break;
                case LockstepLogLevel.Error: Debug.LogError(message); break;
                default: Debug.Log(message); break;
            }
        }
    }
}
