namespace VotingCommon.Interfaces
{
    public interface ICipher
    {
		public byte[] Encrypt(byte[] payload);
        public byte[] Decrypt(byte[] payload);
    }
}
