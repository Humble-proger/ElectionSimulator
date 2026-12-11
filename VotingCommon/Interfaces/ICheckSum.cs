namespace VotingCommon.Interfaces
{
    public interface ICheckSum
    {
        public int Size { get; }
        public byte[] Compute(byte[] data, int offset, int count);
    }
}
