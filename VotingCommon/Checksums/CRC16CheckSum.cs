namespace VotingCommon.Checksums
{
	using Interfaces;

	public class CRC16CheckSum : ICheckSum
	{
		public int Size => 2;

		public byte[] Compute(byte[] data, int offset, int count)
		{
			ushort _crc = 0xFFFF;
            for (int _i = 0; _i < count; _i++)
            {
                _crc ^= data[offset + _i];
                for (int _j = 0; _j < 8; _j++)
                    _crc = (_crc & 1) != 0 ? (ushort)((_crc >> 1) ^ 0xA001) : (ushort)(_crc >> 1);
            }
            return BitConverter.GetBytes(_crc);
		}
	}
}
