using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;
using static Chummer.GoldenMaster.Tests.TreeFunctionTests;

namespace Chummer.GoldenMaster.Tests
{
	// - the node Create() fills against the one the forms build from the finished object on loading
	// - a pinned line is what the tree shows differently until the character is opened again
	// - "->" leads from Create() to loading, "<...>" names a menu, "note" is the item's note
	[Collection(AppHost.Collection)]
	public class CreatedNodeTests
	{
		private static readonly Dictionary<string, string[]> Pinned = new Dictionary<string, string[]>
		{
			{ "armor", new[]
			{
				"6x <armor gear> <armor gear> menu <> -> <armor gear>, first Kopierschutz (Stufe 4)",
				"48x <armor gear> menu <> -> <armor gear>, first Tarnholster",
			} },
			{ "armor mod", new[] { "10x <weapon mod> menu <> -> <weapon mod>, first Smartgunsystem" } },
			{ "complex form", new[]
			{
				"5x text, first 'Aktionssoft (Stufe 1) (Abrichten)' -> 'Aktionssoft (Stufe 1) (Abrichten) (Animal Training)'",
			} },
			{ "complex form option", new[]
			{
				"1x text, first 'Limitierung (Typed) (Typed)' -> 'Limitierung (Typed) ()'",
			} },
			{ "critter power", new[] { "177x text, first 'Sinnesverbindung' -> 'Sinnesverbindung (2)'" } },
			{ "cyberware", new[]
			{
				"12x <cyberware> colour GrayText -> none, first Eye Recording Unit",
				"12x <cyberware> menu <> -> <cyberware>, first Eye Recording Unit",
				"24x <weapon mod> menu <> -> <weapon mod>, first Smartgunsystem",
			} },
			{ "gear", new[]
			{
				"12x <gear> <gear> <gear> menu <> -> <gear>, first Kopierschutz (Stufe 3)",
				"118x <gear> <gear> menu <> -> <gear>, first Kopierschutz (Stufe 2)",
				"213x <gear> menu <> -> <gear>, first Biometric Lock",
				"1x <gear> text, first 'Kopierschutz' -> 'Kopierschutz (Stufe 1)'",
				"1x <weapon mod> menu <> -> <weapon mod>, first Verringerter Schaden (Stufe 2)",
			} },
			// The parts show their English names: Copy leaves the translated ones out.
			{ "gear copy", new[]
			{
				"12x <gear> <gear> <gear> menu <> -> <gear>, first Copy Protection (Stufe 3)",
				"118x <gear> <gear> menu <> -> <gear>, first Copy Protection (Stufe 2)",
				"213x <gear> colour none -> SaddleBrown, first Biometric Lock",
				"213x <gear> menu <> -> <gear>, first Biometric Lock",
				"213x <gear> tooltip '' -> 'note', first Biometric Lock",
				"1594x colour none -> SaddleBrown, first Response 1",
				"1594x tooltip '' -> 'note', first Response 1",
			} },
			{ "lifestyle", new[] { "8x tag type Guid -> String, first Straße" } },
			{ "vehicle", new[]
			{
				"148x <vehicle gear> <vehicle gear> menu <> -> <vehicle gear>, first Kopierschutz (Stufe 2)",
				"4x <vehicle> <weapon> colour none -> GrayText, first Rakete: Chrisantema (AT-15 Springer)",
			} },
			{ "weapon", new[]
			{
				"247x colour none -> GrayText, first Gehstock mit Schwert",
				"2x expanded False -> True, first AK-98",
				"12x order, first Ares Alpha Unterlauf-Granatwerfer | Smartgunsystem",
			} },
		};

		public static IEnumerable<object[]> Names()
		{
			return Kinds.Select(kind => new object[] { kind.Name });
		}

		// German finds all that English does, and choices the node shows untranslated.
		[Theory]
		[MemberData(nameof(Names))]
		public void TheNodeOfCreateDiffersFromTheLoadedOne(string name)
		{
			string[] differences = TranslatedLoad.InLanguage<Worker>("de", worker => worker.Differences(name));

			PinnedLines.AssertEqual(name, Pinned.ContainsKey(name) ? Pinned[name] : new string[0], differences);
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] Differences(string name)
			{
				// Program.Main sets it, which never runs in this domain.
				ImprovementManager.DefaultPrompt = new FormSelectionPrompt();
				string[] differences = null;
				FormHost.Result result = FormHost.Shared.Run(name, run =>
				{
					run.Answer = AnswerSelection;
					differences = Compare(Kinds.Single(kind => kind.Name == name));
					return null;
				});
				// An exception of the app is not serializable across domains.
				if (result.Error != null)
					throw new InvalidOperationException(result.Error.ToString());
				return differences;
			}
		}

