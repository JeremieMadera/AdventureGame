using System;

namespace AdventureGame;

public class Potion : Item
{
	public Potion(string name, string description) : base(name, description)
	{
	}

	public override bool TryUse(Player player, string? target, out string message)
	{
		ArgumentNullException.ThrowIfNull(player);
		if (target is not null)
		{
			message = "The Potion does not accept a target.";
			return false;
		}

		return player.TryRecoverWithPotion(this, out message);
	}
}
