using System;
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace CompanionServer.Cameras;

[BurstCompile]
public struct RaycastOutputRangeCodeJob : IJob
{
	private struct Encoder(NativeArray<byte> data, NativeArray<ushort> probabilities)
	{
		private NativeArray<byte> _data = data;

		private NativeArray<ushort> _probabilities = probabilities;

		private ulong _low = 0uL;

		private uint _range = uint.MaxValue;

		private byte _cache = 0;

		private int _cacheSize = 1;

		private int _position = 0;

		public void Bit(int context, bool one)
		{
			uint num = _probabilities[context];
			uint num2 = (_range >> 12) * num;
			if (!one)
			{
				_range = num2;
				_probabilities[context] = (ushort)(num + (4096 - num >> 4));
			}
			else
			{
				_low += num2;
				_range -= num2;
				_probabilities[context] = (ushort)(num - (num >> 4));
			}
			Normalize();
		}

		public void Direct(int value, int bits)
		{
			for (int num = bits - 1; num >= 0; num--)
			{
				_range >>= 1;
				if (((value >> num) & 1) != 0)
				{
					_low += _range;
				}
				Normalize();
			}
		}

		public void Tree(int contexts, int bits, int value)
		{
			int num = 1;
			for (int num2 = bits - 1; num2 >= 0; num2--)
			{
				int num3 = (value >> num2) & 1;
				Bit(contexts + num, num3 != 0);
				num = (num << 1) | num3;
			}
		}

		public void Gamma(int contexts, int value)
		{
			int num = value + 1;
			int num2 = 31 - math.lzcnt(num);
			for (int i = 0; i <= num2; i++)
			{
				Bit(contexts + math.min(i, 15), i < num2);
			}
			int num3 = contexts + 16 + math.min(num2, 15) * 4;
			int num4 = 1;
			for (int num5 = num2 - 1; num5 >= 0; num5--)
			{
				int num6 = (num >> num5) & 1;
				switch (num2 - 1 - num5)
				{
				case 0:
					Bit(num3, num6 != 0);
					break;
				case 1:
					Bit(num3 + 1 + (num4 & 1), num6 != 0);
					break;
				default:
					Direct(num6, 1);
					break;
				}
				num4 = (num4 << 1) | num6;
			}
		}

		public int Finish()
		{
			for (int i = 0; i < 5; i++)
			{
				ShiftLow();
			}
			return _position;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void Normalize()
		{
			while (_range < 16777216)
			{
				_range <<= 8;
				ShiftLow();
			}
		}

		private void ShiftLow()
		{
			if (_low < 4278190080u || _low >= 4294967296L)
			{
				byte b = (byte)(_low >> 32);
				byte b2 = _cache;
				do
				{
					Write((byte)(b2 + b));
					b2 = byte.MaxValue;
				}
				while (--_cacheSize != 0);
				_cache = (byte)(_low >> 24);
			}
			_cacheSize++;
			_low = (_low & 0xFFFFFF) << 8;
		}

		private void Write(byte value)
		{
			if (_position < _data.Length)
			{
				_data[_position] = value;
			}
			_position++;
		}
	}

	public const int Sky = 67043328;

	public const byte StoredMode = 1;

	private const int ProbabilityBits = 12;

	private const int ProbabilityOne = 4096;

	private const int AdaptShift = 4;

	private const uint RangeTop = 16777216u;

	private const int ClassSky = 8;

	private const int ClassEscape = 9;

	private const int ClassNone = 10;

	private const int ClassCount = 11;

	private const int GammaSize = 80;

	private const int CopyLeftContexts = 0;

	private const int CopyUpContexts = 242;

	private const int ClassContexts = 363;

	private const int DistanceZeroContexts = 2299;

	private const int DistanceSignContexts = 2619;

	private const int DistanceGammas = 2699;

	private const int DistanceDirectGammas = 5259;

	private const int AlignmentZeroContexts = 6059;

	private const int AlignmentSignContexts = 6079;

	private const int AlignmentGammas = 6089;

	private const int AlignmentTrees = 6889;

	public const int ProbabilityCount = 7593;

	public int sampleOffset;

	public int cycleLength;

	public int tilesX;

	public int tilesPerPhase;

	[ReadOnly]
	public NativeArray<int> rayOutputs;

	[WriteOnly]
	public NativeArray<int> dataLength;

	public NativeArray<byte> data;