		private sealed class Kind
		{
			internal string Name;
			internal string File;
			internal string XPath;
			internal Action<XmlNode, Character, Action<TreeNode, TreeNode>> Build;
		}

		private static Kind Of(string name, string file, string xpath,
			Action<XmlNode, Character, Action<TreeNode, TreeNode>> build)
		{
			return new Kind { Name = name, File = file, XPath = xpath, Build = build };
		}

		private static Kind[] Kinds => new[]
		{
			Of("armor", "armor.xml", "/chummer/armors/armor", (xml, character, compare) =>
			{
				Armor armor = new Armor(character);
				TreeNode node = new TreeNode();
				armor.Create(xml, node, Menu("armor mod"));
				compare(node, ArmorNode(armor, character));
			}),
			Of("armor mod", "armor.xml", "/chummer/mods/mod", (xml, character, compare) =>
			{
				Armor armor = new Armor(character);
				ArmorMod mod = new ArmorMod(character);
				TreeNode node = new TreeNode();
				List<Weapon> weapons = new List<Weapon>();
				List<TreeNode> weaponNodes = new List<TreeNode>();
				mod.Create(xml, node, 1, weapons, weaponNodes);
				armor.ArmorMods.Add(mod);
				compare(node, ArmorNode(armor, character).Nodes[0]);
				CompareWeapons(weapons, weaponNodes, character, compare);
			}),
			Of("cyberware", "cyberware.xml", "/chummer/cyberwares/cyberware", (xml, character, compare) =>
				Cyberware(xml, character, Improvement.ImprovementSource.Cyberware, compare)),
			Of("bioware", "bioware.xml", "/chummer/biowares/bioware", (xml, character, compare) =>
				Cyberware(xml, character, Improvement.ImprovementSource.Bioware, compare)),
			Of("gear", "gear.xml", "/chummer/gears/gear", (xml, character, compare) =>
				Gear(xml, character, false, compare)),
			Of("gear copy", "gear.xml", "/chummer/gears/gear", (xml, character, compare) =>
				Gear(xml, character, true, compare)),
			Of("vehicle", "vehicles.xml", "/chummer/vehicles/vehicle", (xml, character, compare) =>
			{
				Vehicle vehicle = new Vehicle(character);
				TreeNode node = new TreeNode();
				vehicle.Create(xml, node, Menu("vehicle"), Menu("vehicle gear"), Menu("weapon"), Menu("accessory"),
					Menu("weapon mod"));
				compare(node, VehicleNode(vehicle, character));
			}),
			Of("vehicle mod", "vehicles.xml", "/chummer/mods/mod", (xml, character, compare) =>
			{
				Vehicle vehicle = new Vehicle(character);
				VehicleMod mod = new VehicleMod(character);
				TreeNode node = new TreeNode();
				mod.Create(xml, node, CreateBaseline.LowestRating(xml, anyRatingIsRated: false, readsMinRating: false));
				vehicle.Mods.Add(mod);
				compare(node, VehicleNode(vehicle, character).Nodes[0]);
			}),
			Of("weapon", "weapons.xml", "/chummer/weapons/weapon", (xml, character, compare) =>
			{
				Weapon weapon = new Weapon(character);
				TreeNode node = new TreeNode();
				weapon.Create(xml, character, node, Menu("weapon"), Menu("accessory"), Menu("weapon mod"));
				compare(node, WeaponNode(weapon, character));
			}),
			Of("weapon accessory", "weapons.xml", "/chummer/accessories/accessory", (xml, character, compare) =>
			{
				Weapon weapon = new Weapon(character);
				WeaponAccessory accessory = new WeaponAccessory(character);
				TreeNode node = new TreeNode();
				accessory.Create(xml, node, "");
				weapon.WeaponAccessories.Add(accessory);
				compare(node, WeaponNode(weapon, character).Nodes[0]);
			}),
			Of("weapon mod", "weapons.xml", "/chummer/mods/mod", (xml, character, compare) =>
			{
				Weapon weapon = new Weapon(character);
				WeaponMod mod = new WeaponMod(character);
				TreeNode node = new TreeNode();
				mod.Create(xml, node);
				weapon.WeaponMods.Add(mod);
				compare(node, WeaponNode(weapon, character).Nodes[0]);
			}),
			Of("quality", "qualities.xml", "/chummer/qualities/quality", (xml, character, compare) =>
			{
				foreach (QualitySource source in Enum.GetValues(typeof(QualitySource)))
				{
					Quality quality = new Quality(character);
					TreeNode node = new TreeNode();
					List<Weapon> weapons = new List<Weapon>();
					List<TreeNode> weaponNodes = new List<TreeNode>();
					quality.Create(xml, character, source, node, weapons, weaponNodes);
					TreeNode loaded = Leaf(quality.DisplayName, quality.InternalId);
					if (source == QualitySource.Metatype || source == QualitySource.MetatypeRemovable)
						loaded.ForeColor = SystemColors.GrayText;
					compare(node, loaded);
					CompareWeapons(weapons, weaponNodes, character, compare);
				}
			}),
			Of("spell", "spells.xml", "/chummer/spells/spell", (xml, character, compare) =>
			{
				foreach (int flags in Enumerable.Range(0, 4))
				{
					Spell spell = new Spell(character);
					TreeNode node = new TreeNode();
					spell.Create(xml, character, node, "", (flags & 1) > 0, (flags & 2) > 0);
					compare(node, Leaf(spell.DisplayName, spell.InternalId));
				}
			}),
			Of("complex form", "programs.xml", "/chummer/programs/program", (xml, character, compare) =>
			{
				TechProgram program = new TechProgram(character);
				TreeNode node = new TreeNode();
				program.Create(xml, character, node);
				string choice = program.Extra != "" ? " (" + program.Extra + ")" : "";
				compare(node, Leaf(program.DisplayName + choice, program.InternalId));
			}),
			Of("complex form option", "programs.xml", "/chummer/options/option", (xml, character, compare) =>
			{
				// The loading loop shows the choice of the program here, not the option's.
				TechProgramOption option = new TechProgramOption(character);
				TreeNode node = new TreeNode();
				option.Create(xml, character, node);
				string choice = option.Extra != "" ? " (" + new TechProgram(character).Extra + ")" : "";
				compare(node, Leaf(option.DisplayName + choice, option.InternalId));
			}),
			Of("martial art", "martialarts.xml", "/chummer/martialarts/martialart", (xml, character, compare) =>
			{
				MartialArt art = new MartialArt(character);
				TreeNode node = new TreeNode();
				art.Create(xml, node, character);
				compare(node, Leaf(art.DisplayName, art.Name));
			}),
			Of("martial art advantage", "martialarts.xml", "/chummer/martialarts/martialart/advantages/advantage",
				(xml, character, compare) =>
			{
				MartialArtAdvantage advantage = new MartialArtAdvantage(character);
				TreeNode node = new TreeNode();
				advantage.Create(xml, character, node);
				compare(node, Leaf(advantage.DisplayName, advantage.InternalId));
			}),
			Of("maneuver", "martialarts.xml", "/chummer/maneuvers/maneuver", (xml, character, compare) =>
			{
				MartialArtManeuver maneuver = new MartialArtManeuver(character);
				TreeNode node = new TreeNode();
				maneuver.Create(xml, node);
				compare(node, Leaf(maneuver.DisplayName, maneuver.InternalId));
			}),
			Of("lifestyle", "lifestyles.xml", "/chummer/lifestyles/lifestyle", (xml, character, compare) =>
			{
				Lifestyle lifestyle = new Lifestyle(character);
				TreeNode node = new TreeNode();
				lifestyle.Create(xml, node);
				compare(node, Leaf(lifestyle.DisplayName, lifestyle.InternalId));
			}),
			Of("metamagic", "metamagic.xml", "/chummer/metamagics/metamagic", (xml, character, compare) =>
				Metamagic(xml, character, Improvement.ImprovementSource.Metamagic, compare)),
			Of("echo", "echoes.xml", "/chummer/echoes/echo", (xml, character, compare) =>
				Metamagic(xml, character, Improvement.ImprovementSource.Echo, compare)),
			Of("critter power", "critterpowers.xml", "/chummer/powers/power", (xml, character, compare) =>
			{
				foreach (int rating in new[] { 0, 2 })
				{
					CritterPower power = new CritterPower(character);
					TreeNode node = new TreeNode();
					power.Create(xml, character, node, rating);
					compare(node, Leaf(power.DisplayName, power.InternalId));
				}
			}),
		};

