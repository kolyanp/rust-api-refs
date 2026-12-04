using System;
using UnityEngine.Serialization;

public class RoomDoorwayDefinition : PrefabAttribute
{
	[FormerlySerializedAs("FillerSocketNames")]
	public string[] DoorSocketNames;

	protected override Type GetIndexedType()
	{
		return typeof(RoomDoorwayDefinition);
	}
}
