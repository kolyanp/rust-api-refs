using System.Runtime.CompilerServices;

namespace System;

internal static class _003Cffb85a24_002D4b61_002D4c7e_002Da86f_002D4f875777576c_003EThrowHelper
{
	internal static void ThrowArgumentNullException(ExceptionArgument argument)
	{
		throw GetArgumentNullException(argument);
	}

	internal static void ThrowArgumentOutOfRangeException(ExceptionArgument argument)
	{
		throw GetArgumentOutOfRangeException(argument);
	}

	private static ArgumentNullException GetArgumentNullException(ExceptionArgument argument)
	{
		return new ArgumentNullException(GetArgumentName(argument));
	}

	private static ArgumentOutOfRangeException GetArgumentOutOfRangeException(ExceptionArgument argument)
	{
		return new ArgumentOutOfRangeException(GetArgumentName(argument));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string GetArgumentName(ExceptionArgument argument)
	{
		return argument.ToString();
	}
}
