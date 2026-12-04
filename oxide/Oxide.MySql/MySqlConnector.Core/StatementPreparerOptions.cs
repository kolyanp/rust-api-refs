using System;

namespace MySqlConnector.Core;

[Flags]
internal enum StatementPreparerOptions
{
	None = 0,
	AllowUserVariables = 1,
	AllowOutputParameters = 4,
	DateTimeUtc = 8,
	DateTimeLocal = 0x10,
	GuidFormatChar36 = 0x20,
	GuidFormatChar32 = 0x40,
	GuidFormatBinary16 = GuidFormatChar36 | GuidFormatChar32,
	GuidFormatTimeSwapBinary16 = 0x80,
	GuidFormatLittleEndianBinary16 = GuidFormatChar36 | GuidFormatTimeSwapBinary16,
	GuidFormatMask = GuidFormatBinary16 | GuidFormatTimeSwapBinary16,
	NoBackslashEscapes = 0x100,
	AppendSemicolon = 0x200
}
