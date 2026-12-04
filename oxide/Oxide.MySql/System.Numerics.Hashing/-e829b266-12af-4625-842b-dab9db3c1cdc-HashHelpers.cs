namespace System.Numerics.Hashing;

internal static class _003Ce829b266_002D12af_002D4625_002D842b_002Ddab9db3c1cdc_003EHashHelpers
{
	public static readonly int RandomSeed = Guid.NewGuid().GetHashCode();

	public static int Combine(int h1, int h2)
	{
		uint num = (uint)((h1 << 5) | (h1 >>> 27));
		return ((int)num + h1) ^ h2;
	}
}
