using System;

public class PlayerInput(BasePlayer owner) : EntityComponentProxy<BasePlayer>(owner)
{
	[NonSerialized]
	public InputState state = new InputState();

	[NonSerialized]
	public bool hadInputBuffer = true;
}