		private static void Metamagic(XmlNode xml, Character character, Improvement.ImprovementSource source,
			Action<TreeNode, TreeNode> compare)
		{
			Metamagic metamagic = new Metamagic(character);
			TreeNode node = new TreeNode();
			metamagic.Create(xml, character, node, source);
			compare(node, Leaf(metamagic.DisplayName, metamagic.InternalId));
		}

		private static void Cyberware(XmlNode xml, Character character, Improvement.ImprovementSource source,
			Action<TreeNode, TreeNode> compare)
		{
			Cyberware cyberware = new Cyberware(character);
			TreeNode node = new TreeNode();
			List<Weapon> weapons = new List<Weapon>();
			List<TreeNode> weaponNodes = new List<TreeNode>();
			cyberware.Create(xml, character, GlobalOptions.CyberwareGrades.GetGrade("Standard"), source,
				CreateBaseline.LowestRating(xml, anyRatingIsRated: true, readsMinRating: true),
				node, weapons, weaponNodes);
			TreeNode root = new TreeNode();
			new FormFunctions(character).BuildCyberwareTree(cyberware, root, Menu("cyberware"), Menu("cyberware gear"));
			compare(node, root.Nodes[0]);
			CompareWeapons(weapons, weaponNodes, character, compare);
		}

