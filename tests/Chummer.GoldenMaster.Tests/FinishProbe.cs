using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - names the files its tests write and removes them before and after each
	// - before as well: a killed run leaves them behind
	public abstract class FinishTestBase : IDisposable
	{
		protected static readonly string BackupFolder = Path.Combine(AppHost.AppDirectory, "saves", "backup");
		private readonly string[] files;

		protected FinishTestBase(params string[] files)
		{
			this.files = files;
			Dispose();
		}

		public void Dispose()
		{
			// File.Delete throws when the folder is missing.
			foreach (string file in files.Where(File.Exists))
				File.Delete(file);
		}

		protected static string BackupOf(string name)
		{
			return Path.Combine(BackupFolder, name + " (Create Mode).chum");
		}
	}

	// Finishes a character in the creation form and tells what the user sees.
	internal static class FinishProbe
	{
		private const string Fixture = @"examples\Combat Mage.chum";

		// What finishing did to the character.
		internal sealed class Outcome
		{
			public bool Finished;

			// Dice, multiplier and bonus of the starting Nuyen, empty if they were never rolled.
			public string Roll = "";
			public string[] Dialogs;
		}

		// - one open form for all cases, it takes most of the time
		// - every character lacks a tradition: each case shows exactly one message
		internal static void AssertComplaints(
			string expected, IDictionary<string, Action<Character>> cases, Action<Character> loaded = null)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				foreach (Action<Character> arrange in cases.Values)
				{
					Strip(character);
					arrange(character);
					Assert.False(Validate(form));
				}
			}, dialog => false, loaded);

			string[] messages = result.DialogTexts.Select(Complaint).ToArray();
			Assert.Equal(cases.Count, messages.Length);
			string oneTooMany = LanguageManager.Instance.GetString("Message_InvalidAvail")
				.Replace("{0}", "1").Replace("{1}", "12") + " > ";
			AssertSame(expected, string.Join("\n", cases.Keys.Zip(messages, (name, message) =>
				(name + ": " + message.Replace(oneTooMany, "above 12: ")).Trim())));
		}

		// Assert.Equal cuts a long text off.
		internal static void AssertSame(string expected, string seen)
		{
			Assert.True(expected.Replace("\r", "").Trim('\n') == seen, "Seen:\n" + seen);
		}

		internal static bool Validate(Form form)
		{
			return ((frmCreate)form).ValidateCharacter();
		}

		// - finish runs on the open form, e.g. a click on Save
		// - buttons answers the message boxes
		internal static Outcome Finish(Action<Character> arrange, Action<Form> finish = null, int[] buttons = null,
			Action<Form, Character> after = null)
		{
			Outcome outcome = new Outcome();
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Strip(character);
				character.MagicTradition = "Hermetic";
				arrange(character);
				if (finish == null)
					outcome.Finished = Validate(form);
				else
					finish(form);
				if (after != null)
					after(form, character);
			}, dialog =>
			{
				frmLifestyleNuyen roll = dialog as frmLifestyleNuyen;
				if (roll != null)
					outcome.Roll = roll.Dice + "D6 + " + roll.Extra + " x " + roll.Multiplier;
				return false;
			}, buttons: buttons);
			outcome.Dialogs = result.DialogTexts;
			return outcome;
		}

		// Nothing that breaks a rule except the missing tradition, and nothing that costs Nuyen.
		private static void Strip(Character character)
		{
			character.Gear.Clear();
			character.Cyberware.Clear();
			character.Armor.Clear();
			character.Weapons.Clear();
			character.Vehicles.Clear();
			character.Lifestyles.Clear();
			character.Contacts.Clear();
			character.Qualities.Clear();
			character.Improvements.Clear();
			character.NuyenBP = 0;
			character.BuildMethod = CharacterBuildMethod.BP;
			character.MaximumAvailability = 12;
			character.IgnoreRules = false;
			character.MagicTradition = "";
			character.Options.EnforceCapacity = false;
			character.Options.CreateBackupOnCareer = false;
			SetRemainingPoints(character, 0);
		}

		internal static Cyberware AddEssenceCost(Character character, string essence, string avail = "0")
		{
			Cyberware ware = (Cyberware)Put(character, "Cyberware", avail);
			ware.Grade = GlobalOptions.CyberwareGrades.GetGrade("Standard");
			ware.ESS = essence;
			SetRemainingPoints(character, 0);
			return ware;
		}

		internal static void SetTechnomancer(Character character, string stream)
		{
			character.RESEnabled = true;
			character.TechnomancerStream = stream;
			SetRemainingPoints(character, 0);
		}

		internal static void SetRemainingPoints(Character character, int remaining)
		{
			int missing = remaining - new BuildPointCalculator(character).Calculate().Remaining;
			if (character.BuildMethod == CharacterBuildMethod.BP)
				character.BuildPoints += missing;
			else
				character.BuildKarma += missing;
		}

		// - a path such as "Vehicle/VehicleMod/Weapon" names where the item sits
		// - its holders have availability 0 and are called Holder1, Holder2 ...
		internal static object Put(
			Character character, string path, string avail, string name = "Item", bool included = false)
		{
			string[] kinds = path.Split('/');
			object parent = null;
			for (int i = 0; i < kinds.Length; i++)
			{
				bool last = i == kinds.Length - 1;
				parent = Add(character, parent, kinds[i],
					last ? name : "Holder" + (i + 1), last ? avail : "0", last && included);
			}
			return parent;
		}

		internal static object Add(Character character, object parent, string kind,
			string name = "Part", string avail = "0", bool included = false)
		{
			object item = New(character, parent, kind, name, avail, included);
			ListOf(character, parent, kind).Add(item);
			return item;
		}

		private static object New(
			Character character, object parent, string kind, string name, string avail, bool included)
		{
			switch (kind)
			{
				case "Gear":
					return new Gear(character) { Name = name, Avail = avail, Cost = "0", Capacity = "0", Quantity = 1 };
				case "Cyberware":
					return new Cyberware(character)
						{ Name = name, Avail = avail, Cost = "0", Capacity = "0", ESS = "0" };
				case "Armor":
					return new Armor(character) { Name = name, Avail = avail };
				case "ArmorMod":
					return new ArmorMod(character) { Name = name, Avail = avail, Cost = "0", IncludedInArmor = included };
				case "Weapon":
				case "Underbarrel":
					return new Weapon(character) { Name = name, Avail = avail, IncludedInWeapon = included };
				case "WeaponMod":
					return new WeaponMod(character)
						{ Name = name, Avail = avail, Cost = "0", IncludedInWeapon = included, Parent = (Weapon)parent };
				case "Accessory":
					return new WeaponAccessory(character)
						{ Name = name, Avail = avail, Cost = "0", IncludedInWeapon = included, Parent = (Weapon)parent };
				case "Vehicle":
					return new Vehicle(character) { Name = name, Avail = avail, Cost = "0", Accel = "0/0" };
				case "VehicleMod":
					return new VehicleMod(character) { Name = name, Avail = avail, Cost = "0", IncludedInVehicle = included };
				default:
					throw new ArgumentException(kind);
			}
		}

		// The list is a property of the holder, or of the character at the start of a path.
		private static IList ListOf(Character character, object parent, string kind)
		{
			object holder = parent ?? character;
			string property = parent == null ? kind
				: parent.GetType() == typeof(Gear) || parent is Cyberware && kind == "Cyberware" ? "Children"
				: kind == "Underbarrel" ? "UnderbarrelWeapons"
				: kind == "Accessory" ? "WeaponAccessories"
				: kind == "VehicleMod" ? "Mods" : kind;
			Type type = holder.GetType();
			return (IList)(type.GetProperty(property) ?? type.GetProperty(property + "s")).GetValue(holder);
		}

		// FormHost records a line break as a space.
		private static string Complaint(string dialog)
		{
			string start = "[" + LanguageManager.Instance.GetString("Message_InvalidBeginning");
			int from = dialog.IndexOf(start, StringComparison.Ordinal);
			Assert.True(from >= 0, dialog);
			string noTradition = LanguageManager.Instance.GetString("Message_InvalidNoTradition");
			Assert.Contains(noTradition, dialog);
			string text = dialog.Substring(from + start.Length);
			return text.Substring(0, text.LastIndexOf("] ->", StringComparison.Ordinal))
				.Replace(" \t\t", " > ").Replace(" \t", "; ").Replace("; " + noTradition, "").TrimStart(';', ' ');
		}
	}
}
