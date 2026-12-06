using System;
using System.IO;
using Xunit;

namespace AdventureGame.Tests;

[CollectionDefinition("Console I/O", DisableParallelization = true)]
public class ConsoleIoCollection
{
}

[Collection("Console I/O")]
public class GrueCommandTests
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
	public void Grue_InterceptsUnsafeAttemptsButAllowsMalformedInputAndRetreat()
	{
		string fatalMove = Play("GO EAST", "GO NORTH", "GO UP", "QUIT");
		Assert.Contains("A Grue devours you. You have been defeated.", fatalMove);
		Assert.DoesNotContain("Unknown direction UP.", fatalMove);
		Assert.DoesNotContain("You leave the dungeon.", fatalMove);

		string safeRetreat = Play("GO EAST", "GO NORTH", "LOOK EXTRA", "GO SOUTH", "QUIT");
		Assert.Contains("LOOK takes no arguments.", safeRetreat);
		Assert.Contains("You move SOUTH to Gallery.", safeRetreat);
		Assert.DoesNotContain("A Grue devours you.", safeRetreat);
		Assert.Contains("You leave the dungeon.", safeRetreat);

		string fatalTake = Play("GO EAST", "GO NORTH", "TAKE BRASS TOKEN", "QUIT");
		Assert.Contains("A Grue devours you. You have been defeated.", fatalTake);
		Assert.DoesNotContain("You take the Brass Token.", fatalTake);
		Assert.DoesNotContain("You leave the dungeon.", fatalTake);
	}

	[Fact]
	public void InterruptedCommands_KeepTheirNarrationAndSkipNormalEffects()
	{
		string move = Play("GO EAST", "GO NORTH", "GO UP", "QUIT");
		Assert.Contains("You rush blindly ahead", move);
		Assert.DoesNotContain("Unknown direction UP.", move);
		Assert.DoesNotContain("You leave the dungeon.", move);

		string inventory = Play("GO EAST", "GO NORTH", "INVENTORY", "QUIT");
		Assert.Contains("You rummage through your belongings", inventory);
		Assert.DoesNotContain("Inventory:", inventory);

		string take = Play("GO EAST", "GO NORTH", "TAKE BRASS TOKEN", "QUIT");
		Assert.Contains("You reach into the blackness.", take);
		Assert.DoesNotContain("You take the Brass Token.", take);
	}

	[Fact]
	public void UnknownVerbInDarkness_IsRejectedAndRetreatStillWorks()
	{
		string output = Play("GO EAST", "GO NORTH", "FLY NORTH", "GO SOUTH", "QUIT");
		Assert.Contains("Unknown command. Use GO <direction>", output);
		Assert.Contains("You move SOUTH to Gallery.", output);
		Assert.DoesNotContain("A Grue devours you.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Lamp_ReactivationInArchive_RequiresLookForRoomRedisplay()
	{
		string noLook = Play("GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "USE LAMP", "USE LAMP", "QUIT");
		string withLook = Play("GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "USE LAMP", "USE LAMP", "LOOK", "QUIT");
		string on = "The Lamp is now on.";
		string archive = "Archive: An archive whose shelves hold dust-covered chronicles.";

		int firstOn = noLook.IndexOf(on, StringComparison.Ordinal);
		int firstArchive = noLook.IndexOf(archive, StringComparison.Ordinal);
		int off = noLook.IndexOf("The Lamp is now off.", StringComparison.Ordinal);
		int darkness = noLook.IndexOf("The room falls dark.", StringComparison.Ordinal);
		int secondOn = noLook.IndexOf(on, firstOn + on.Length, StringComparison.Ordinal);
		Assert.True(firstOn >= 0 && firstArchive > firstOn);
		Assert.True(off > firstArchive && darkness > off && secondOn > darkness);
		Assert.Equal(-1, noLook.IndexOf(archive, firstArchive + archive.Length, StringComparison.Ordinal));
		int withLookFirst = withLook.IndexOf(archive, StringComparison.Ordinal);
		Assert.True(withLook.IndexOf(archive, withLookFirst + archive.Length, StringComparison.Ordinal) > withLook.IndexOf("The room falls dark.", StringComparison.Ordinal));
		Assert.DoesNotContain("A Grue devours you.", withLook);
		Assert.Contains("You leave the dungeon.", withLook);
	}

	[Fact]
	public void DroppedActiveLamp_PreservesLightAndPermitsTakeButNotUncarriedUse()
	{
		string take = Play("GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "DROP LAMP", "LOOK", "TAKE LAMP", "QUIT");
		int drop = take.IndexOf("You drop the Lamp.", StringComparison.Ordinal);
		Assert.True(drop >= 0);
		string afterDrop = take.Substring(drop);
		Assert.Contains("Items: Brass Token, Iron Key, Lamp", afterDrop);
		Assert.Contains("You take the Lamp.", afterDrop);
		Assert.DoesNotContain("The room falls dark.", afterDrop);
		Assert.DoesNotContain("A Grue devours you.", afterDrop);
		Assert.Contains("You leave the dungeon.", take);

		string use = Play("GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "DROP LAMP", "USE LAMP", "QUIT");
		Assert.Contains("You are not carrying LAMP.", use);
		Assert.DoesNotContain("A Grue devours you.", use);
	}

	[Fact]
	public void Use_UncarriedOrAbsentTargetInDarknessIsFatalButMissingArgumentIsNot()
	{
		string uncarried = Play("GO EAST", "GO NORTH", "USE OLD COIN", "QUIT");
		Assert.Contains("A Grue devours you.", uncarried);
		Assert.DoesNotContain("You are not carrying OLD COIN.", uncarried);
		Assert.DoesNotContain("You leave the dungeon.", uncarried);

		string absent = Play("GO EAST", "GO NORTH", "USE MICROPHONE", "QUIT");
		Assert.Contains("A Grue devours you.", absent);
		Assert.DoesNotContain("You are not carrying MICROPHONE.", absent);
		Assert.DoesNotContain("You leave the dungeon.", absent);

		string malformed = Play("GO EAST", "GO NORTH", "USE", "GO SOUTH", "QUIT");
		Assert.Contains("Use USE <object> [ON <target>].", malformed);
		Assert.Contains("You move SOUTH to Gallery.", malformed);
		Assert.DoesNotContain("A Grue devours you.", malformed);
		Assert.Contains("You leave the dungeon.", malformed);
	}

	[Fact]
	public void Lamp_SafeRetreatAfterSwitchOffInArchive()
	{
		string output = Play("GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "USE LAMP", "GO SOUTH", "QUIT");
		int off = output.IndexOf("The Lamp is now off.", StringComparison.Ordinal);
		int darkness = output.IndexOf("The room falls dark.", StringComparison.Ordinal);
		int retreat = output.IndexOf("You move SOUTH to Gallery.", StringComparison.Ordinal);

		Assert.True(off >= 0);
		Assert.True(darkness > off);
		Assert.True(retreat > darkness);
		Assert.DoesNotContain("A Grue devours you.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Lamp_ActiveDropAndRetreatRemainSafe()
	{
		string output = Play("GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "DROP LAMP", "GO SOUTH", "QUIT");
		int drop = output.IndexOf("You drop the Lamp.", StringComparison.Ordinal);
		int retreat = output.IndexOf("You move SOUTH to Gallery.", StringComparison.Ordinal);
		Assert.True(drop >= 0 && retreat > drop);
		Assert.DoesNotContain("The room falls dark.", output);
		Assert.DoesNotContain("A Grue devours you.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Door_UnlockAndRoundTrip_PreserveKeyAndDoorState()
	{
		string output = Play(
			"GO EAST", "GO EAST", "OPEN IRON DOOR", "TAKE LAMP", "USE LAMP",
			"GO NORTH", "TAKE IRON KEY", "GO SOUTH", "OPEN IRON DOOR",
			"INVENTORY", "GO EAST", "GO WEST", "OPEN IRON DOOR", "QUIT");

		int blocked = output.IndexOf("The Iron Door is closed. You cannot pass.", StringComparison.Ordinal);
		int locked = output.IndexOf("The Iron Door is locked. You need its key.", StringComparison.Ordinal);
		int unlocked = output.IndexOf("You unlock and open the Iron Door.", StringComparison.Ordinal);
		int entered = output.IndexOf("You move EAST to Storage.", StringComparison.Ordinal);
		int returned = output.IndexOf("You move WEST to Gallery.", StringComparison.Ordinal);
		int alreadyOpen = output.IndexOf("The Iron Door is already open.", StringComparison.Ordinal);

		Assert.True(blocked >= 0);
		Assert.True(locked > blocked);
		Assert.True(unlocked > locked);
		Assert.True(entered > unlocked);
		Assert.True(returned > entered);
		Assert.True(alreadyOpen > returned);
		Assert.Contains("  - Iron Key: A cold iron key with a square bow.", output);
		Assert.DoesNotContain("A Grue devours you.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Open_GruePrecedesLookupButMalformedOpenIsSafe()
	{
		string fatal = Play("GO EAST", "GO NORTH", "OPEN MICROPHONE", "QUIT");
		Assert.Contains("A Grue devours you.", fatal);
		Assert.DoesNotContain("There is no MICROPHONE to open", fatal);
		Assert.DoesNotContain("You leave the dungeon.", fatal);

		string namedDoor = Play("GO EAST", "GO NORTH", "OPEN IRON DOOR", "QUIT");
		Assert.Contains("A Grue devours you.", namedDoor);
		Assert.DoesNotContain("The Iron Door is locked.", namedDoor);
		Assert.DoesNotContain("There is no IRON DOOR to open", namedDoor);

		string malformed = Play("GO EAST", "GO NORTH", "OPEN", "GO SOUTH", "QUIT");
		Assert.Contains("Use OPEN followed by an object name.", malformed);
		Assert.Contains("You move SOUTH to Gallery.", malformed);
		Assert.DoesNotContain("A Grue devours you.", malformed);
		Assert.Contains("You leave the dungeon.", malformed);
	}

	[Fact]
	public void Lever_PassageAppearsOnlyAfterInteractionAndPersists()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "GO NORTH",
			"INTERACT LEVER", "LOOK", "GO NORTH", "GO SOUTH", "INTERACT LEVER",
			"GO WEST", "INVENTORY", "GO EAST", "LOOK", "QUIT");

		int missing = output.IndexOf("There is no exit NORTH from Storage.", StringComparison.Ordinal);
		int opened = output.IndexOf("You pull the Lever. A new passage opens to the NORTH.", StringComparison.Ordinal);
		int entered = output.IndexOf("You move NORTH to Workshop.", StringComparison.Ordinal);
		int returned = output.IndexOf("You move SOUTH to Storage.", StringComparison.Ordinal);
		int repeated = output.IndexOf("The Lever has already opened the passage.", StringComparison.Ordinal);

		Assert.True(missing >= 0);
		Assert.True(opened > missing);
		Assert.True(entered > opened);
		Assert.True(returned > entered);
		Assert.True(repeated > returned);

		int crossedDoor = output.IndexOf("You move WEST to Gallery.", repeated, StringComparison.Ordinal);
		Assert.True(crossedDoor > repeated);
		int openDoor = output.IndexOf("  EAST door: Iron Door (open)", crossedDoor, StringComparison.Ordinal);
		Assert.True(openDoor > crossedDoor);
		int keyCarried = output.IndexOf(
			"  - Iron Key: A cold iron key with a square bow.", crossedDoor, StringComparison.Ordinal);
		Assert.True(keyCarried > openDoor);
		int reenteredStorage = output.IndexOf("You move EAST to Storage.", keyCarried, StringComparison.Ordinal);
		Assert.True(reenteredStorage > keyCarried);

		Assert.Contains("Mechanism: Lever (inactive)", output);
		Assert.Contains("Mechanism: Lever (activated)", output);
		Assert.Contains("NORTH: Workshop", output);
		Assert.DoesNotContain("A Grue devours you.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Interact_MalformedIsSafeButWellFormedIsFatalInDarkness()
	{
		string fatal = Play("GO EAST", "GO NORTH", "INTERACT LEVER", "QUIT");
		Assert.Contains("A Grue devours you.", fatal);
		Assert.DoesNotContain("You cannot interact with LEVER here.", fatal);
		Assert.DoesNotContain("You pull the Lever.", fatal);
		Assert.DoesNotContain("You leave the dungeon.", fatal);

		string unavailable = Play("GO EAST", "GO NORTH", "INTERACT MICROPHONE", "QUIT");
		Assert.Contains("A Grue devours you.", unavailable);
		Assert.DoesNotContain("You cannot interact with MICROPHONE here.", unavailable);

		string malformed = Play("GO EAST", "GO NORTH", "INTERACT", "GO SOUTH", "QUIT");
		Assert.Contains("Use INTERACT followed by an object name.", malformed);
		Assert.Contains("You move SOUTH to Gallery.", malformed);
		Assert.DoesNotContain("A Grue devours you.", malformed);
		Assert.Contains("You leave the dungeon.", malformed);
	}

	[Fact]
	public void Goblin_TwoGuardedAttemptsWoundThenEndTheSession()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "INTERACT LEVER",
			"GO NORTH", "GO EAST", "GO EAST", "QUIT");

		int entered = output.IndexOf("You move NORTH to Workshop.", StringComparison.Ordinal);
		Assert.True(entered >= 0);
		int first = output.IndexOf("You are Wounded.", entered, StringComparison.Ordinal);
		Assert.True(first > entered);
		int remained = output.IndexOf("You remain in Workshop.", first, StringComparison.Ordinal);
		Assert.True(remained > first);
		int fatal = output.IndexOf("The Goblin attacks again. You have been defeated.",
			remained, StringComparison.Ordinal);
		Assert.True(fatal > remained);
		Assert.DoesNotContain("You remain in Workshop.", output.Substring(fatal));
		Assert.DoesNotContain("You leave the dungeon.", output);
		Assert.DoesNotContain("A Grue devours you.", output);
	}

	[Fact]
	public void Goblin_WoundThenSouthRetreatDoesNotDefeat()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "INTERACT LEVER",
			"GO NORTH", "LOOK", "INVENTORY", "GO EAST", "GO SOUTH", "QUIT");

		Assert.Contains("  Creature: Goblin", output);
		int entered = output.IndexOf("You move NORTH to Workshop.", StringComparison.Ordinal);
		Assert.True(entered >= 0);
		int wounded = output.IndexOf("You are Wounded.", entered, StringComparison.Ordinal);
		Assert.True(wounded > entered);
		int returned = output.IndexOf("You move SOUTH to Storage.", wounded, StringComparison.Ordinal);
		Assert.True(returned > wounded);
		Assert.DoesNotContain("You have been defeated.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Goblin_LookAndInventoryDoNotTriggerAnAttack()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "INTERACT LEVER",
			"GO NORTH", "LOOK", "INVENTORY", "GO SOUTH", "QUIT");

		Assert.Contains("  Creature: Goblin", output);
		Assert.Contains("You move SOUTH to Storage.", output);
		Assert.DoesNotContain("You are Wounded.", output);
		Assert.DoesNotContain("You have been defeated.", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Items_PotionHealsAndWeaponDefeatOpensTheGuardedExit()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "TAKE WEAPON",
			"INTERACT LEVER", "GO NORTH", "GO EAST", "TAKE POTION",
			"USE POTION", "USE WEAPON ON GOBLIN", "GO EAST", "INVENTORY", "QUIT");

		int wounded = output.IndexOf("You are Wounded.", StringComparison.Ordinal);
		int healed = output.IndexOf("You drink the Potion and recover. You are Healthy.", StringComparison.Ordinal);
		int defeated = output.IndexOf("The Goblin is defeated.", StringComparison.Ordinal);
		int entered = output.IndexOf("You move EAST to Inner Hall.", StringComparison.Ordinal);
		Assert.True(wounded >= 0);
		Assert.True(healed > wounded);
		Assert.True(defeated > healed);
		Assert.True(entered > defeated);
		Assert.DoesNotContain("A Grue devours you.", output);
		Assert.DoesNotContain("You have been defeated.", output);
		Assert.DoesNotContain("  - Potion:", output.Substring(entered));
		Assert.Contains("  - Weapon:", output.Substring(entered));
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Items_HealthyPotionAndUnavailableNamedTargetHaveNoEffect()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "TAKE WEAPON",
			"USE WEAPON ON GOBLIN", "INTERACT LEVER", "GO NORTH", "TAKE POTION",
			"USE POTION", "INVENTORY", "QUIT");

		Assert.Contains("There is no matching Goblin here. Nothing happens.", output);
		Assert.Contains("You are already Healthy. The Potion is not needed.", output);
		Assert.Contains("  - Potion:", output);
		Assert.DoesNotContain("You are Wounded.", output);
		Assert.DoesNotContain("You have been defeated.", output);
	}

	[Fact]
	public void Items_TargetedUseSyntaxAndDarknessPrecedence()
	{
		UseCommand command = new UseCommand();
		Assert.True(command.HasValidArguments(new[] { "USE", "IRON", "SWORD", "on", "CAVE", "GOBLIN" }, out _));
		Assert.True(UseCommand.TryParseArguments("IRON SWORD on CAVE GOBLIN", out string item, out string? target));
		Assert.Equal("IRON SWORD", item);
		Assert.Equal("CAVE GOBLIN", target);
		Assert.False(command.HasValidArguments(new[] { "USE", "WEAPON", "ON" }, out _));
		Assert.False(command.HasValidArguments(new[] { "USE", "ON", "GOBLIN" }, out _));
		Assert.False(command.HasValidArguments(new[] { "USE", "WEAPON", "ON", "GOBLIN", "ON", "OTHER" }, out _));
		string malformed = Play("GO EAST", "GO NORTH", "USE WEAPON ON", "QUIT");
		Assert.DoesNotContain("A Grue devours you.", malformed);
		string unsafeUse = Play("GO EAST", "GO NORTH", "USE WEAPON ON GOBLIN", "QUIT");
		Assert.Contains("A Grue devours you.", unsafeUse);
		string targetedLamp = Play("GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "USE LAMP", "USE LAMP ON GOBLIN", "QUIT");
		Assert.Contains("A Grue devours you.", targetedLamp);
	}

	[Fact]
	public void Items_UnlitUnsafeUseIsInterruptedBeforeItsNormalEffect()
	{
		string output = Play("GO EAST", "GO NORTH", "USE POTION", "QUIT");

		Assert.Contains("A Grue devours you. You have been defeated.", output);
		Assert.DoesNotContain("You are not carrying POTION.", output);
		Assert.DoesNotContain("You drink the Potion", output);
		Assert.DoesNotContain("You leave the dungeon.", output);
	}

	[Fact]
	public void Treasure_LockedThenReleasedAndTakenEndsGameInVictory()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "TAKE WEAPON",
			"INTERACT LEVER", "GO NORTH", "GO EAST", "TAKE POTION",
			"USE POTION", "USE WEAPON ON GOBLIN", "GO EAST", "OPEN TREASURE CHEST",
			"TAKE TREASURE", "TAKE CHEST KEY", "OPEN TREASURE CHEST",
			"LOOK", "TAKE TREASURE", "QUIT");

		int locked = output.IndexOf("The Treasure Chest is locked. You need its key.", StringComparison.Ordinal);
		int earlyTake = output.IndexOf("There is no TREASURE in Inner Hall.", StringComparison.Ordinal);
		int released = output.IndexOf("The Treasure is now in Inner Hall.", StringComparison.Ordinal);
		Assert.True(released >= 0);
		int listed = output.IndexOf("  Items: Treasure", released, StringComparison.Ordinal);
		int taken = output.IndexOf("You take the Treasure.", released, StringComparison.Ordinal);
		int victory = output.IndexOf("You recovered the Treasure. Victory!", StringComparison.Ordinal);

		Assert.True(locked >= 0);
		Assert.True(earlyTake > locked);
		Assert.True(released > earlyTake);
		Assert.True(listed > released);
		Assert.True(taken > listed);
		Assert.True(victory > taken);
		Assert.Equal(victory, output.LastIndexOf("You recovered the Treasure. Victory!", StringComparison.Ordinal));
		Assert.DoesNotContain("You leave the dungeon.", output);
		Assert.DoesNotContain("A Grue devours you.", output);
	}

	[Fact]
	public void Treasure_OpeningWithoutTakeDoesNotWin()
	{
		string output = Play(
			"GO EAST", "TAKE LAMP", "USE LAMP", "GO NORTH", "TAKE IRON KEY",
			"GO SOUTH", "OPEN IRON DOOR", "GO EAST", "TAKE WEAPON",
			"INTERACT LEVER", "GO NORTH", "USE WEAPON ON GOBLIN", "GO EAST",
			"TAKE CHEST KEY", "OPEN TREASURE CHEST", "LOOK", "QUIT");

		Assert.Contains("The Treasure is now in Inner Hall.", output);
		Assert.Contains("  Items: Treasure", output);
		Assert.DoesNotContain("You recovered the Treasure. Victory!", output);
		Assert.Contains("You leave the dungeon.", output);
	}

	[Fact]
	public void Open_UnsafeWellFormedAttemptInDarknessIsInterrupted()
	{
		string fatal = Play("GO EAST", "GO NORTH", "OPEN TREASURE CHEST", "QUIT");
		Assert.Contains("A Grue devours you.", fatal);
		Assert.DoesNotContain("There is no TREASURE CHEST to open", fatal);
		Assert.DoesNotContain("You leave the dungeon.", fatal);

		string malformed = Play("GO EAST", "GO NORTH", "OPEN", "GO SOUTH", "QUIT");
		Assert.Contains("Use OPEN followed by an object name.", malformed);
		Assert.Contains("You move SOUTH to Gallery.", malformed);
		Assert.DoesNotContain("A Grue devours you.", malformed);
		Assert.Contains("You leave the dungeon.", malformed);
	}
}