		private static void Gear(XmlNode xml, Character character, bool copy, Action<TreeNode, TreeNode> compare)
		{
			TreeNode node = new TreeNode();
			List<Weapon> weapons = new List<Weapon>();
			List<TreeNode> weaponNodes = new List<TreeNode>();
			Gear gear = CreateBaseline.NewGear(xml, character, node, weapons, weaponNodes);
			if (copy)
			{
				foreach (Gear part in new[] { gear }.Concat(gear.Children))
					part.Notes = "note";
				node = new TreeNode();
				gear = Copy(gear, character, node);
			}
			Gear parent = new Gear(character);
			parent.Children.Add(gear);
			TreeNode root = new TreeNode();
			new FormFunctions(character).BuildGearTree(parent, root, Menu("gear"));
			compare(node, root.Nodes[0]);
			if (!copy)
				CompareWeapons(weapons, weaponNodes, character, compare);
		}

		private static Gear Copy(Gear original, Character character, TreeNode node)
		{
			List<Weapon> weapons = new List<Weapon>();
			List<TreeNode> weaponNodes = new List<TreeNode>();
			if (original is Commlink)
			{
				Commlink commlink = new Commlink(character);
				commlink.Copy(original, node, weapons, weaponNodes);
				return commlink;
			}
			if (original is OperatingSystem)
			{
				OperatingSystem system = new OperatingSystem(character);
				system.Copy(original, node, weapons, weaponNodes);
				return system;
			}
			Gear gear = new Gear(character);
			gear.Copy(original, node, weapons, weaponNodes);
			return gear;
		}

		private static void CompareWeapons(List<Weapon> weapons, List<TreeNode> nodes, Character character,
			Action<TreeNode, TreeNode> compare)
		{
			Assert.Equal(weapons.Count, nodes.Count);
			for (int i = 0; i < weapons.Count; i++)
				compare(nodes[i], WeaponNode(weapons[i], character));
		}

		private static TreeNode ArmorNode(Armor armor, Character character)
		{
			TreeView tree = NewTree();
			new FormFunctions(character).CreateArmorTreeNode(armor, tree, Menu("armor"), Menu("armor mod"),
				Menu("armor gear"));
			return tree.Nodes[0].Nodes[0];
		}

		private static TreeNode WeaponNode(Weapon weapon, Character character)
		{
			TreeView tree = NewTree();
			new FormFunctions(character).CreateWeaponTreeNode(weapon, tree.Nodes[0], Menu("weapon"),
				Menu("weapon mod"), Menu("accessory"), Menu("accessory gear"));
			return tree.Nodes[0].Nodes[0];
		}

		private static TreeNode VehicleNode(Vehicle vehicle, Character character)
		{
			TreeView tree = NewTree();
			new FormFunctions(character).CreateVehicleTreeNode(vehicle, tree, Menu("vehicle"), Menu("location"),
				Menu("weapon"), Menu("weapon mod"), Menu("accessory"), Menu("accessory gear"), Menu("vehicle gear"));
			return tree.Nodes[0].Nodes[0];
		}

