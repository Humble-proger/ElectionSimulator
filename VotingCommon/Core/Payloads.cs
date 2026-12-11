namespace VotingCommon.Core
{
	using System.Text;

	/// <summary>
	/// Сборка и разбор payload'ов по командам.
	/// </summary>
	public static class Payloads
    {
		// ---- helpers ----
        private static void WriteString(BinaryWriter w, string s)
        {
            byte[] _b = Encoding.UTF8.GetBytes(s ?? string.Empty);
            w.Write((ushort)_b.Length);
            w.Write(_b);
        }
        private static string ReadString(BinaryReader r)
        {
            ushort _len = r.ReadUInt16();
            if (_len == 0) return string.Empty;
            return Encoding.UTF8.GetString(r.ReadBytes(_len));
        }

        // ---- REG ----
        public static byte[] BuildRegister(int stationId, string name)
        {
            using MemoryStream _ms = new ();
            using BinaryWriter _w = new (_ms, Encoding.UTF8, true);
            _w.Write(stationId);
            WriteString(_w, name);
            return _ms.ToArray();
        }
        public static (int stationId, string name) ParseRegister(byte[] p)
        {
            using MemoryStream _ms = new (p);
            using BinaryReader _r = new (_ms, Encoding.UTF8, true);
            return (_r.ReadInt32(), ReadString(_r));
        }

        // ---- REG_OK ----
        public static byte[] BuildRegisterOk(int stationId, IReadOnlyList<(int id, string name)> candidates)
        {
            using MemoryStream _ms = new ();
            using BinaryWriter _w = new (_ms, Encoding.UTF8, true);
            _w.Write(stationId);
            _w.Write((ushort)candidates.Count);
            foreach ((int _id, string _name) in candidates) { _w.Write(_id); WriteString(_w, _name); }
            return _ms.ToArray();
        }
        public static (int stationId, List<(int id, string name)> candidates) ParseRegisterOk(byte[] p)
        {
            using MemoryStream _ms = new (p);
            using BinaryReader _r = new (_ms, Encoding.UTF8, true);
            int _stationId = _r.ReadInt32();
            ushort _count = _r.ReadUInt16();
			List<(int, string)> _list = new (_count);
            for (int _i = 0; _i < _count; _i++)
            {
                int _id = _r.ReadInt32();
                _list.Add((_id, ReadString(_r)));
            }
            return (_stationId, _list);
        }

        // ---- VOTE ----
        public static byte[] BuildVote(int stationId, string voterId, int candidateId)
        {
            using MemoryStream _ms = new ();
            using BinaryWriter _w = new (_ms, Encoding.UTF8, true);
            _w.Write(stationId);
            WriteString(_w, voterId);
            _w.Write(candidateId);
            return _ms.ToArray();
        }
        public static (int stationId, string voterId, int candidateId) ParseVote(byte[] p)
        {
            using MemoryStream _ms = new (p);
            using BinaryReader _r = new (_ms, Encoding.UTF8, true);
            int _stationId = _r.ReadInt32();
            string _voterId = ReadString(_r);
            int _candidateId = _r.ReadInt32();
            return (_stationId, _voterId, _candidateId);
        }

        // ---- VOTE_OK ----
        public static byte[] BuildVoteOk(string voterId)
        {
            using MemoryStream _ms = new ();
            using BinaryWriter _w = new (_ms, Encoding.UTF8, true);
            WriteString(_w, voterId);
            return _ms.ToArray();
        }
        public static string ParseVoteOk(byte[] p)
        {
            using MemoryStream _ms = new (p);
            using BinaryReader _r = new (_ms, Encoding.UTF8, true);
            return ReadString(_r);
        }

        // ---- VOTE_REJ ----
        public static byte[] BuildVoteRej(string voterId, Protocol.RejectReason reason)
        {
            using MemoryStream _ms = new ();
            using BinaryWriter _w = new (_ms, Encoding.UTF8, true);
            WriteString(_w, voterId);
            _w.Write((byte)reason);
            return _ms.ToArray();
        }
        public static (string voterId, Protocol.RejectReason reason) ParseVoteRej(byte[] p)
        {
            using MemoryStream _ms = new (p);
            using BinaryReader _r = new (_ms, Encoding.UTF8, true);
            string _voterId = ReadString(_r);
			Protocol.RejectReason _reason = (Protocol.RejectReason)_r.ReadByte();
            return (_voterId, _reason);
        }

        // ---- STATS ----
        public static byte[] BuildStats(long total, long rejected, int online,
                                        IReadOnlyList<(int id, int votes)> perCandidate)
        {
            using MemoryStream _ms = new ();
            using BinaryWriter _w = new (_ms, Encoding.UTF8, true);
            _w.Write(total);
            _w.Write(rejected);
            _w.Write(online);
            _w.Write((ushort)perCandidate.Count);
            foreach ((int _id, int _votes) in perCandidate) { _w.Write(_id); _w.Write(_votes); }
            return _ms.ToArray();
        }

		public static (long total, long rejected, int online, List<(int id, int votes)> perCandidate)
            ParseStats(byte[] p)
        {
            using MemoryStream _ms = new (p);
            using BinaryReader _r = new (_ms, Encoding.UTF8, true);
            long _total    = _r.ReadInt64();
            long _rejected = _r.ReadInt64();
            int _online    = _r.ReadInt32();
            ushort _count  = _r.ReadUInt16();
			List<(int, int)> _list = new (_count);
            for (int _i = 0; _i < _count; _i++)
            {
                int _id = _r.ReadInt32();
                int _votes = _r.ReadInt32();
                _list.Add((_id, _votes));
            }
            return (_total, _rejected, _online, _list);
        }

        // ---- PING/PONG ----
        public static readonly byte[] Empty = Array.Empty<byte>();

        // ---- BYE ----
        public static byte[] BuildBye(int stationId) => BitConverter.GetBytes(stationId);
        public static int   ParseBye(byte[] p)       => BitConverter.ToInt32(p, 0);

        // ---- ERR ----
        public static byte[] BuildError(int code, string message)
        {
            using MemoryStream _ms = new ();
            using BinaryWriter _w = new (_ms, Encoding.UTF8, true);
            _w.Write(code);
            WriteString(_w, message);
            return _ms.ToArray();
        }
        public static (int code, string message) ParseError(byte[] p)
        {
            using MemoryStream _ms = new (p);
            using BinaryReader _r = new (_ms, Encoding.UTF8, true);
            return (_r.ReadInt32(), ReadString(_r));
        }
    }
}
