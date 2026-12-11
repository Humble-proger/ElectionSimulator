namespace VotingServer.Core
{
    using VotingCommon.DTOs;
	using VotingCommon.Core;

	/// <summary>
    /// Потокобезопасная модель подсчёта голосов.
    /// Все публичные методы захватывают внутренний lock; наружу отдаются копии.
    /// </summary>
	public class ElectionModel
    {
		private readonly object _sync = new object();
        private readonly List<Candidate> _candidates = new List<Candidate>();
        private readonly HashSet<string> _voterIds = new HashSet<string>();
        private readonly Dictionary<int, StationInfo> _stations = new Dictionary<int, StationInfo>();

        private long _totalVotes;
        private long _rejectedVotes;

        public bool CheckDuplicates { get; set; } = true;

        public void Configure(IEnumerable<string> candidateNames)
        {
            lock (_sync)
            {
                _candidates.Clear();
                int _id = 1;
                foreach (string _raw in candidateNames)
                {
					// Имена кандидатов приходят из GUI; на всякий случай подрезаем пробелы.
					string _name = (_raw ?? string.Empty).Trim();
                    if (_name.Length == 0) continue;
                    _candidates.Add(new Candidate { Id = _id++, Name = _name });
                }
                _voterIds.Clear();
                _stations.Clear();
                _totalVotes = 0;
                _rejectedVotes = 0;
            }
        }

        // ---------- Снимки состояния для GUI ----------

        public List<Candidate> GetCandidates()
        {
            lock (_sync)
                return _candidates
                    .Select(c => new Candidate { Id = c.Id, Name = c.Name, Votes = c.Votes })
                    .ToList();
        }

        /// <summary>Список (id, name) для сборки payload REG_OK.</summary>
        public List<(int id, string name)> GetCandidateList()
        {
            lock (_sync)
                return _candidates.Select(c => (c.Id, c.Name)).ToList();
        }

        public List<StationInfo> GetStations()
        {
            lock (_sync)
                return _stations.Values
                    .Select(s => new StationInfo
                    {
                        Id = s.Id,
                        Name = s.Name,
                        VotesSent = s.VotesSent,
                        Online = s.Online,
                        LastActivity = s.LastActivity
                    })
                    .ToList();
        }

        public long TotalVotes    { get { lock (_sync) return _totalVotes; } }
        public long RejectedVotes { get { lock (_sync) return _rejectedVotes; } }

        // ---------- Регистрация участков ----------

        public void RegisterStation(int stationId, string name)
        {
            lock (_sync)
            {
                if (_stations.TryGetValue(stationId, out StationInfo? _s))
                {
                    _s.Name = (name ?? string.Empty).Trim();
                    _s.Online = true;
                    _s.LastActivity = DateTime.Now;
                }
                else
                {
                    _stations[stationId] = new StationInfo
                    {
                        Id = stationId,
                        Name = (name ?? string.Empty).Trim(),
                        Online = true,
                        LastActivity = DateTime.Now
                    };
                }
            }
        }

        public void UnregisterStation(int stationId)
        {
            lock (_sync)
                if (_stations.TryGetValue(stationId, out StationInfo? _s)) _s.Online = false;
        }

        public void TouchStation(int stationId)
        {
            lock (_sync)
                if (_stations.TryGetValue(stationId, out StationInfo? _s)) _s.LastActivity = DateTime.Now;
        }

        // ---------- Приём голоса ----------

        /// <summary>Попытка принять голос. Возвращает false с причиной отказа.</summary>
        public bool TryVote(int stationId, string voterId, int candidateId, out string? reason)
        {
            lock (_sync)
            {
                reason = null;

                Candidate? _candidate = null;
                foreach (Candidate _c in _candidates)
                    if (_c.Id == candidateId) { _candidate = _c; break; }

                if (_candidate == null)
                {
                    reason = "неизвестный кандидат";
                    _rejectedVotes++;
                    return false;
                }

                if (CheckDuplicates && !_voterIds.Add(voterId))
                {
                    reason = "повторный голос";
                    _rejectedVotes++;
                    return false;
                }

                _candidate.Votes++;
                _totalVotes++;

                if (_stations.TryGetValue(stationId, out StationInfo? _st))
                {
                    _st.VotesSent++;
                    _st.LastActivity = DateTime.Now;
                }
                return true;
            }
        }

        // ---------- Сборка payload'ов для исходящих кадров ----------

        /// <summary>
        /// Payload для кадра REG_OK:
        /// int32 stationId, ushort count, [int32 id, string name] × count.
        /// </summary>
        public byte[] BuildRegisterOkPayload(int stationId)
        {
            List<(int id, string name)> _list;
            lock (_sync)
                _list = _candidates.Select(c => (c.Id, c.Name)).ToList();

            return Payloads.BuildRegisterOk(stationId, _list);
        }

        /// <summary>
        /// Payload для кадра STATS:
        /// int64 total, int64 rejected, int32 online, ushort count, [int32 id, int32 votes] × count.
        /// </summary>
        public byte[] BuildStatsPayload()
        {
            long _total, _rejected;
            int _online;
            List<(int id, int votes)> _per;

            lock (_sync)
            {
                _total = _totalVotes;
                _rejected = _rejectedVotes;
                _online = _stations.Values.Count(s => s.Online);
                _per = _candidates.Select(c => (c.Id, c.Votes)).ToList();
            }

            return Payloads.BuildStats(_total, _rejected, _online, _per);
        }
    }
}
