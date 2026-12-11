namespace VotingCommon.Checksums
{
    using Interfaces;

	public class LRCCheckSum : ICheckSum
	{
		public int Size => 1;

		public byte[] Compute(byte[] data, int offset, int count)
		{
			byte _sum = 0;
            unchecked { for (int _i = 0; _i < count; _i++) _sum += data[offset + _i]; }
            return new[] { (byte)(-(sbyte)_sum) };
		}
	}
}
