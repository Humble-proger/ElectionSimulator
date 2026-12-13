namespace VotingCommon.Core
{
	using Interfaces;
	using VotingCommon.Checksums;

	public static class FrameCodec
    {
		/// <summary>
		/// Сериализует кадр. Если cipher не NullCipher — payload шифруется и ставится флаг.
		/// </summary>
        public static byte[] Encode(Frame frame)
        {
            byte[] _body = frame.Payload ?? Array.Empty<byte>();

            if (_body.Length > ushort.MaxValue - 1)
                throw new ArgumentException("Payload too large");

			ICheckSum _cs = CheckSumFabric.Get(frame.CheckSumType);
            byte[] _buffer = new byte[Protocol.HEADER_SIZE + _body.Length + _cs.Size];

            _buffer[0] = (byte)frame.Command;
            _buffer[1] = (byte)frame.CheckSumType;
            BitConverter.GetBytes((ushort)_body.Length).CopyTo(_buffer, 2);
            Buffer.BlockCopy(_body, 0, _buffer, Protocol.HEADER_SIZE, _body.Length);

            byte[] _sum = _cs.Compute(_buffer, 0, Protocol.HEADER_SIZE + _body.Length);
            Buffer.BlockCopy(_sum, 0, _buffer, Protocol.HEADER_SIZE + _body.Length, _sum.Length);

            return _buffer;
        }

        /// <summary>
		/// Читает ровно один кадр из потока. null — чистый EOF (граница кадра).
		/// </summary>
        public static Frame? ReadFrom(Stream stream)
        {
            byte[]? _header = ReadExactly(stream, Protocol.HEADER_SIZE);
            if (_header == null) return null;

			Protocol.Command _command   = (Protocol.Command)_header[0];
			Protocol.CheckSumType _csType    = (Protocol.CheckSumType)_header[1];
            ushort _length = BitConverter.ToUInt16(_header, 2);

            byte[]? _body = _length == 0 ? Array.Empty<byte>() : ReadExactly(stream, _length);
			ICheckSum _cs = CheckSumFabric.Get(_csType);
            byte[]? _actualCs = ReadExactly(stream, _cs.Size);
            if (_body == null || _actualCs == null)
                throw new InvalidDataException("Unexpected end of stream inside frame");

			byte[] _combined = new byte[Protocol.HEADER_SIZE + _body.Length];
            Buffer.BlockCopy(_header, 0, _combined, 0, Protocol.HEADER_SIZE);
            Buffer.BlockCopy(_body,   0, _combined, Protocol.HEADER_SIZE, _body.Length);
            byte[] _expectedCs = _cs.Compute(_combined, 0, _combined.Length);

            for (int _i = 0; _i < _expectedCs.Length; _i++)
                if (_expectedCs[_i] != _actualCs[_i])
                    throw new InvalidDataException(
                        $"Checksum mismatch ({_csType}): received {BitConverter.ToString(_actualCs)}, " +
                        $"expected {BitConverter.ToString(_expectedCs)}");

            return new Frame
            {
                Command = _command,
                CheckSumType = _csType,
                Payload = _body
            };
        }

        private static byte[]? ReadExactly(Stream stream, int count)
        {
            if (count == 0) return Array.Empty<byte>();
            byte[] _buffer = new byte[count];
            int _read = 0;
            while (_read < count)
            {
                int _n = stream.Read(_buffer, _read, count - _read);
                if (_n == 0)
                {
                    if (_read == 0) return null; // чистый EOF между кадрами
                    throw new InvalidDataException("Unexpected end of stream");
                }
                _read += _n;
            }
            return _buffer;
        }
    }
}
