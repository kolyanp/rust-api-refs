using System.Runtime.CompilerServices;

namespace System.Diagnostics.Metrics;

internal struct LabelInstruction(int sourceIndex, string labelName)
{
	public int SourceIndex
	{
		[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
		get;
	} = sourceIndex;

	public string LabelName
	{
		[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
		get;
	} = labelName;
}
