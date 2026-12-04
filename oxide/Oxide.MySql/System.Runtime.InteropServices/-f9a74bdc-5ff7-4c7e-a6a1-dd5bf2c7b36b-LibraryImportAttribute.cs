namespace System.Runtime.InteropServices;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
internal sealed class _003Cf9a74bdc_002D5ff7_002D4c7e_002Da6a1_002Ddd5bf2c7b36b_003ELibraryImportAttribute : Attribute
{
	public string LibraryName { get; }

	public string EntryPoint { get; set; }

	public _003Cd93346d1_002D5d6a_002D4222_002D821b_002D26c883059777_003EStringMarshalling StringMarshalling { get; set; }

	public Type StringMarshallingCustomType { get; set; }

	public bool SetLastError { get; set; }

	public _003Cf9a74bdc_002D5ff7_002D4c7e_002Da6a1_002Ddd5bf2c7b36b_003ELibraryImportAttribute(string libraryName)
	{
		LibraryName = libraryName;
	}
}
