namespace VotingCommon.Checksums
{
	using Interfaces;

	public class SimpleCheckSum : ICheckSum
	{
		public int Size => 1;

		public byte[] Compute(byte[] data, int offset, int count)
		{
			byte _cs = 0;
            for (int _i = 0; _i < count; _i++) _cs ^= data[offset + _i];
            return new[] { _cs };
		}
	}
}
