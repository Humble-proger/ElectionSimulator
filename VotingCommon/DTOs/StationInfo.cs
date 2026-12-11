namespace VotingCommon.DTOs
{
    public class StationInfo
    {
		public int Id = default;
        public string Name = string.Empty;
        public DateTime LastActivity;
        public int VotesSent = default;
        public bool Online = default;
    }
}
