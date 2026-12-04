namespace ConVar;

[Factory("character")]
public class Character : ConsoleSystem
{
	[ClientVar(DeveloperOnly = true, Help = "Developer: allow changing body type in the character creator despite the manifest lock")]
	public static bool UnlockBodyType;

	[ClientVar(DeveloperOnly = true, Help = "Developer: allow changing lineage (face family) in the character creator despite the manifest lock")]
	public static bool UnlockLineage;
}