		private static TreeNode Leaf(string text, string tag)
		{
			return new TreeNode(text) { Tag = tag };
		}

		// - the first choice of a list, a word for a typed one
		// - OK without a choice leaves some windows open: they are cancelled
		private static bool AnswerSelection(Form dialog)
		{
			dialog.BeginInvoke((Action)(() =>
			{
				try
				{
					foreach (Control control in All(dialog))
					{
						if (control is TextBox && control.Name == "txtValue")
							control.Text = "Typed";
						ListControl list = control as ListControl;
						if (list != null && list.SelectedIndex < 0)
							list.SelectedIndex = 0;
					}
					FormHost.Click(dialog, "cmdOK_Click");
					if (dialog.DialogResult == DialogResult.None)
						dialog.DialogResult = DialogResult.Cancel;
				}
				catch (Exception)
				{
					dialog.DialogResult = DialogResult.Cancel;
				}
			}));
			return true;
		}

		private static IEnumerable<Control> All(Control control)
		{
			return control.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(All(child)));
		}

		// One line per kind of difference: how often, and the first record that shows it.
		private static string[] Compare(Kind kind)
		{
			SortedDictionary<string, List<string>> found = new SortedDictionary<string,
				List<string>>(StringComparer.Ordinal);
			int compared = 0;
			foreach (XmlNode xml in XmlManager.Instance.Load(kind.File).SelectNodes(kind.XPath))
			{
				kind.Build(xml, new Character(), (created, loaded) =>
				{
					// Cancelled: the forms drop the object.
					if (loaded.Tag.ToString() == Guid.Empty.ToString())
						return;
					compared++;
					CompareNodes("", created, loaded, (difference, example) =>
					{
						if (!found.ContainsKey(difference))
							found.Add(difference, new List<string>());
						found[difference].Add(example);
					});
				});
			}
			Assert.True(compared > 0, kind.Name + " compared nothing.");
			return found.Select(pair => pair.Value.Count + "x " + pair.Key + ", first " + pair.Value[0]).ToArray();
		}

		// The forms set the menu of the root themselves.
		private static void CompareNodes(string path, TreeNode created, TreeNode loaded, Action<string, string> note)
		{
			Action<string, object, object> check = (what, before, after) =>
			{
				if (!Equals(before, after))
					note(path + what + " " + before + " -> " + after, loaded.Text);
			};
			if (created.Text != loaded.Text)
				note(path + "text", "'" + created.Text + "' -> '" + loaded.Text + "'");
			check("tag type", created.Tag?.GetType().Name, loaded.Tag.GetType().Name);
			check("colour", ColourName(created), ColourName(loaded));
			check("tooltip", "'" + created.ToolTipText + "'", "'" + loaded.ToolTipText + "'");
			check("expanded", created.IsExpanded, loaded.IsExpanded);
			if (path != "")
				check("menu", MenuName(created), MenuName(loaded));

			string[] createdTags = Tags(created), loadedTags = Tags(loaded);
			foreach (string tag in createdTags.Except(loadedTags))
				note(path + "child only in Create", Child(created, tag).Text);
			foreach (string tag in loadedTags.Except(createdTags))
				note(path + "child only after loading", Child(loaded, tag).Text);
			string[] shared = loadedTags.Intersect(createdTags).ToArray();
			if (!shared.SequenceEqual(createdTags.Intersect(loadedTags)))
				note(path + "order", string.Join(" | ", created.Nodes.Cast<TreeNode>().Select(node => node.Text)));
			foreach (TreeNode child in shared.Select(tag => Child(loaded, tag)))
				CompareNodes(path + MenuName(child) + " ", Child(created, child.Tag.ToString()), child, note);
		}

		private static string[] Tags(TreeNode node)
		{
			return node.Nodes.Cast<TreeNode>().Select(child => child.Tag.ToString()).ToArray();
		}

		private static TreeNode Child(TreeNode node, string tag)
		{
			return node.Nodes.Cast<TreeNode>().Single(child => child.Tag.ToString() == tag);
		}

		private static string ColourName(TreeNode node)
		{
			return node.ForeColor.IsEmpty ? "none" : node.ForeColor.Name;
		}

		private static string MenuName(TreeNode node)
		{
			return "<" + node.ContextMenuStrip?.Name + ">";
		}
	}
}
