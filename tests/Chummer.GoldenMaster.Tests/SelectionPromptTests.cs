using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What a bonus asks the user for, and what it makes of the answer.
	[Collection(AppHost.Collection)]
	public class SelectionPromptTests
	{
		private const string Cancelled = "(cancelled)";

		// The tab comes before every prompt but the text: a cancelled prompt has to take it back.
		private const string Tab = "<enabletab><name>initiation</name></enabletab>";

		private sealed class Prompt
		{
			internal Prompt(string bonus, string control, string answer, string forced)
			{
				Bonus = bonus;
				Control = control;
				Answer = answer;
				Forced = forced;
			}

			internal string Bonus { get; }

			internal string Control { get; }

			internal string Answer { get; }

			internal string Forced { get; }
		}

		private static readonly IReadOnlyDictionary<string, Prompt> Prompts =
			new Dictionary<string, Prompt>(StringComparer.Ordinal)
			{
				{ "text", new Prompt("<selecttext />", "txtValue", "Pollen", "Dust") },
				{ "attribute", new Prompt("<selectattribute><excludeattribute>EDG</excludeattribute>"
					+ "<excludeattribute>RES</excludeattribute><min>1</min><val>Rating</val><max>3</max><aug>4</aug>"
					+ "</selectattribute>", "cboAttribute", "MAG", "LOG") },
				{ "attribute, limited", new Prompt("<selectattribute><attribute>STR</attribute><attribute>WIL</attribute>"
					+ "<val>1</val><affectbase /></selectattribute>", "cboAttribute", "WIL", "STR") },
				{ "swap", new Prompt("<swapskillattribute />", "cboAttribute", "REA", "STR") },
				{ "swap, limited", new Prompt("<swapskillattribute><attribute>LOG</attribute><attribute>BOD</attribute>"
					+ "</swapskillattribute>", "cboAttribute", "BOD", "LOG") },
				{ "restricted", new Prompt("<selectrestricted />", "cboAmmo", "Mine Detector", "Voice Mask") },
				{ "restricted, typed", new Prompt("<selectrestricted />", "cboAmmo", "Tank", "Bazooka") },
				{ "sprite", new Prompt("<selectsprite />", "cboAmmo", "Data Sprite", "Fault Sprite") },
				{ "weapon", new Prompt("<selectweapon />", "cboAmmo", "Ares Predator IV", "Knife") },
				{ "weapon, unknown", new Prompt("<selectweapon />", "cboAmmo", "Knife", "Bazooka") },
			};

		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "attribute | answered", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [BOD, AGI, REA, STR, CHA, INT, LOG, WIL, MAG] -> 'MAG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'MAG' once from 'pin (MAG)' 0/1/1/3/2/4" },
				{ "attribute | answered, not in the name", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [BOD, AGI, REA, STR, CHA, INT, LOG, WIL, MAG] -> 'MAG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'MAG' once from 'pin' 0/1/1/3/2/4" },
				{ "attribute | cancelled", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [BOD, AGI, REA, STR, CHA, INT, LOG, WIL, MAG] -> (cancelled), no tab" },
				{ "attribute | forced", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG] -> 'LOG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'LOG' once from 'pin (LOG)' 0/1/1/3/2/4" },
				{ "attribute | in a vehicle", "nothing asked -> ''" },
				{ "attribute | limited", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG] -> 'LOG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'LOG' once from 'pin (LOG)' 0/1/1/3/2/4" },
				{ "attribute, limited | answered", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [STR, WIL] -> 'WIL'; tab from 'pin' 0/0/0/0/0/0; Attribute 'WILBase' once from 'pin (WIL)' 0/1/0/0/1/0" },
				{ "attribute, limited | answered, not in the name", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [STR, WIL] -> 'WIL'; tab from 'pin' 0/0/0/0/0/0; Attribute 'WILBase' once from 'pin' 0/1/0/0/1/0" },
				{ "attribute, limited | cancelled", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [STR, WIL] -> (cancelled), no tab" },
				{ "attribute, limited | forced", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [STR] -> 'STR'; tab from 'pin' 0/0/0/0/0/0; Attribute 'STRBase' once from 'pin (STR)' 0/1/0/0/1/0" },
				{ "attribute, limited | in a vehicle", "nothing asked -> ''" },
				{ "attribute, limited | limited", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [STR] -> 'STR'; tab from 'pin' 0/0/0/0/0/0; Attribute 'STRBase' once from 'pin (STR)' 0/1/0/0/1/0" },
				{ "restricted | answered", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> 'Mine Detector'; tab from 'pin' 0/0/0/0/0/0; Restricted 'Mine Detector' once from 'pin (Mine Detector)' 0/1/0/0/0/0" },
				{ "restricted | answered, not in the name", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> 'Mine Detector'; tab from 'pin' 0/0/0/0/0/0; Restricted 'Mine Detector' once from 'pin' 0/1/0/0/0/0" },
				{ "restricted | cancelled", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> (cancelled), no tab" },
				{ "restricted | forced", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> 'Voice Mask'; tab from 'pin' 0/0/0/0/0/0; Restricted 'Voice Mask' once from 'pin (Voice Mask)' 0/1/0/0/0/0" },
				{ "restricted | in a vehicle", "nothing asked -> ''" },
				{ "restricted | limited", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> (cancelled), no tab" },
				{ "restricted, typed | answered", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> 'Tank'; tab from 'pin' 0/0/0/0/0/0; Restricted 'Tank' once from 'pin (Tank)' 0/1/0/0/0/0" },
				{ "restricted, typed | answered, not in the name", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> 'Tank'; tab from 'pin' 0/0/0/0/0/0; Restricted 'Tank' once from 'pin' 0/1/0/0/0/0" },
				{ "restricted, typed | cancelled", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> (cancelled), no tab" },
				{ "restricted, typed | forced", "frmSelectItem 'Select an Item' [Bazooka] -> 'Bazooka'; tab from 'pin' 0/0/0/0/0/0; Restricted 'Bazooka' once from 'pin (Bazooka)' 0/1/0/0/0/0" },
				{ "restricted, typed | in a vehicle", "nothing asked -> ''" },
				{ "restricted, typed | limited", "frmSelectItem 'Select an Item' [Ares Predator IV, Voice Mask, Mine Detector] -> (cancelled), no tab" },
				{ "sprite | answered", "frmSelectItem 'Select an Item' [15 from Blight Sprite] -> 'Data Sprite'; tab from 'pin' 0/0/0/0/0/0; AddSprite 'Data Sprite' from 'pin' 0/1/0/0/0/0" },
				{ "sprite | answered, not in the name", "frmSelectItem 'Select an Item' [15 from Blight Sprite] -> 'Data Sprite'; tab from 'pin' 0/0/0/0/0/0; AddSprite 'Data Sprite' from 'pin' 0/1/0/0/0/0" },
				{ "sprite | cancelled", "frmSelectItem 'Select an Item' [15 from Blight Sprite] -> (cancelled), no tab" },
				{ "sprite | forced", "frmSelectItem 'Select an Item' [15 from Blight Sprite] -> (cancelled), no tab" },
				{ "sprite | in a vehicle", "nothing asked -> ''" },
				{ "sprite | limited", "frmSelectItem 'Select an Item' [15 from Blight Sprite] -> (cancelled), no tab" },
				{ "swap | answered", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [BOD, AGI, REA, STR] -> 'REA'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'REA' once from 'pin (REA)' 0/1/0/0/0/0" },
				{ "swap | answered, not in the name", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [BOD, AGI, REA, STR] -> 'REA'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'REA' once from 'pin' 0/1/0/0/0/0" },
				{ "swap | cancelled", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [BOD, AGI, REA, STR] -> (cancelled), no tab" },
				{ "swap | forced", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [STR] -> 'STR'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'STR' once from 'pin (STR)' 0/1/0/0/0/0" },
				{ "swap | in a vehicle", "nothing asked -> ''" },
				{ "swap | limited", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [STR] -> 'STR'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'STR' once from 'pin (STR)' 0/1/0/0/0/0" },
				{ "swap, limited | answered", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG, BOD] -> 'BOD'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'BOD' once from 'pin (BOD)' 0/1/0/0/0/0" },
				{ "swap, limited | answered, not in the name", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG, BOD] -> 'BOD'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'BOD' once from 'pin' 0/1/0/0/0/0" },
				{ "swap, limited | cancelled", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG, BOD] -> (cancelled), no tab" },
				{ "swap, limited | forced", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG] -> 'LOG'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'LOG' once from 'pin (LOG)' 0/1/0/0/0/0" },
				{ "swap, limited | in a vehicle", "nothing asked -> ''" },
				{ "swap, limited | limited", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG] -> 'LOG'; tab from 'pin' 0/0/0/0/0/0; SwapSkillAttribute 'LOG' once from 'pin (LOG)' 0/1/0/0/0/0" },
				{ "text | answered", "frmSelectText 'Enter a value for Friendly.' [] -> 'Pollen'; Text 'Pollen' once from 'pin (Pollen)' 0/1/0/0/0/0; tab from 'pin (Pollen)' 0/0/0/0/0/0" },
				{ "text | answered, not in the name", "frmSelectText 'Enter a value for Friendly.' [] -> 'Pollen'; Text 'Pollen' once from 'pin' 0/1/0/0/0/0; tab from 'pin' 0/0/0/0/0/0" },
				{ "text | cancelled", "frmSelectText 'Enter a value for Friendly.' [] -> (cancelled), no tab" },
				{ "text | forced", "hidden frmSelectText 'Enter a value for Friendly.' [Dust] -> 'Dust'; Text 'Dust' once from 'pin (Dust)' 0/1/0/0/0/0; tab from 'pin (Dust)' 0/0/0/0/0/0" },
				{ "text | in a vehicle", "frmSelectText 'Enter a value for Friendly.' [] -> 'Pollen'" },
				{ "text | limited", "hidden frmSelectText 'Enter a value for Friendly.' [Dust] -> 'Dust'; Text 'Dust' once from 'pin (Dust)' 0/1/0/0/0/0; tab from 'pin (Dust)' 0/0/0/0/0/0" },
				{ "weapon | answered", "frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> 'Ares Predator IV'; tab from 'pin' 0/0/0/0/0/0; Text 'Ares Predator IV' once from 'pin (Ares Predator IV)' 0/1/0/0/0/0" },
				{ "weapon | answered, not in the name", "frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> 'Ares Predator IV'; tab from 'pin' 0/0/0/0/0/0; Text 'Ares Predator IV' once from 'pin' 0/1/0/0/0/0" },
				{ "weapon | cancelled", "frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> (cancelled), no tab" },
				{ "weapon | forced", "hidden frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> 'Knife'; tab from 'pin' 0/0/0/0/0/0; Text 'Knife' once from 'pin (Knife)' 0/1/0/0/0/0" },
				{ "weapon | in a vehicle", "nothing asked -> ''" },
				{ "weapon | limited", "hidden frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> 'Knife'; tab from 'pin' 0/0/0/0/0/0; Text 'Knife' once from 'pin (Knife)' 0/1/0/0/0/0" },
				{ "weapon, unknown | answered", "frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> 'Knife'; tab from 'pin' 0/0/0/0/0/0; Text 'Knife' once from 'pin (Knife)' 0/1/0/0/0/0" },
				{ "weapon, unknown | answered, not in the name", "frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> 'Knife'; tab from 'pin' 0/0/0/0/0/0; Text 'Knife' once from 'pin' 0/1/0/0/0/0" },
				{ "weapon, unknown | cancelled", "frmSelectItem 'Enter a value for Friendly.' [Knife, Ares Predator IV] -> (cancelled), no tab" },
				{ "weapon, unknown | forced", "hidden frmSelectItem 'Enter a value for Friendly.' [Bazooka] -> 'Bazooka'; tab from 'pin' 0/0/0/0/0/0; Text 'Bazooka' once from 'pin (Bazooka)' 0/1/0/0/0/0" },
				{ "weapon, unknown | in a vehicle", "nothing asked -> ''" },
				{ "weapon, unknown | limited", "hidden frmSelectItem 'Enter a value for Friendly.' [Bazooka] -> 'Bazooka'; tab from 'pin' 0/0/0/0/0/0; Text 'Bazooka' once from 'pin (Bazooka)' 0/1/0/0/0/0" },
			};

		[Fact]
		public void PromptsArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, Prompt> prompt in Prompts)
			{
				Prompt asked = prompt.Value;
				actual.Add(prompt.Key + " | answered", Outcome(asked, asked.Answer));
				actual.Add(prompt.Key + " | answered, not in the name", Outcome(asked, asked.Answer, concat: false));
				actual.Add(prompt.Key + " | cancelled", Outcome(asked, null));
				actual.Add(prompt.Key + " | forced", Outcome(asked, null, forced: asked.Forced));
				actual.Add(prompt.Key + " | limited", Outcome(asked, null, limit: asked.Forced));
				actual.Add(prompt.Key + " | in a vehicle", Outcome(asked, asked.Answer, vehicle: true));
			}

			PinnedLines.AssertEqual("Prompts differ from the pin", Pinned, actual);
		}

		private sealed class OwnPrompt : ISelectionPrompt
		{
			public bool TryPickText(string description, string forced, out string text)
			{
				text = "own answer";
				return true;
			}

			public bool TryPickAttribute(string description, List<string> attributes, string forced, out string attribute)
			{
				throw new NotSupportedException();
			}

			public bool TryPickItem(string description, List<ListItem> items, string forced, out string item)
			{
				throw new NotSupportedException();
			}

			public bool TryPickRestrictedItem(Character character, string forced, out string item)
			{
				throw new NotSupportedException();
			}
		}

		[Fact]
		public void APromptOfItsOwnAnswersInsteadOfTheDefault()
		{
			ImprovementManager manager = new ImprovementManager(new Character(), new OwnPrompt());

			Assert.True(manager.CreateImprovements(Improvement.ImprovementSource.Quality, "pin", Node("<bonus><selecttext /></bonus>")));
			Assert.Equal("own answer", manager.SelectedValue);
		}

		[Fact]
		public void AMissingDefaultIsNamed()
		{
			ISelectionPrompt installed = ImprovementManager.DefaultPrompt;
			ImprovementManager.DefaultPrompt = null;
			try
			{
				InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => new ImprovementManager(new Character())
					.CreateImprovements(Improvement.ImprovementSource.Quality, "pin", Node("<bonus><selecttext /></bonus>")));
				Assert.Contains("DefaultPrompt", error.Message);
			}
			finally
			{
				ImprovementManager.DefaultPrompt = installed;
			}
		}

		private static string Outcome(Prompt prompt, string answer, bool concat = true, string forced = "", string limit = "",
			bool vehicle = false)
		{
			string offered = "nothing asked";
			FormHost.Result result = FormHost.Shared.Run(prompt.Bonus, run =>
			{
				run.Answer = dialog =>
				{
					Control choice = FormHost.ControlField<Control>(dialog, prompt.Control);
					offered = (dialog.Opacity == 0 ? "hidden " : "") + dialog.GetType().Name + " '" + FormHost.ControlField<Label>(dialog, "lblDescription").Text
						+ "' [" + Offered(choice) + "]";
					if (answer != null)
						return FormHost.Confirm<Form>(dialog, () => Choose(choice, answer));
					CancelIfLeftOpen(dialog);
					return true;
				};

				// Gear in a vehicle belongs to no character.
				Character character = vehicle ? null : NewCharacter();
				ImprovementManager manager = new ImprovementManager(character) { ForcedValue = forced, LimitSelection = limit };
				bool created = manager.CreateImprovements(Improvement.ImprovementSource.Quality, "pin",
					Node("<bonus unique=\"once\">" + Tab + prompt.Bonus + "</bonus>"), concat, 2, "Friendly");
				return (created ? "'" + manager.SelectedValue + "'" : Cancelled)
					+ (manager.LimitSelection == "" ? "" : ", still limited")
					+ (character == null || character.InitiationEnabled ? "" : ", no tab")
					+ string.Concat(character?.Improvements.Select(Describe) ?? new string[0]);
			});
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			return offered + " -> " + result.Output;
		}

		// - a dialog with a given value accepts itself at the latest in Shown
		// - posted twice: Shown is posted too
		private static void CancelIfLeftOpen(Form dialog)
		{
			dialog.BeginInvoke((Action)(() => dialog.BeginInvoke((Action)(() =>
			{
				if (dialog.DialogResult == DialogResult.None)
					dialog.DialogResult = DialogResult.Cancel;
			}))));
		}

		private static Character NewCharacter()
		{
			Character character = new Character { MAGEnabled = true, RESEnabled = true };
			XmlDocument gear = XmlManager.Instance.Load("gear.xml");
			foreach (string name in new[] { "Voice Mask", "Mine Detector", "Flashlight" })
				character.Gear.Add(ProbeObjects.NewGear(character, gear.SelectSingleNode("/chummer/gears/gear[name = \"" + name + "\"]")));
			XmlDocument weapons = XmlManager.Instance.Load("weapons.xml");
			foreach (string name in new[] { "Knife", "Ares Predator IV" })
				character.Weapons.Add(ProbeObjects.NewWeapon(character, weapons.SelectSingleNode("/chummer/weapons/weapon[name = \"" + name + "\"]")));
			return character;
		}

		private static XmlNode Node(string xml)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml(xml);
			return document.DocumentElement;
		}

		private static string Offered(Control choice)
		{
			ComboBox list = choice as ComboBox;
			if (list == null)
				return choice.Text;
			string[] values = list.Items.Cast<ListItem>().Select(item => item.Value).ToArray();
			return values.Length < 10 ? string.Join(", ", values) : values.Length + " from " + values[0];
		}

		private static void Choose(Control choice, string answer)
		{
			ComboBox list = choice as ComboBox;
			// An answer that is not in the list clears the selection, as typing does.
			if (list != null)
				list.SelectedValue = answer;
			if (list == null || list.SelectedIndex == -1)
				choice.Text = answer;
		}

		private static string Describe(Improvement improvement)
		{
			string name = improvement.UniqueName == "enabletab" ? "tab"
				: improvement.ImproveType + " '" + improvement.ImprovedName + "'" + (improvement.UniqueName == "once" ? " once" : "");
			string values = string.Join("/", improvement.Value, improvement.Rating, improvement.Minimum,
				improvement.Maximum, improvement.Augmented, improvement.AugmentedMaximum);
			return "; " + name + " from '" + improvement.SourceName + "' " + values;
		}
	}
}
