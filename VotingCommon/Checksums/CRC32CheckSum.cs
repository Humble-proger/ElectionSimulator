namespace VotingCommon.Checksums
{
    using Interfaces;

	public class CRC32CheckSum : ICheckSum
	{
		public int Size => 4;

		public byte[] Compute(byte[] data, int offset, int count)
		{
			uint _crc = 0xFFFFFFFF;
            for (int _i = 0; _i < count; _i++)
            {
                _crc ^= data[offset + _i];
                for (int _j = 0; _j < 8; _j++)
                    _crc = (_crc & 1) != 0 ? (_crc >> 1) ^ 0xEDB88320u : _crc >> 1;
            }
            return BitConverter.GetBytes(~_crc);
		}
	}
}
