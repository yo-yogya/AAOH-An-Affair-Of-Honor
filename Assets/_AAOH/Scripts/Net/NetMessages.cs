using AAOH.Data;
using Unity.Collections;
using Unity.Netcode;

namespace AAOH.Net
{
    public enum NetCmdKind : byte
    {
        Cast = 0,
        Timeout = 1
    }

    public static class NetMsgNames
    {
        public const ushort ProtocolVersion = 3;

        public const string Hello = "AAOH/HELLO";
        public const string Start = "AAOH/START";
        public const string CastReq = "AAOH/CAST_REQ";
        public const string Cmd = "AAOH/CMD";
        public const string Ready = "AAOH/READY";
        public const string Rematch = "AAOH/REMATCH";
        public const string Abort = "AAOH/ABORT";

        public static FixedString64Bytes ToFixed(string value)
        {
            var fs = new FixedString64Bytes();
            if (!string.IsNullOrEmpty(value))
            {
                string trimmed = value.Trim();
                int len = trimmed.Length > 60 ? 60 : trimmed.Length;
                for (int i = 0; i < len; i++)
                {
                    char ch = trimmed[i];
                    fs.Append(ch <= 127 ? ch : '?');
                }
            }
            return fs;
        }
    }

    public struct HelloMessage : INetworkSerializable
    {
        public ushort ProtocolVersion;
        public FixedString64Bytes AppVersion;
        public FixedString64Bytes GuildId;
        public GuildType GuildType;
        public bool HasGuild;
        public CombatPathType PathType;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ProtocolVersion);
            serializer.SerializeValue(ref AppVersion);
            serializer.SerializeValue(ref GuildId);
            serializer.SerializeValue(ref GuildType);
            serializer.SerializeValue(ref HasGuild);
            serializer.SerializeValue(ref PathType);
        }
    }

    public struct StartMessage : INetworkSerializable
    {
        public int MatchId;
        public int Seed;
        public FixedString64Bytes TerrainId;
        public FixedString64Bytes HostGuildId;
        public GuildType HostGuildType;
        public CombatPathType HostPathType;
        public FixedString64Bytes GuestGuildId;
        public GuildType GuestGuildType;
        public CombatPathType GuestPathType;
        public bool HostFirst;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref MatchId);
            serializer.SerializeValue(ref Seed);
            serializer.SerializeValue(ref TerrainId);
            serializer.SerializeValue(ref HostGuildId);
            serializer.SerializeValue(ref HostGuildType);
            serializer.SerializeValue(ref HostPathType);
            serializer.SerializeValue(ref GuestGuildId);
            serializer.SerializeValue(ref GuestGuildType);
            serializer.SerializeValue(ref GuestPathType);
            serializer.SerializeValue(ref HostFirst);
        }
    }

    public struct CastReqMessage : INetworkSerializable
    {
        public int MatchId;
        public int Turn;
        public FixedString64Bytes SpellId;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref MatchId);
            serializer.SerializeValue(ref Turn);
            serializer.SerializeValue(ref SpellId);
        }
    }

    public struct CmdMessage : INetworkSerializable
    {
        public int MatchId;
        public int Turn;
        public bool ByHost;
        public NetCmdKind Kind;
        public FixedString64Bytes SpellId;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref MatchId);
            serializer.SerializeValue(ref Turn);
            serializer.SerializeValue(ref ByHost);
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref SpellId);
        }
    }

    public struct ReadyMessage : INetworkSerializable
    {
        public int MatchId;
        public int Turn;
        public uint Checksum;
        public bool IsFinal;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref MatchId);
            serializer.SerializeValue(ref Turn);
            serializer.SerializeValue(ref Checksum);
            serializer.SerializeValue(ref IsFinal);
        }
    }

    public struct RematchMessage : INetworkSerializable
    {
        public int MatchId;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref MatchId);
        }
    }

    public struct AbortMessage : INetworkSerializable
    {
        public FixedString64Bytes Reason;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Reason);
        }
    }

    public static class NetMessageSerializer
    {
        public static void Send<T>(
            CustomMessagingManager messaging,
            string messageName,
            ulong targetClientId,
            in T payload) where T : unmanaged, INetworkSerializable
        {
            if (messaging == null)
            {
                return;
            }

            using var writer = new FastBufferWriter(512, Allocator.Temp);
            writer.WriteNetworkSerializable(in payload);
            messaging.SendNamedMessage(messageName, targetClientId, writer, NetworkDelivery.ReliableSequenced);
        }

        public static bool TryRead<T>(FastBufferReader reader, out T payload) where T : unmanaged, INetworkSerializable
        {
            reader.ReadValueSafe(out payload);
            return true;
        }
    }
}
