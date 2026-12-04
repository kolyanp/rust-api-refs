using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Rust.UI.MainMenu;

public class FakeSteamPlayerItem : IPlayerItem
{
	private static ulong nextId = ulong.MaxValue;

	public ulong Id { get; }

	public int DefinitionId { get; }

	public int Quantity { get; set; }

	public DateTimeOffset Acquired { get; }

	public ulong WorkshopId => 0uL;

	public string ItemShortName { get; }

	public Dictionary<string, string> Properties { get; } = new Dictionary<string, string>();

	public FakeSteamPlayerItem(int definitionId, string shortName, int quantity = 1)
	{
		Id = nextId--;
		DefinitionId = definitionId;
		ItemShortName = shortName;
		Quantity = quantity;
		Acquired = DateTimeOffset.UtcNow;
	}

	public string GetProperty(string name)
	{
		Properties.TryGetValue(name, out var value);
		return value;
	}

	public Task Consume()
	{
		throw new NotSupportedException("Fake inventory items cannot be consumed through Steam");
	}
}
