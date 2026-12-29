using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the nodes both character forms build, and the question before a deletion
	// - a node reads: text #tag <menu> colour 'tooltip' +, the + for an expanded one
	[Collection(AppHost.Collection)]
	public class TreeFunctionTests
	{
		private readonly Character _character = new Character();
		private readonly FormFunctions _functions;
		private readonly Dictionary<string, string> _names = new Dictionary<string, string>();

		public TreeFunctionTests()
		{
			_functions = new FormFunctions(_character);
		}

		[Fact]
		public void GearBringsItsChildrenAndBecomesTheirParent()
		{
			Gear gear = NewGear("G");
			Gear child = NewGear("G-a", "note");
			Gear grandchild = NewGear("G-a-i");
			gear.Children.Add(child);
			gear.Children.Add(NewGear("G-b"));
			child.Children.Add(grandchild);
			TreeNode node = new TreeNode("G") { Tag = "G" };

			_functions.BuildGearTree(gear, node, Menu("gear"));

			PinnedLines.AssertEqual("gear", new[]
			{
				"G #G +",
				"  G-a #G-a <gear> SaddleBrown 'note' +",
				"    G-a-i #G-a-i <gear>",
				"  G-b #G-b <gear>",
			}, Lines(node));
			Assert.Same(gear, child.Parent);
			Assert.Same(child, grandchild.Parent);
		}

		[Fact]
		public void CyberwareBringsItsChildrenAndGear()
		{
			Cyberware cyberware = NewCyberware("C", "note");
			cyberware.Children.Add(NewCyberware("C-a"));
			cyberware.Children[0].Gear.Add(NewGear("C-a-G"));
			Gear gear = NewGear("C-G", "gear note");
			gear.Children.Add(NewGear("C-G-a"));
			cyberware.Gear.Add(gear);
			TreeNode parent = new TreeNode("root") { Tag = "root" };

			_functions.BuildCyberwareTree(cyberware, parent, Menu("cyberware"), Menu("gear"));

			PinnedLines.AssertEqual("cyberware", new[]
			{
				"root #root +",
				"  C #C <cyberware> SaddleBrown 'note' +",
				"    C-a #C-a <cyberware> +",
				"      C-a-G #C-a-G <gear>",
				"    C-G #C-G <gear> SaddleBrown 'gear note' +",
				"      C-G-a #C-G-a <gear>",
			}, Lines(parent));
		}

		[Fact]
		public void ArmorBringsItsModsAndGear()
		{
			Armor armor = NewArmor("A", "", "note");
			armor.ArmorMods.Add(Named(new ArmorMod(_character) { Name = "A-Mod", Notes = "mod note" }, "A-Mod"));
			armor.ArmorMods.Add(Named(new ArmorMod(_character) { Name = "A-Mod2" }, "A-Mod2"));
			Gear gear = NewGear("A-G", "gear note");
			gear.Children.Add(NewGear("A-G-a"));
			armor.Gear.Add(gear);
			armor.Gear.Add(NewGear("A-G2"));

			PinnedLines.AssertEqual("armor", new[]
			{
				"root +",
				"  A #A <armor> SaddleBrown 'note' +",
				"    A-Mod #A-Mod <armor mod> SaddleBrown 'mod note'",
				"    A-Mod2 #A-Mod2 <armor mod>",
				"    A-G #A-G <armor gear> SaddleBrown 'gear note' +",
				"      A-G-a #A-G-a <armor gear>",
				"    A-G2 #A-G2 <armor gear>",
				"Locker",
			}, Lines(ArmorTree(_character, armor)));
		}

		// An unknown location falls back to the first node, as for a weapon.
		[Fact]
		public void ArmorGoesBelowItsLocation()
		{
			PinnedLines.AssertEqual("armor locations", new[]
			{
				"root +",
				"  A2 #A2 <armor>",
				"  A3 #A3 <armor>",
				"Locker +",
				"  A1 #A1 <armor>",
			},
				Lines(ArmorTree(_character, NewArmor("A1", "Locker"), NewArmor("A2", "Gone"), NewArmor("A3", ""))));
		}

		[Fact]
		public void WeaponBringsItsPartsAndUnderbarrelWeapons()
		{
			Weapon weapon = NewWeapon("W", notes: "note");
			WeaponAccessory accessory = NewAccessory("W-Acc", "accessory note");
			Gear gear = NewGear("W-Acc-G", "gear note");
			gear.Children.Add(NewGear("W-Acc-G-a"));
			accessory.Gear.Add(gear);
			weapon.WeaponAccessories.Add(accessory);
			weapon.WeaponAccessories.Add(NewAccessory("W-Acc2"));
			weapon.WeaponMods.Add(Named(new WeaponMod(_character) { Name = "W-Mod", Notes = "mod note" }, "W-Mod"));
			weapon.WeaponMods.Add(Named(new WeaponMod(_character) { Name = "W-Mod2" }, "W-Mod2"));
			// - an underbarrel weapon stays with its weapon, whatever its location
			Weapon underbarrel = NewWeapon("W-UB", location: "Locker");
			underbarrel.IsUnderbarrelWeapon = true;
			weapon.UnderbarrelWeapons.Add(underbarrel);

			PinnedLines.AssertEqual("weapon", new[]
			{
				"root +",
				"  W #W <weapon> SaddleBrown 'note' +",
				"    W-Acc #W-Acc <accessory> SaddleBrown 'accessory note' +",
				"      W-Acc-G #W-Acc-G <accessory gear> SaddleBrown 'gear note' +",
				"        W-Acc-G-a #W-Acc-G-a <accessory gear>",
				"    W-Acc2 #W-Acc2 <accessory>",
				"    W-Mod #W-Mod <weapon mod> SaddleBrown 'mod note'",
				"    W-Mod2 #W-Mod2 <weapon mod>",
				"    W-UB #W-UB <weapon>",
				"Locker",
			}, Lines(WeaponTree(_character, weapon)));
		}

		[Theory]
		[InlineData("root", "root")]
		[InlineData("carried", "carried")]
		[InlineData("scope", "carried")]
		[InlineData("under", "carried")]
		[InlineData("nested", "carried")]
		public void APartStandsForItsCarriedWeapon(string selected, string holder)
		{
			Weapon carried = NewWeapon("carried");
			Weapon under = NewWeapon("under");
			carried.WeaponAccessories.Add(NewAccessory("scope"));
			carried.UnderbarrelWeapons.Add(under);
			under.UnderbarrelWeapons.Add(NewWeapon("nested"));
			_character.Weapons.Add(carried);
			TreeView tree = WeaponTree(_character, carried);
			tree.Nodes[0].Tag = "root";
			tree.SelectedNode = FormHost.Nodes(tree.Nodes).Single(node => node.Text == selected);

			WeaponHolder found = _functions.SelectWeaponOfPart(new FormWeaponTree(tree, WeaponMenus()));

			Assert.Equal(holder, tree.SelectedNode.Text);
			Assert.Same(tree.SelectedNode, found.Node);
			Assert.Same(holder == "root" ? null : carried, found.Weapon);
		}

		[Fact]
		public void WeaponOfAnImplantGearOrQualityIsGrey()
		{
			PinnedLines.AssertEqual("weapon categories", new[]
			{
				"root +",
				"  implant #implant <weapon> GrayText",
				"  gear #gear <weapon> GrayText",
				"  quality #quality <weapon> GrayText",
				"  noted gear #noted gear <weapon> SaddleBrown 'note'",
				"  blade #blade <weapon>",
				"Locker",
			}, Lines(WeaponTree(_character,
				NewWeapon("implant", "Cyberware Blades"),
				NewWeapon("gear", "Gear"),
				NewWeapon("quality", "Quality Claws"),
				NewWeapon("noted gear", "Gear", notes: "note"),
				NewWeapon("blade", "Blades"))));
		}

		// - a weapon with an unknown location stays below the first node
		[Fact]
		public void WeaponGoesBelowItsLocation()
		{
			PinnedLines.AssertEqual("weapon locations", new[]
			{
				"root +",
				"  W2 #W2 <weapon>",
				"  W3 #W3 <weapon>",
				"Locker +",
				"  W1 #W1 <weapon>",
			}, Lines(WeaponTree(_character,
				NewWeapon("W1", location: "Locker"), NewWeapon("W2", location: "Gone"), NewWeapon("W3"))));
		}

		[Fact]
		public void VehicleBringsItsEquipment()
		{
			Vehicle vehicle = Named(new Vehicle(_character) { Name = "V", Notes = "note" }, "V");
			vehicle.Locations.Add("Trunk");
			vehicle.Locations.Add("Roof");
			VehicleMod mod = Named(new VehicleMod(_character) { Name = "V-Mod", Notes = "mod note" }, "V-Mod");
			mod.Cyberware.Add(NewCyberware("V-Mod-C", "cyberware note"));
			mod.Cyberware.Add(NewCyberware("V-Mod-C2"));
			mod.Weapons.Add(NewWeapon("V-Mod-W"));
			vehicle.Mods.Add(mod);
			vehicle.Mods.Add(Named(new VehicleMod(_character) { Name = "V-Mod2", IncludedInVehicle = true }, "V-Mod2"));
			vehicle.Mods.Add(Named(
				new VehicleMod(_character) { Name = "V-Mod3", IncludedInVehicle = true, Notes = "both" }, "V-Mod3"));
			vehicle.Mods.Add(Named(new VehicleMod(_character) { Name = "V-Mod4" }, "V-Mod4"));
			Weapon weapon = NewWeapon("V-W");
			weapon.WeaponMods.Add(Named(new WeaponMod(_character) { Name = "V-W-Mod" }, "V-W-Mod"));
			WeaponAccessory accessory = NewAccessory("V-W-Acc");
			accessory.Gear.Add(NewGear("V-W-Acc-G"));
			weapon.WeaponAccessories.Add(accessory);
			vehicle.Weapons.Add(weapon);
			Gear gear = NewGear("V-G", "gear note");
			gear.Children.Add(NewGear("V-G-a"));
			vehicle.Gear.Add(gear);
			vehicle.Gear.Add(NewGear("V-G2", location: "Roof"));
			vehicle.Gear.Add(NewGear("V-G3", location: "Gone"));

			PinnedLines.AssertEqual("vehicle", new[]
			{
				"root +",
				"  V #V <vehicle> SaddleBrown 'note' +",
				"    Trunk #Trunk <location>",
				"    Roof #Roof <location> +",
				"      V-G2 #V-G2 <vehicle gear>",
				"    V-Mod #V-Mod <vehicle> SaddleBrown 'mod note' +",
				"      V-Mod-C #V-Mod-C SaddleBrown 'cyberware note'",
				"      V-Mod-C2 #V-Mod-C2",
				"      V-Mod-W #V-Mod-W <weapon>",
				"    V-Mod2 #V-Mod2 <vehicle> GrayText",
				"    V-Mod3 #V-Mod3 <vehicle> SaddleBrown 'both'",
				"    V-Mod4 #V-Mod4 <vehicle>",
				"    V-W #V-W <weapon> +",
				"      V-W-Acc #V-W-Acc <accessory> +",
				"        V-W-Acc-G #V-W-Acc-G <accessory gear>",
				"      V-W-Mod #V-W-Mod <weapon mod>",
				"    V-G #V-G <vehicle gear> SaddleBrown 'gear note' +",
				"      V-G-a #V-G-a <vehicle gear>",
				"    V-G3 #V-G3 <vehicle gear>",
				"Locker",
			}, Lines(VehicleTree(_character, vehicle)));
		}

		[Fact]
		public void SpellGoesBelowItsCategory()
		{
			string[] categories = { "Combat", "Detection", "Health", "Illusion", "Manipulation", "Geomancy Ritual" };
			TreeView tree = NewTree(categories);

			foreach (string category in categories.Reverse())
				_functions.CreateSpellTreeNode(NewSpell("in " + category, category), tree, Menu("spell"));
			TreeNode noted = _functions.CreateSpellTreeNode(NewSpell("noted", "Health", "note"), tree, Menu("spell"));
			TreeNode unknown = _functions.CreateSpellTreeNode(NewSpell("lost", "Gone"), tree, Menu("spell"));

			PinnedLines.AssertEqual("spells", new[]
			{
				"Combat +",
				"  in Combat #in Combat <spell>",
				"Detection +",
				"  in Detection #in Detection <spell>",
				"Health +",
				"  in Health #in Health <spell>",
				"  noted #noted <spell> SaddleBrown 'note'",
				"Illusion +",
				"  in Illusion #in Illusion <spell>",
				"Manipulation +",
				"  in Manipulation #in Manipulation <spell>",
				"Geomancy Ritual +",
				"  in Geomancy Ritual #in Geomancy Ritual <spell>",
			}, Lines(tree));
			Assert.Same(tree.Nodes[2].Nodes[1], noted);
			Assert.Null(unknown.Parent);
		}

		// Only a form with a capacity has a menu: the others take no options.
		[Fact]
		public void ComplexFormGoesBelowItsCategoryWithItsOptions()
		{
			string[] categories =
			{
				"Advanced", "ARE Programs", "Autosoft", "Common Use", "Hacking", "Malware", "Sensor Software", "Skillsofts",
				"Tactical AR Software",
			};
			TreeView tree = NewTree(categories);
			TechProgram full = NewProgram("full", "Hacking", "1", "note");
			full.Extra = "E";
			full.Options.Add(Named(
				new TechProgramOption(_character) { Name = "O", Extra = "OE", Rating = 2, Notes = "option note" }, "O"));

			foreach (string category in categories.Reverse())
				AddProgram(NewProgram("in " + category, category, "0"), tree);
			TreeNode added = AddProgram(full, tree);
			TreeNode unknown = AddProgram(NewProgram("lost", "Gone", "0"), tree);

			PinnedLines.AssertEqual("complex forms", categories.SelectMany(category => new[]
			{
				category + " +",
				"  in " + category + " (Rating 1) #in " + category,
			}.Concat(category != "Hacking" ? new string[0] : new[]
			{
				"  full (Rating 1) (E) #full <form> SaddleBrown 'note' +",
				"    O (Rating 2) (OE) #O <option> SaddleBrown 'option note'",
			})), Lines(tree));
			Assert.Same(tree.Nodes[4].Nodes[1], added);
			Assert.Null(unknown.Parent);
		}

		[Fact]
		public void WeaknessHasItsOwnNode()
		{
			TreeView tree = NewTree();

			foreach (CritterPower power in new[]
			{
				Named(new CritterPower(_character) { Name = "Power", Category = "Mundane", Extra = "2" }, "P"),
				Named(new CritterPower(_character) { Name = "Weak", Category = "Weakness", Notes = "note" }, "W"),
			})
				_functions.CreateCritterPowerTreeNode(power, tree, Menu("power"));

			PinnedLines.AssertEqual("critter powers", new[]
			{
				"root +",
				"  Power (2) #P <power>",
				"Locker +",
				"  Weak #W <power> SaddleBrown 'note'",
			}, Lines(tree));
		}

		// An art goes by its name, its advantages have neither a menu nor notes.
		[Fact]
		public void MartialArtBringsItsAdvantages()
		{
			TreeView tree = NewTree();
			MartialArt art = new MartialArt(_character) { Name = "Art", Notes = "note" };
			art.Advantages.Add(Named(new MartialArtAdvantage(_character) { Name = "Adv" }, "A1"));
			MartialArtManeuver maneuver = Named(
				new MartialArtManeuver(_character) { Name = "Man", Notes = "maneuver note" }, "M1");

			_functions.CreateMartialArtTreeNode(art, tree, Menu("art"));
			_functions.CreateMartialArtTreeNode(new MartialArt(_character) { Name = "Bare" }, tree, Menu("art"));
			_functions.CreateMartialArtManeuverTreeNode(maneuver, tree, Menu("maneuver"));

			PinnedLines.AssertEqual("martial arts", new[]
			{
				"root +",
				"  Art #Art <art> SaddleBrown 'note' +",
				"    Adv #A1",
				"  Bare #Bare <art>",
				"Locker +",
				"  Man #M1 <maneuver> SaddleBrown 'maneuver note'",
			}, Lines(tree));
		}

		[Fact]
		public void MetamagicStaysOnTheTopLevel()
		{
			TreeView tree = NewTree();

			_functions.CreateMetamagicTreeNode(
				Named(new Metamagic(_character) { Name = "Meta", Notes = "note" }, "M"), tree, Menu("metamagic"));

			PinnedLines.AssertEqual("metamagic", new[] { "root", "Locker", "Meta #M <metamagic> SaddleBrown 'note'" },
				Lines(tree));
		}

		// Comforts make a lifestyle an advanced one.
		[Fact]
		public void LifestyleHasTheMenuOfItsKind()
		{
			TreeView tree = NewTree();

			foreach (Lifestyle lifestyle in new[]
			{
				Named(new Lifestyle(_character) { Name = "Plain" }, "L1"),
				Named(new Lifestyle(_character) { Name = "Own", Comforts = "Low", Notes = "note" }, "L2"),
			})
				_functions.CreateLifestyleTreeNode(lifestyle, tree, Menu("lifestyle"), Menu("advanced"));

			PinnedLines.AssertEqual("lifestyles", new[]
			{
				"root +",
				"  Plain #L1 <lifestyle>",
				"  Own #L2 <advanced> SaddleBrown 'note'",
				"Locker",
			}, Lines(tree));
		}

		// - brackets do not count for the order
		// - the groups themselves stay where they are
		[Fact]
		public void SortingOrdersTheNodesOfEachGroup()
		{
			TreeView tree = new TreeView();
			tree.Nodes.Add(NewGroup("Z", "c", "[b]", "a", "[d"));
			tree.Nodes.Add(NewGroup("Y", "2", "1"));
			tree.Nodes[0].Nodes[0].Nodes.Add("z");
			tree.Nodes[0].Nodes[0].Nodes.Add("y");

			_functions.SortTree(tree);

			PinnedLines.AssertEqual("sorted", new[]
			{
				"Z +",
				"  a",
				"  [b]",
				"  c",
				"    z",
				"    y",
				"  [d",
				"Y +",
				"  1",
				"  2",
			}, Lines(tree));
		}

		[Fact]
		public void ClearingTheBackgroundSparesTheHighlightedNode()
		{
			TreeView tree = new TreeView();
			tree.Nodes.Add(NewGroup("A", "A1", "A2"));
			tree.Nodes.Add(NewGroup("B", "B1"));
			tree.Nodes[0].Nodes[0].Nodes.Add("A1a");
			tree.Nodes[0].Nodes[0].Nodes.Add("A1b");

			Assert.Equal("", StillRed(tree, null));
			Assert.Equal("A", StillRed(tree, tree.Nodes[0]));
			Assert.Equal("A1", StillRed(tree, tree.Nodes[0].Nodes[0]));
			Assert.Equal("A1b", StillRed(tree, tree.Nodes[0].Nodes[0].Nodes[1]));
		}

		[Theory]
		[InlineData(FormHost.IDYES, "True")]
		[InlineData(FormHost.IDNO, "False")]
		public void DeletingAsksFirst(int button, string expected)
		{
			_character.Options.ConfirmDelete = true;

			FormHost.Result result = Ask(button);

			Assert.Equal(expected, result.Output);
			Assert.Contains("Delete it?", Assert.Single(result.DialogTexts));
			Assert.Equal(LanguageManager.Instance.GetString("MessageTitle_Delete"), Assert.Single(result.DialogTitles));
		}

		[Fact]
		public void DeletingDoesNotAskWhenTheOptionIsOff()
		{
			_character.Options.ConfirmDelete = false;

			FormHost.Result result = Ask(FormHost.IDNO);

			Assert.Equal("True", result.Output);
			Assert.Empty(result.DialogTexts);
		}

		private FormHost.Result Ask(int button)
		{
			FormHost.Result result = FormHost.Shared.Run("confirm delete", run =>
			{
				run.Buttons = new[] { button };
				return _functions.ConfirmDelete("Delete it?").ToString();
			});
			Assert.Null(result.Error);
			return result;
		}

		private string StillRed(TreeView tree, TreeNode highlighted)
		{
			foreach (TreeNode node in FormHost.Nodes(tree.Nodes))
				node.BackColor = Color.Red;
			_functions.ClearNodeBackground(tree, highlighted);
			TreeNode[] cleared = FormHost.Nodes(tree.Nodes).Where(node => node.BackColor != Color.Red).ToArray();
			Assert.All(cleared, node => Assert.Equal(SystemColors.Window, node.BackColor));
			return string.Join(", ", FormHost.Nodes(tree.Nodes).Except(cleared).Select(node => node.Text));
		}

		internal static TreeView ArmorTree(Character character, params Armor[] armors)
		{
			TreeView tree = NewTree();
			foreach (Armor armor in armors)
				new FormFunctions(character).CreateArmorTreeNode(armor, tree, Menu("armor"), Menu("armor mod"),
					Menu("armor gear"));
			return tree;
		}

		internal static TreeView WeaponTree(Character character, params Weapon[] weapons)
		{
			TreeView tree = NewTree();
			foreach (Weapon weapon in weapons)
				new FormFunctions(character).CreateWeaponTreeNode(weapon, tree.Nodes[0], WeaponMenus());
			return tree;
		}

		internal static TreeView VehicleTree(Character character, Vehicle vehicle)
		{
			TreeView tree = NewTree();
			new FormFunctions(character).CreateVehicleTreeNode(vehicle, new FormVehicleTree(tree, Menu("vehicle"),
				Menu("location"), Menu("vehicle gear"), WeaponMenus()));
			return tree;
		}

		private static WeaponMenus WeaponMenus()
		{
			return new WeaponMenus(Menu("weapon"), Menu("weapon mod"), Menu("accessory"), Menu("accessory gear"));
		}

		private static TreeView NewTree()
		{
			return NewTree("root", "Locker");
		}

		internal static TreeView NewTree(params string[] groups)
		{
			TreeView tree = new TreeView();
			tree.Nodes.AddRange(groups.Select(group => NewGroup(group)).ToArray());
			return tree;
		}

		private static TreeNode NewGroup(string name, params string[] children)
		{
			return new TreeNode(name, children.Select(child => new TreeNode(child)).ToArray());
		}

		internal static ContextMenuStrip Menu(string name)
		{
			return new ContextMenuStrip { Name = name };
		}

		private Gear NewGear(string name, string notes = "", string location = "")
		{
			return Named(new Gear(_character) { Name = name, Notes = notes, Location = location }, name);
		}

		private Cyberware NewCyberware(string name, string notes = "")
		{
			return Named(new Cyberware(_character) { Name = name, Notes = notes }, name);
		}

		private Armor NewArmor(string name, string location, string notes = "")
		{
			return Named(new Armor(_character) { Name = name, Location = location, Notes = notes }, name);
		}

		private Weapon NewWeapon(string name, string category = "", string location = "", string notes = "")
		{
			return Named(
				new Weapon(_character) { Name = name, Category = category, Location = location, Notes = notes }, name);
		}

		private WeaponAccessory NewAccessory(string name, string notes = "")
		{
			return Named(new WeaponAccessory(_character) { Name = name, Notes = notes }, name);
		}

		private TreeNode AddProgram(TechProgram program, TreeView tree)
		{
			return _functions.CreateTechProgramTreeNode(program, tree, Menu("form"), Menu("option"));
		}

		private TechProgram NewProgram(string name, string category, string capacity, string notes = "")
		{
			return Named(
				new TechProgram(_character) { Name = name, Category = category, Capacity = capacity, Notes = notes }, name);
		}

		private Spell NewSpell(string name, string category, string notes = "")
		{
			return Named(new Spell(_character) { Name = name, Category = category, Notes = notes }, name);
		}

		// - the ids are new in every run, the pins name the object instead
		private T Named<T>(T item, string name)
		{
			_names.Add((string)typeof(T).GetProperty("InternalId").GetValue(item), name);
			return item;
		}

		private IEnumerable<string> Lines(TreeView tree)
		{
			return tree.Nodes.Cast<TreeNode>().SelectMany(Lines);
		}

		private IEnumerable<string> Lines(TreeNode node)
		{
			return new[] { Line(node) }
				.Concat(node.Nodes.Cast<TreeNode>().SelectMany(Lines).Select(line => "  " + line));
		}

		private string Line(TreeNode node)
		{
			string tag = node.Tag as string;
			return node.Text
				+ (tag == null ? "" : " #" + (_names.ContainsKey(tag) ? _names[tag] : tag))
				+ (node.ContextMenuStrip == null ? "" : " <" + node.ContextMenuStrip.Name + ">")
				+ (node.ForeColor.IsEmpty ? "" : " " + node.ForeColor.Name)
				+ (node.ToolTipText.Length == 0 ? "" : " '" + node.ToolTipText + "'")
				+ (node.IsExpanded ? " +" : "");
		}
	}
}
