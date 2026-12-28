using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - adding armor and armor mods in both forms: what is refused, and what stays behind
	[Collection(AppHost.Collection)]
	public class ArmorAdditionTests
	{
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string AddArmor = "cmdAddArmor_Click";
		private const string AddMod = "tsAddArmorMod_Click";

		// - the case ends with what it changes: a bought item, or what a refused one leaves
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"career | armor",
				"Red Samurai Armor, mod Biomonitor, mod Mobility Upgrade, bonus ArmorMod Skill Running, "
				+ "bonus ArmorMod ArmorEncumbrancePenalty, bonus ArmorEncumbrance Attribute AGI -3, bonus "
				+ "ArmorEncumbrance Attribute REA -3, bonus ArmorEncumbrance Attribute AGI -2, bonus "
				+ "ArmorEncumbrance Attribute REA -2, Nuyen 985000, entries 1; dirty"
			},
			{ "career | armor, dialog cancelled", "; clean" },
			{
				"career | armor, no Nuyen",
				"; clean; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] -> OK"
			},
			{
				"career | helmet with gear, no Nuyen",
				"; clean; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] -> OK"
			},
			{
				"career | mod",
				"mod Strength Upgrade, bonus ArmorMod Attribute STR 1, Nuyen 998500, entries 1; dirty"
			},
			{
				"career | mod, armor not in the data",
				"mod Strength Upgrade, bonus ArmorMod Attribute STR 1, Nuyen 998500, entries 1; dirty"
			},
			{
				"career | mod, choice cancelled",
				"; clean; 'Select a Value' [Cancel] [Enter a value for Feywear (Inspired).] [OK] -> "
				+ "WM_CLOSE"
			},
			{
				"career | mod, choice cancelled, add more",
				"; clean; 'Select a Value' [Cancel] [Enter a value for Feywear (Inspired).] [OK] -> "
				+ "WM_CLOSE"
			},
			{ "career | mod, dialog cancelled", "; clean" },
			{
				"career | mod, fills the armor",
				"mod Strength Upgrade, bonus ArmorMod Attribute STR 1, Nuyen 998500, entries 1; dirty"
			},
			{
				"career | mod, lighter armor",
				"mod Mobility Upgrade, bonus ArmorMod Skill Running, bonus ArmorMod "
				+ "ArmorEncumbrancePenalty, bonus ArmorEncumbrance Attribute AGI -4, bonus "
				+ "ArmorEncumbrance Attribute REA -4, bonus ArmorEncumbrance Attribute AGI -2, bonus "
				+ "ArmorEncumbrance Attribute REA -2, Nuyen 997500, entries 1, lost bonus ArmorEncumbrance "
				+ "Attribute AGI -5, lost bonus ArmorEncumbrance Attribute REA -5, lost bonus "
				+ "ArmorEncumbrance Attribute AGI -3, lost bonus ArmorEncumbrance Attribute REA -3; dirty"
			},
			{
				"career | mod, no Nuyen",
				"; clean; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] -> OK"
			},
			{
				"career | mod, no room",
				"; clean; 'Capacity Reached' [OK] [This item has reached its Capacity limit.] -> OK"
			},
			{
				"career | weapon mod",
				"mod Integrated Weapon: Light Pistol, weapon Light Pistol, Nuyen 998500, entries 1; dirty"
			},
			{
				"career | weapon mod, no room",
				"; clean; 'Capacity Reached' [OK] [This item has reached its Capacity limit.] -> OK"
			},
			{
				"creation | armor",
				"Red Samurai Armor, mod Biomonitor, mod Mobility Upgrade, bonus ArmorMod Skill Running, "
				+ "bonus ArmorMod ArmorEncumbrancePenalty, bonus ArmorEncumbrance Attribute AGI -3, bonus "
				+ "ArmorEncumbrance Attribute REA -3, bonus ArmorEncumbrance Attribute AGI -2, bonus "
				+ "ArmorEncumbrance Attribute REA -2; dirty"
			},
			{ "creation | armor, dialog cancelled", "; clean" },
			{
				"creation | armor, no Nuyen",
				"Red Samurai Armor, mod Biomonitor, mod Mobility Upgrade, bonus ArmorMod Skill Running, "
				+ "bonus ArmorMod ArmorEncumbrancePenalty, bonus ArmorEncumbrance Attribute AGI -3, bonus "
				+ "ArmorEncumbrance Attribute REA -3, bonus ArmorEncumbrance Attribute AGI -2, bonus "
				+ "ArmorEncumbrance Attribute REA -2; dirty"
			},
			{
				"creation | helmet with gear, no Nuyen",
				"Military Helmet (Rating 4), gear Camera, gear Flare Compensation, gear Image Link, gear "
				+ "Smartlink, gear Custom Commlink, gear Firewall 4, gear Response 4, gear Signal 4, gear "
				+ "System 4, gear Encrypt, bonus Gear Smartlink, bonus ArmorEncumbrance Attribute AGI -1, "
				+ "bonus ArmorEncumbrance Attribute REA -1; dirty"
			},
			{ "creation | mod", "mod Strength Upgrade, bonus ArmorMod Attribute STR 1; dirty" },
			{
				"creation | mod, armor not in the data",
				"mod Strength Upgrade, bonus ArmorMod Attribute STR 1; dirty"
			},
			{
				"creation | mod, choice cancelled",
				"; clean; 'Select a Value' [Cancel] [Enter a value for Feywear (Inspired).] [OK] -> "
				+ "WM_CLOSE"
			},
			{
				"creation | mod, choice cancelled, add more",
				"; clean; 'Select a Value' [Cancel] [Enter a value for Feywear (Inspired).] [OK] -> "
				+ "WM_CLOSE"
			},
			{ "creation | mod, dialog cancelled", "; clean" },
			{
				"creation | mod, fills the armor",
				"mod Strength Upgrade, bonus ArmorMod Attribute STR 1; dirty"
			},
			{
				"creation | mod, lighter armor",
				"mod Mobility Upgrade, bonus ArmorMod Skill Running, bonus ArmorMod "
				+ "ArmorEncumbrancePenalty, bonus ArmorEncumbrance Attribute AGI -4, bonus "
				+ "ArmorEncumbrance Attribute REA -4, bonus ArmorEncumbrance Attribute AGI -2, bonus "
				+ "ArmorEncumbrance Attribute REA -2, lost bonus ArmorEncumbrance Attribute AGI -5, lost "
				+ "bonus ArmorEncumbrance Attribute REA -5, lost bonus ArmorEncumbrance Attribute AGI -3, "
				+ "lost bonus ArmorEncumbrance Attribute REA -3; dirty"
			},
			{ "creation | mod, no Nuyen", "mod Strength Upgrade, bonus ArmorMod Attribute STR 1; dirty" },
			{
				"creation | mod, no room",
				"mod Mobility Upgrade, bonus ArmorMod Skill Running, bonus ArmorMod "
				+ "ArmorEncumbrancePenalty, bonus ArmorEncumbrance Attribute AGI -4, bonus "
				+ "ArmorEncumbrance Attribute REA -4, bonus ArmorEncumbrance Attribute AGI -2, bonus "
				+ "ArmorEncumbrance Attribute REA -2, lost bonus ArmorEncumbrance Attribute AGI -5, lost "
				+ "bonus ArmorEncumbrance Attribute REA -5, lost bonus ArmorEncumbrance Attribute AGI -3, "
				+ "lost bonus ArmorEncumbrance Attribute REA -3; dirty"
			},
			{ "creation | weapon mod", "mod Integrated Weapon: Light Pistol, weapon Light Pistol; dirty" },
			{
				"creation | weapon mod, no room",
				"mod Integrated Weapon: Light Pistol, weapon Light Pistol; dirty"
			},
		};

		private sealed class Case
		{
			internal string Handler = AddMod;
			internal string Category;
			internal string Item;
			internal int Nuyen;
			internal bool Full;
			internal bool UnknownArmor;
			internal bool CancelsChoice;
			// One per dialog: a further one is left open and reported.
			internal string[] Buttons = { "cmdOK_Click" };
		}

		// A dialog that comes back would add the item, not ask forever.
		private static readonly string[] CancelThenAccept = { "cmdCancel_Click", "cmdOK_Click" };

		private static readonly Dictionary<string, Case> Cases = new Dictionary<string, Case>
		{
			{ "armor", new Case { Handler = AddArmor, Category = "Military Grade Armor", Item = "Red Samurai Armor", Nuyen = 1000000 } },
			{ "armor, no Nuyen", new Case { Handler = AddArmor, Category = "Military Grade Armor", Item = "Red Samurai Armor" } },
			{ "helmet with gear, no Nuyen", new Case { Handler = AddArmor, Category = "Helmets and Shields",
				Item = "Military Helmet (Rating 4)" } },
			{ "mod", new Case { Item = "Strength Upgrade", Nuyen = 1000000 } },
			{ "mod, no Nuyen", new Case { Item = "Strength Upgrade" } },
			{ "mod, lighter armor", new Case { Item = "Mobility Upgrade", Nuyen = 1000000 } },
			{ "mod, no room", new Case { Item = "Mobility Upgrade", Nuyen = 1000000, Full = true } },
			{ "mod, fills the armor", new Case { Item = "Strength Upgrade", Nuyen = 1000000, Full = true } },
			{ "mod, armor not in the data", new Case { Item = "Strength Upgrade", Nuyen = 1000000, UnknownArmor = true } },
			{ "weapon mod", new Case { Item = "Integrated Weapon: Light Pistol", Nuyen = 1000000 } },
			{ "weapon mod, no room", new Case { Item = "Integrated Weapon: Light Pistol", Nuyen = 1000000, Full = true } },
			{ "mod, choice cancelled", new Case { Item = "Feywear (Inspired)", Nuyen = 1000000, CancelsChoice = true } },
			{ "mod, choice cancelled, add more", new Case { Item = "Feywear (Inspired)", Nuyen = 1000000, CancelsChoice = true,
				Buttons = new[] { "cmdOKAdd_Click" } } },
			{ "armor, dialog cancelled", new Case { Handler = AddArmor, Category = "Military Grade Armor", Item = "Red Samurai Armor",
				Nuyen = 1000000, Buttons = CancelThenAccept } },
			{ "mod, dialog cancelled", new Case { Item = "Strength Upgrade", Nuyen = 1000000, Buttons = CancelThenAccept } },
		};

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAdditionInAForm(string fixture)
		{
			string mode = fixture == Creation ? "creation" : "career";
			Dictionary<string, string> actual = Cases.ToDictionary(pair => mode + " | " + pair.Key,
				pair => Add(fixture, pair.Value));

			PinnedLines.AssertEqual("additions", Pinned.Where(pair => pair.Key.StartsWith(mode))
				.ToDictionary(pair => pair.Key, pair => pair.Value), actual);
		}

		[Theory]
		[InlineData("Victory: Globetrotter Camouflage Vest", "Test Category,Victory: Globetrotter Camouflage Vest,Victory Liners")]
		[InlineData("Armor Jacket", "Test Category,Armor Jacket")]
		[InlineData("Removed Custom Armor", "Test Category,Removed Custom Armor")]
		public void ModCategoriesOfAnArmor(string name, string expected)
		{
			Armor armor = new Armor(new Character()) { Name = name, Category = "Test Category" };

			Assert.Equal(expected, armor.AllowedModCategories);
		}

		private static string Add(string fixture, Case addition)
		{
			string added = null;
			bool setUp = false;
			int asked = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				// Selecting an item refreshes the form only on an open tab.
				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treArmor"));
				if (addition.Handler == AddMod)
				{
					FormHost.Click(form, AddArmor);
					if (addition.Full)
						character.Armor.Last().ArmorCapacity = "1";
					if (addition.UnknownArmor)
						character.Armor.Last().Name = "Removed Custom Armor";
				}
				setUp = true;
				character.Nuyen = addition.Nuyen;
				string[] before = Contents(character);
				FormHost.SetClean(form);

				FormHost.Click(form, addition.Handler);

				string[] after = Contents(character);
				added = string.Join(", ", after.Except(before)
						.Concat(before.Except(after).Where(line => line.StartsWith("bonus ")).Select(line => "lost " + line)))
					+ (FormHost.IsDirty(form) ? "; dirty" : "; clean");
			}, dialog => !setUp && EquipmentForm.PickArmor(dialog, "Military Grade Armor", "Light Military Armor", true)
				|| setUp && asked < addition.Buttons.Length
					&& (EquipmentForm.PickArmor(dialog, addition.Category, addition.Item, false, addition.Buttons[asked])
						|| EquipmentForm.PickArmorMod(dialog, addition.Item, false, addition.Buttons[asked]))
					&& ++asked > 0
				|| !addition.CancelsChoice && KarmaUndoTests.EnterText(dialog),
			character =>
			{
				character.Options.EnforceCapacity = true;
				character.Options.ArmorSuitCapacity = true;
			});
			string told = string.Join(", ", result.DialogTexts.Where(text => !text.EndsWith("-> answered")));
			return told == "" ? added : added + "; " + told;
		}

		// Numbered: a second item or bonus of the same name must show as well.
		private static string[] Contents(Character character)
		{
			return character.Armor.Select(armor => armor.Name)
				.Concat(character.Armor.SelectMany(armor => armor.ArmorMods).Select(mod => "mod " + mod.Name))
				.Concat(character.Armor.SelectMany(armor => armor.Gear).Select(gear => "gear " + gear.Name))
				.Concat(character.Weapons.Select(weapon => "weapon " + weapon.Name))
				.Concat(character.Improvements.Select(improvement => "bonus " + improvement.ImproveSource + " " + improvement.ImproveType + " " + improvement.ImprovedName
						+ (improvement.Augmented == 0 ? "" : " " + improvement.Augmented)))
				.Concat(new[] { "Nuyen " + character.Nuyen, "entries " + character.ExpenseEntries.Count })
				.GroupBy(line => line.Trim())
				.SelectMany(group => group.Select((line, i) => i == 0 ? group.Key : group.Key + " (" + (i + 1) + ")"))
				.ToArray();
		}
	}
}
