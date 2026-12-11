namespace VotingCommon.Checksums
{
	using Interfaces;
	using Core;

	public static class CheckSumFabric
    {
		public static ICheckSum Get(Protocol.CheckSumType type) => type switch
        {
            Protocol.CheckSumType.Simple => new SimpleCheckSum(),
            Protocol.CheckSumType.LRC    => new LRCCheckSum(),
            Protocol.CheckSumType.CRC16  => new CRC16CheckSum(),
            Protocol.CheckSumType.CRC32  => new CRC32CheckSum(),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
	}
}
