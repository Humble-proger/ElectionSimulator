namespace VotingCommon.Core
{
	using VotingCommon.Interfaces;

	public sealed class NullCipher : ICipher
	{
		public byte[] Decrypt(byte[] payload) => payload;
		public byte[] Encrypt(byte[] payload) => payload;
	}
}
