using System;
using System.IO;
using Xunit;

namespace AdventureGame.Tests;

[Collection("Console I/O")]
public class MapCommandTests
{
	private static string Play(params string[] commands)
	{
		TextReader originalInput = Console.In;
		TextWriter originalOutput = Console.Out;
		using StringReader input = new StringReader(string.Join(Environment.NewLine, commands));
		using StringWriter output = new StringWriter();

		try
		{
			Console.SetIn(input);
			Console.SetOut(output);
			Program.Main();
		}
		finally
		{
			Console.SetIn(originalInput);
			Console.SetOut(originalOutput);
		}

		return output.ToString();
	}

	[Fact]
	public void MapCommand_ValidatesArgumentsThroughInterface()
	{
		ICommand command = new MapCommand();

		Assert.Equal(ICommand.MAP, command.Verb);
		Assert.True(command.HasValidArguments(new[] { ICommand.MAP }, out _));
		Assert.False(command.HasValidArguments(new[] { ICommand.MAP, "EXTRA" }, out string error));
		Assert.Equal("MAP takes no arguments.", error);
	}

	[Fact]
	public void RenderMap_ReflectsCurrentRoomDoorsDarknessAndLeverChanges()
	{
		Room entrance = new Room("Entrance", "A lit entrance.");
		Room cellar = new Room("Cellar", "A lit cellar.");
		Room gallery = new Room("Gallery", "A lit gallery.");
		Room archive = new Room("Archive", "A dark archive.", false);
		Room storage = new Room("Storage", "A lit storeroom.");
		Room workshop = new Room("Workshop", "A lit workshop.");

		entrance.Connect(Room.SOUTH, cellar);
		entrance.Connect(Room.EAST, gallery);
		gallery.Connect(Room.NORTH, archive);
		gallery.Connect(Room.EAST, storage);

		entrance.AttachDoor(Room.SOUTH, new Door("Wooden Door"));
		gallery.AttachDoor(Room.EAST, new Door("Iron Door", new Item("Iron Key", "Key")));
		Lever lever = new Lever("Lever", storage, workshop, Room.NORTH);

		Player player = new Player(entrance);
		string before = MapCommand.RenderMap(player);

		Assert.Contains("[Entrance*]", before);
		Assert.Contains("[Archive (Dark)]", before);
		Assert.Contains("=X=", before);
		Assert.DoesNotContain("[Workshop]", before);

		Assert.True(lever.TryActivate(out _));
		string after = MapCommand.RenderMap(player);
		Assert.Contains("[Workshop]", after);
	}

	[Fact]
	public void UnlockedWoodenDoor_OpensWithoutKeyAndAllowsRoundTrip()
	{
		string output = Play("GO SOUTH", "OPEN WOODEN DOOR", "GO SOUTH", "LOOK", "GO NORTH", "QUIT");

		Assert.Contains("The Wooden Door is closed. You cannot pass.", output);
		Assert.Contains("You open the Wooden Door.", output);
		Assert.Contains("You move SOUTH to Cellar.", output);
		Assert.Contains("You move NORTH to Entrance.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Map_WorksInLitRoomRevealsWorkshopAfterLeverAndRespectsGrue()
	{
		string litAndLever = Play(
			"MAP", "GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "INTERACT LEVER", "MAP", "QUIT");

		int firstMap = litAndLever.IndexOf("Dungeon Map:", StringComparison.Ordinal);
		Assert.True(firstMap >= 0);
		int afterLever = litAndLever.IndexOf("You pull the Lever.", firstMap, StringComparison.Ordinal);
		string secondSection = litAndLever.Substring(afterLever);
		Assert.Contains("[Storage*]", secondSection);
		Assert.Contains("[Workshop]", secondSection);
		Assert.Contains("[Inner Hall]", secondSection);

		string darkFatal = Play("GO EAST", "GO NORTH", "MAP", "QUIT");
		Assert.Contains("A Grue devours you. You have been defeated.", darkFatal);
		Assert.DoesNotContain("Dungeon Map:", darkFatal);

		string darkMalformed = Play("GO EAST", "GO NORTH", "MAP EXTRA", "GO SOUTH", "QUIT");
		Assert.Contains("MAP takes no arguments.", darkMalformed);
		Assert.Contains("You move SOUTH to Gallery.", darkMalformed);
		Assert.DoesNotContain("A Grue devours you.", darkMalformed);
	}
}
