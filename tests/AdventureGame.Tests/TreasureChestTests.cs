using System;
using System.IO;
using Xunit;

namespace AdventureGame.Tests;

[Collection("Console I/O")]
public class TreasureChestTests
{
	[Fact]
	public void Chest_BeginsLockedWithContainedTreasureAndRejectsLookalikeKey()
	{
		Room hall = new Room("Inner Hall", "A lit hall.");
		Item key = new Item("Chest Key", "The correct key.");
		Item lookalike = new Item("Chest Key", "A different key.");
		Item treasure = new Item("Treasure", "The objective.");
		TreasureChest chest = new TreasureChest("Treasure Chest", key, treasure);
		hall.PlaceChest(chest);
		hall.PlaceItem(lookalike);
		Player player = new Player(hall);

		Assert.True(chest.IsLocked);
		Assert.False(chest.IsOpen);
		Assert.Same(treasure, chest.ContainedTreasure);
		Assert.DoesNotContain(hall.Items, item => ReferenceEquals(item, treasure));
		Assert.False(player.TryTake("Treasure", out _));
		Assert.False(player.TryTake("Treasure Chest", out _));
		Assert.True(player.TryTake("Chest Key", out _));
		Assert.True(player.Carries(lookalike));
		Assert.False(chest.TryOpen(player, out string message));
		Assert.Contains("locked", message);
		Assert.True(chest.IsLocked);
		Assert.False(chest.IsOpen);
		Assert.Same(treasure, chest.ContainedTreasure);
		Assert.DoesNotContain(hall.Items, item => ReferenceEquals(item, treasure));
	}

	[Fact]
	public void Chest_OpeningReleasesSameItemOnceAndTakeMovesItToPlayer()
	{
		Room hall = new Room("Inner Hall", "A lit hall.");
		Item key = new Item("Chest Key", "The correct key.");
		Item treasure = new Item("Treasure", "The objective.");
		TreasureChest chest = new TreasureChest("Treasure Chest", key, treasure);
		hall.PlaceChest(chest);
		hall.PlaceItem(key);
		Player player = new Player(hall);
		IOpenable selected = chest;

		Assert.False(selected.TryOpen(player, out _));
		Assert.True(player.TryTake("Chest Key", out _));
		Assert.True(selected.TryOpen(player, out string opened));
		Assert.Contains("Inner Hall", opened);
		Assert.False(chest.IsLocked);
		Assert.True(chest.IsOpen);
		Assert.Null(chest.ContainedTreasure);
		Assert.Single(hall.Items);
		Assert.Same(treasure, hall.Items[0]);
		Assert.True(player.Carries(key));
		Assert.False(selected.TryOpen(player, out string again));
		Assert.Contains("already open", again);
		Assert.Single(hall.Items);

		Assert.True(player.TryTake("Treasure", out _));
		Assert.Empty(hall.Items);
		Assert.True(player.Carries(treasure));
		Assert.True(player.Carries(key));
		Assert.Equal(2, player.Inventory.Count);
	}

	[Fact]
	public void Chest_RemoteCommandCannotReleaseTreasure()
	{
		Room hall = new Room("Inner Hall", "A lit hall.");
		Room gallery = new Room("Gallery", "A lit gallery.");
		hall.Connect(Room.WEST, gallery);
		Item key = new Item("Chest Key", "The correct key.");
		Item treasure = new Item("Treasure", "The objective.");
		TreasureChest chest = new TreasureChest("Treasure Chest", key, treasure);
		hall.PlaceItem(key);
		hall.PlaceChest(chest);
		Player player = new Player(hall);
		Assert.True(player.TryTake("Chest Key", out _));
		Assert.True(player.TryMove(Room.WEST, out _));
		new OpenCommand().Execute(player, "Treasure Chest");
		Assert.False(chest.IsOpen);
		Assert.Same(treasure, chest.ContainedTreasure);
		Assert.Empty(hall.Items);
		Assert.Empty(gallery.Items);
		Assert.True(player.TryMove(Room.EAST, out _));
		new OpenCommand().Execute(player, "Treasure Chest");
		Assert.True(chest.IsOpen);
	}

