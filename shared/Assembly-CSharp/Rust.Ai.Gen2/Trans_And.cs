namespace Rust.Ai.Gen2;

public class Trans_And : Trans_Composite
{
	protected override bool EvaluateInternal(ref FSMPayload payload)
	{
		using (TimeWarning.New("Trans_And"))
		{
			FSMTransitionBase[] array = TransitionArray;
			for (int i = 0; i < array.Length; i++)
			{
				if (!array[i].Evaluate(ref payload))
				{
					return false;
				}
			}
			return true;
		}
	}

	protected override string GetNameSeparator()
	{
		return "&&";
	}
}
