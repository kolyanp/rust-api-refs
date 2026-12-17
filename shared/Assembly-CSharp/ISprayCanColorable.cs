public interface ISprayCanColorable
{
	EntityColorSwapLookup.ColorDataset colorDataset { get; }

	uint colorId { get; }

	void SetColorId(uint colorId);
}