	[Fact]
	public void Room_RejectsDuplicateChestPlacement()
	{
		Room hall = new Room("Inner Hall", "A lit hall.");
		Item key = new Item("Chest Key", "The correct key.");
		Item treasure = new Item("Treasure", "The objective.");
		TreasureChest chest = new TreasureChest("Treasure Chest", key, treasure);
		TreasureChest second = new TreasureChest("Second Chest", key, new Item("Gem", "A gem."));

		hall.PlaceChest(chest);
		Assert.Throws<InvalidOperationException>(() => hall.PlaceChest(chest));
		Assert.Throws<InvalidOperationException>(() => hall.PlaceChest(second));
		Assert.Same(chest, hall.Chest);
	}

	[Fact]
	public void Room_FindOpenableRetainsIronDoorAndFindsTheChest()
	{
		Room gallery = new Room("Gallery", "A lit gallery.");
		Room storage = new Room("Storage", "A lit storeroom.");
		gallery.Connect(Room.EAST, storage);
		Item ironKey = new Item("Iron Key", "The compatible key.");
		Door door = new Door("Iron Door", ironKey);
		gallery.AttachDoor(Room.EAST, door);
		gallery.PlaceItem(ironKey);
		Player player = new Player(gallery);

		IOpenable? found = gallery.FindOpenable("IRON DOOR");
		Assert.Same(door, found);
		Assert.False(found!.TryOpen(player, out _));
		Assert.True(player.TryTake("Iron Key", out _));
		Assert.True(found!.TryOpen(player, out _));
		Assert.True(door.IsOpen);
		Assert.True(player.TryMove(Room.EAST, out _));
		Assert.Same(storage, player.CurrentRoom);

		Item chestKey = new Item("Chest Key", "The correct key.");
		Item treasure = new Item("Treasure", "The objective.");
		TreasureChest chest = new TreasureChest("Treasure Chest", chestKey, treasure);
		storage.PlaceChest(chest);
		Assert.Same(chest, storage.FindOpenable("treasure chest"));
		Assert.Null(gallery.FindOpenable("Treasure Chest"));
	}

	[Fact]
	public void VictoryCondition_RequiresTheDesignatedTreasureReference()
	{
		Room hall = new Room("Inner Hall", "A lit hall.");
		Item objective = new Item("Treasure", "The actual objective.");
		Item lookalike = new Item("Treasure", "A replica.");
		hall.PlaceItem(lookalike);
		Player player = new Player(hall);

		Assert.True(player.TryTake("Treasure", out _));
		Assert.True(player.Carries(lookalike));
		Assert.False(player.Carries(objective));
		Assert.NotSame(objective, lookalike);
	}

	[Fact]
	public void Chest_IsHiddenInUnlitRoomAndDoesNotEnterItemCollection()
	{
		Room darkVault = new Room("Dark Vault", "A sealed underground vault.", false);
		Item key = new Item("Chest Key", "The correct key.");
		Item treasure = new Item("Treasure", "The objective.");
		TreasureChest chest = new TreasureChest("Treasure Chest", key, treasure);
		darkVault.PlaceItem(key);
		darkVault.PlaceChest(chest);
		Player player = new Player(darkVault);

		string throughPlayer = Capture(() => Program.ShowRoom(player));
		Assert.Contains("It is dark", throughPlayer);
		Assert.DoesNotContain("Treasure Chest", throughPlayer);
		Assert.DoesNotContain("A sealed underground vault.", throughPlayer);
		Assert.Empty(player.Inventory);
		Assert.DoesNotContain(darkVault.Items, item => ReferenceEquals(item, treasure));
	}

	private static string Capture(Action action)
	{
		TextWriter original = Console.Out;
		using StringWriter output = new StringWriter();

		try
		{
			Console.SetOut(output);
			action();
		}
		finally
		{
			Console.SetOut(original);
		}

		return output.ToString();
	}
}
