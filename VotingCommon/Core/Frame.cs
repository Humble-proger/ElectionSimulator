namespace VotingCommon.Core
{
    public sealed class Frame
    {
		public Protocol.Command Command { get; set; }
        public Protocol.FrameFlags Flags { get; set; }
        public Protocol.CheckSumType CheckSumType { get; set; } = Protocol.DEFAULT_CHECKSUM;
        public byte[] Payload { get; set; } = Array.Empty<byte>();

        public bool IsEncrypted => (Flags & Protocol.FrameFlags.Encrypted) != 0;
    }
}
