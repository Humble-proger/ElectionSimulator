namespace VotingCommon.Core
{
    public static class Protocol
    {
		public const byte VERSION = 0x01;
        public const int HEADER_SIZE = 6;
        public const CheckSumType DEFAULT_CHECKSUM = CheckSumType.CRC32;

        [Flags]
        public enum FrameFlags : byte
        {
            None = 0,
            Encrypted = 1 << 0
        }

        public enum Command : byte
        {
            Register     = 0x01,
            RegisterOk   = 0x02,
            Vote         = 0x03,
            VoteOk       = 0x04,
            VoteRejected = 0x05,
            Stats        = 0x06,
            Ping         = 0x07,
            Pong         = 0x08,
            Bye          = 0x09,
            Error        = 0x0A
        }

        public enum CheckSumType : byte
        {
            Simple = 0,
            LRC    = 1,
            CRC16  = 2,
            CRC32  = 3
        }

        public enum RejectReason : byte
        {
            UnknownCandidate = 1,
            DuplicateVote    = 2,
            InvalidStation   = 3,
            InvalidPayload   = 4
        }
    }
}
