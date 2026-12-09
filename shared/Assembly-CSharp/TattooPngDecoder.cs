using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using UnityEngine;

public static class TattooPngDecoder
{
	private const int SignatureLength = 8;

	private const int ColorTypeRgb = 2;

	private const int ColorTypeRgba = 6;

	public static bool TryReadHeader(byte[] png, out int width, out int height, out int bytesPerPixel)
	{
		width = (height = (bytesPerPixel = 0));
		if (png == null || png.Length < 33 || png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71)
		{
			return false;
		}
		if (png[12] != 73 || png[13] != 72 || png[14] != 68 || png[15] != 82)
		{
			return false;
		}
		width = ReadInt32(png, 16);
		height = ReadInt32(png, 20);
		byte b = png[24];
		byte b2 = png[25];
		byte b3 = png[28];
		bytesPerPixel = ((b2 == 6) ? 4 : 3);
		if (width > 0 && height > 0 && b == 8 && (b2 == 2 || b2 == 6))
		{
			return b3 == 0;
		}
		return false;
	}

	public unsafe static void Decode(byte[] png, int width, int height, Color32* output)
	{
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		if (!TryReadHeader(png, out var width2, out var height2, out var bytesPerPixel) || width2 != width || height2 != height)
		{
			throw new InvalidDataException("Unsupported PNG");
		}
		using DeflateStream deflateStream = new DeflateStream(ReadImageData(png), CompressionMode.Decompress);
		int num = width * bytesPerPixel;
		byte[] array = new byte[num];
		byte[] array2 = new byte[num];
		for (int i = 0; i < height; i++)
		{
			int filter = deflateStream.ReadByte();
			ReadExactly(deflateStream, array);
			Unfilter(filter, array, array2, bytesPerPixel);
			Color32* ptr = output + (height - 1 - i) * width;
			fixed (byte* ptr2 = array)
			{
				if (bytesPerPixel == 4)
				{
					Buffer.MemoryCopy(ptr2, ptr, num, num);
				}
				else
				{
					for (int j = 0; j < width; j++)
					{
						Unsafe.Write(ptr + j, new Color32(ptr2[j * 3], ptr2[j * 3 + 1], ptr2[j * 3 + 2], byte.MaxValue));
					}
				}
			}
			byte[] array3 = array2;
			byte[] array4 = array;
			array = array3;
			array2 = array4;
		}
	}

	private static MemoryStream ReadImageData(byte[] png)
	{
		MemoryStream memoryStream = new MemoryStream(png.Length);
		int num;
		for (int i = 8; i + 8 <= png.Length; i += 12 + num)
		{
			num = ReadInt32(png, i);
			bool num2 = png[i + 4] == 73 && png[i + 5] == 68 && png[i + 6] == 65 && png[i + 7] == 84;
			if (num < 0 || (long)i + 12L + num > png.Length)
			{
				throw new InvalidDataException("Truncated PNG chunk");
			}
			if (num2)
			{
				memoryStream.Write(png, i + 8, num);
			}
		}
		if (memoryStream.Length < 2)
		{
			throw new InvalidDataException("PNG has no image data");
		}
		memoryStream.Position = 2L;
		return memoryStream;
	}

	private static void Unfilter(int filter, byte[] row, byte[] previous, int bytesPerPixel)
	{
		switch (filter)
		{
		case 1:
		{
			for (int l = bytesPerPixel; l < row.Length; l++)
			{
				row[l] += row[l - bytesPerPixel];
			}
			break;
		}
		case 2:
		{
			for (int j = 0; j < row.Length; j++)
			{
				row[j] += previous[j];
			}
			break;
		}
		case 3:
		{
			for (int k = 0; k < row.Length; k++)
			{
				int num = ((k >= bytesPerPixel) ? row[k - bytesPerPixel] : 0);
				row[k] += (byte)(num + previous[k] >> 1);
			}
			break;
		}
		case 4:
		{
			for (int i = 0; i < row.Length; i++)
			{
				int left = ((i >= bytesPerPixel) ? row[i - bytesPerPixel] : 0);
				int upLeft = ((i >= bytesPerPixel) ? previous[i - bytesPerPixel] : 0);
				row[i] += Paeth(left, previous[i], upLeft);
			}
			break;
		}
		default:
			throw new InvalidDataException($"Unknown PNG filter {filter}");
		case 0:
			break;
		}
	}

	private static byte Paeth(int left, int up, int upLeft)
	{
		int num = left + up - upLeft;
		int num2 = Math.Abs(num - left);
		int num3 = Math.Abs(num - up);
		int num4 = Math.Abs(num - upLeft);
		if (num2 <= num3 && num2 <= num4)
		{
			return (byte)left;
		}
		if (num3 > num4)
		{
			return (byte)upLeft;
		}
		return (byte)up;
	}

	private static void ReadExactly(Stream stream, byte[] buffer)
	{
		int num;
		for (int i = 0; i < buffer.Length; i += num)
		{
			num = stream.Read(buffer, i, buffer.Length - i);
			if (num == 0)
			{
				throw new InvalidDataException("PNG image data ended early");
			}
		}
	}

	private static int ReadInt32(byte[] data, int offset)
	{
		return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
	}
}