	public void Execute()
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		int length = rayOutputs.Length;
		int num = 1 + length * 3;
		if (data.Length < num)
		{
			throw new InvalidOperationException("Not enough data buffer available to pack rays");
		}
		NativeArray<ushort> probabilities = new NativeArray<ushort>(7593, (Allocator)2, (NativeArrayOptions)0);
		for (int i = 0; i < 7593; i++)
		{
			probabilities[i] = 2048;
		}
		Encoder encoder = new Encoder(data, probabilities);
		for (int j = 0; j < length; j++)
		{
			int num2 = sampleOffset + j;
			if (num2 >= cycleLength)
			{
				num2 -= cycleLength;
			}
			int num3 = num2 % tilesPerPhase;
			int num4 = num3 % tilesX;
			int num5 = ((j >= 1 && num4 > 0) ? (j - 1) : (-1));
			int num6 = ((j >= tilesX && num3 >= tilesX) ? (j - tilesX) : (-1));
			int num7 = ((num6 >= 0 && num4 > 0) ? (num6 - 1) : (-1));
			int num8 = ((num5 >= 0) ? 2 : 3);
			int num9 = rayOutputs[j];
			int num10 = ((num5 >= 0) ? Class(rayOutputs[num5]) : 10);
			int num11 = ((num6 >= 0) ? Class(rayOutputs[num6]) : 10);
			int num12 = num10 * 11 + num11;
			if (num5 >= 0)
			{
				int num13 = ((num6 >= 0 && rayOutputs[num5] == rayOutputs[num6]) ? 1 : 0);
				bool flag = num9 == rayOutputs[num5];
				encoder.Bit(num12 * 2 + num13, flag);
				if (flag)
				{
					continue;
				}
				if (num6 >= 0 && num13 == 0)
				{
					flag = num9 == rayOutputs[num6];
					encoder.Bit(242 + num12, flag);
					if (flag)
					{
						continue;
					}
				}
			}
			int num14 = Distance(num9);
			int num15 = Alignment(num9);
			int num16 = Class(num9);
			encoder.Tree(363 + num12 * 16, 4, num16);
			switch (num16)
			{
			case 9:
				encoder.Direct(num14, 10);
				encoder.Direct(num15, 6);
				encoder.Direct(Material(num9), 8);
				continue;
			case 8:
				continue;
			}
			bool flag2 = num5 >= 0 && num10 == num16;
			bool flag3 = num6 >= 0 && num11 == num16;
			bool flag4 = num7 >= 0 && Class(rayOutputs[num7]) == num16;
			int num22;
			int num23;
			if (flag2 & flag3)
			{
				int num17 = Distance(rayOutputs[num5]);
				int num18 = Distance(rayOutputs[num6]);
				if (flag4)
				{
					int num19 = Distance(rayOutputs[num7]);
					int num20 = math.max(num17, num18);
					int num21 = math.min(num17, num18);
					if (num19 >= num20)
					{
						num22 = num21;
					}
					else
					{
						num22 = ((num19 <= num21) ? num20 : (num17 + num18 - num19));
					}
				}
				else
				{
					num22 = num17 + num18 >> 1;
				}
				num23 = Activity(math.abs(num17 - num18));
			}
			else if (flag2)
			{
				num22 = Distance(rayOutputs[num5]);
				num23 = ((num8 == 3) ? 7 : math.min(7, 1 + num8));
			}
			else if (flag3)
			{
				num22 = Distance(rayOutputs[num6]);
				num23 = math.min(7, 1 + num8);
			}
			else
			{
				num22 = -1;
				num23 = 0;
			}
			if (num22 >= 0)
			{
				int num24 = num14 - num22;
				encoder.Bit(2299 + (num16 * 8 + num23) * 4 + num8, num24 != 0);
				if (num24 != 0)
				{
					encoder.Bit(2619 + num16 * 8 + num23, num24 < 0);
					encoder.Gamma(2699 + (num23 * 4 + num8) * 80, math.abs(num24) - 1);
				}
			}
			else
			{
				encoder.Gamma(5259 + num16 * 80, num14);
			}
			if (flag2 | flag3)
			{
				int num25 = ((flag2 & flag3) ? (Alignment(rayOutputs[num5]) + Alignment(rayOutputs[num6]) + 1 >> 1) : Alignment(rayOutputs[flag2 ? num5 : num6]));
				int num26 = num15 - num25;
				encoder.Bit(6059 + num16 * 2 + ((num14 == num22) ? 1 : 0), num26 != 0);
				if (num26 != 0)
				{
					encoder.Bit(6079 + num16, num26 < 0);
					encoder.Gamma(6089 + num16 * 80, math.abs(num26) - 1);
				}
			}
			else
			{
				encoder.Tree(6889 + num16 * 64, 6, num15);
			}
		}
		int num27 = encoder.Finish();
		probabilities.Dispose();
		if (num27 >= num)
		{
			data[0] = 1;
			for (int k = 0; k < length; k++)
			{
				int ray = rayOutputs[k];
				int num28 = Distance(ray);
				data[1 + k * 3] = (byte)(num28 >> 2);
				data[2 + k * 3] = (byte)(((num28 & 3) << 6) | Alignment(ray));
				data[3 + k * 3] = (byte)Material(ray);
			}
			num27 = num;
		}
		dataLength[0] = num27;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Distance(int ray)
	{
		return (ray >> 16) & 0x3FF;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Alignment(int ray)
	{
		return (ray >> 8) & 0x3F;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Material(int ray)
	{
		return ray & 0xFF;
	}

	private static int Class(int ray)
	{
		if (ray == 67043328)
		{
			return 8;
		}
		int num = Material(ray);
		if (num >= 8)
		{
			return 9;
		}
		return num;
	}

	private static int Activity(int difference)
	{
		if (difference <= 2)
		{
			return difference;
		}
		if (difference <= 4)
		{
			return 3;
		}
		if (difference <= 8)
		{
			return 4;
		}
		if (difference <= 16)
		{
			return 5;
		}
		if (difference <= 64)
		{
			return 6;
		}
		return 7;
	}
}
