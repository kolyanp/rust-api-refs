using System.Runtime.CompilerServices;

namespace System.Buffers;

internal sealed class ArrayMemoryPool<T> : MemoryPool<T>
{
	private sealed class ArrayMemoryPoolBuffer : IMemoryOwner<T>, IDisposable
	{
		private T[] _array;

		public Memory<T> Memory
		{
			get
			{
				T[] array = _array;
				if (array == null)
				{
					_003C0c1fd58c_002D2c85_002D4dbd_002D8132_002D701b5e4f667d_003EThrowHelper.ThrowObjectDisposedException_ArrayMemoryPoolBuffer();
				}
				return new Memory<T>(array);
			}
		}

		public ArrayMemoryPoolBuffer(int size)
		{
			_array = ArrayPool<T>.Shared.Rent(size);
		}

		public void Dispose()
		{
			T[] array = _array;
			if (array != null)
			{
				_array = null;
				ArrayPool<T>.Shared.Return(array);
			}
		}
	}

	private const int s_maxBufferSize = int.MaxValue;

	public sealed override int MaxBufferSize => int.MaxValue;

	public sealed override IMemoryOwner<T> Rent(int minimumBufferSize = -1)
	{
		if (minimumBufferSize == -1)
		{
			minimumBufferSize = 1 + 4095 / Unsafe.SizeOf<T>();
		}
		else if ((uint)minimumBufferSize > 2147483647u)
		{
			_003C0c1fd58c_002D2c85_002D4dbd_002D8132_002D701b5e4f667d_003EThrowHelper.ThrowArgumentOutOfRangeException(_003Ccccc8d2b_002De9fa_002D4185_002D8713_002D10bad13da0c1_003EExceptionArgument.minimumBufferSize);
		}
		return new ArrayMemoryPoolBuffer(minimumBufferSize);
	}

	protected sealed override void Dispose(bool disposing)
	{
	}
}
