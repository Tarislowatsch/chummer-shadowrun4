using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	// - every record of a data list, built through its real Create(), one element per record
	// - a fresh Character per record: an entry depends on its own record only
	// - hand-kept getters, as in GetterBaseline: a getter with a dialog stays out
	internal static class CreateBaseline
	{
		private static readonly UTF8Encoding NoBom = new UTF8Encoding(false);

		internal sealed class List
		{
			internal string Name;
			internal string File;
			internal string XPath;
			internal Func<XmlNode, Character, List<Weapon>, FormHost.Result, KeyValuePair<string, string>[]> Create;
		}

		private static List Of(string name, string file, string xpath,
			Func<XmlNode, Character, List<Weapon>, FormHost.Result, KeyValuePair<string, string>[]> create)
		{
			return new List { Name = name, File = file, XPath = xpath, Create = create };
		}

		private static KeyValuePair<string, string> Value(string getter, Func<object> read)
		{
			return GetterBaseline.Value(getter, read);
		}

		// - each record at the lowest rating its selection dialog offers
		// - the "Blades" value for gear is what frmTest passed
		internal static readonly List[] Lists =
		{
			Of("armor", "armor.xml", "/chummer/armors/armor", (node, character, weapons, run) =>
			{
				Armor armor = NewArmor(node, character, new TreeNode());
				return new[]
				{
					Value("TotalCost", () => armor.TotalCost), Value("TotalBallistic", () => armor.TotalBallistic),
					Value("TotalImpact", () => armor.TotalImpact), Value("TotalAvail", () => armor.TotalAvail),
					Value("CalculatedCapacity", () => armor.CalculatedCapacity),
				};
			}),
			Of("armor-mods", "armor.xml", "/chummer/mods/mod", (node, character, weapons, run) =>
			{
				ArmorMod mod = NewArmorMod(node, character, new TreeNode(), weapons, new List<TreeNode>());
				mod.Parent = ParentArmor(character);
				return new[]
				{
					Value("TotalCost", () => mod.TotalCost), Value("TotalAvail", () => mod.TotalAvail),
					Value("CalculatedCapacity", () => mod.CalculatedCapacity),
				};
			}),
			Of("bioware", "bioware.xml", "/chummer/biowares/bioware", (node, character, weapons, run) =>
				CreateCyberware(node, character, weapons, Improvement.ImprovementSource.Bioware)),
			Of("cyberware", "cyberware.xml", "/chummer/cyberwares/cyberware", (node, character, weapons, run) =>
				CreateCyberware(node, character, weapons, Improvement.ImprovementSource.Cyberware)),
			Of("gear", "gear.xml", "/chummer/gears/gear", CreateGear),
			Of("qualities", "qualities.xml", "/chummer/qualities/quality", (node, character, weapons, run) =>
			{
				Quality quality = NewQuality(node, character, QualitySource.Selected, new TreeNode(), weapons,
					new List<TreeNode>());
				return new[] { Value("BP", () => quality.BP), Value("Extra", () => quality.Extra) };
			}),
			Of("vehicles", "vehicles.xml", "/chummer/vehicles/vehicle", (node, character, weapons, run) =>
			{
				Vehicle vehicle = NewVehicle(node, character, new TreeNode());
				return new[]
				{
					Value("TotalCost", () => vehicle.TotalCost), Value("TotalAccel", () => vehicle.TotalAccel),
					Value("TotalArmor", () => vehicle.TotalArmor), Value("TotalBody", () => vehicle.TotalBody),
					Value("TotalHandling", () => vehicle.TotalHandling), Value("TotalSpeed", () => vehicle.TotalSpeed),
					Value("CalculatedAvail", () => vehicle.CalculatedAvail),
				};
			}),
			Of("vehicle-mods", "vehicles.xml", "/chummer/mods/mod", (node, character, weapons, run) =>
			{
				VehicleMod mod = NewVehicleMod(node, character, new TreeNode());
				return new[]
				{
					Value("TotalCost", () => mod.TotalCost), Value("TotalAvail", () => mod.TotalAvail),
					Value("CalculatedSlots", () => mod.CalculatedSlots),
				};
			}),
			Of("weapons", "weapons.xml", "/chummer/weapons/weapon", (node, character, weapons, run) =>
			{
				Weapon weapon = NewWeapon(node, character, new TreeNode());
				return new[]
				{
					Value("TotalCost", () => weapon.TotalCost), Value("TotalAP", () => weapon.TotalAP),
					Value("TotalAvail", () => weapon.TotalAvail), Value("TotalRC", () => weapon.TotalRC),
					Value("TotalReach", () => weapon.TotalReach),
					Value("CalculatedAmmo", () => weapon.CalculatedAmmo()),
					Value("CalculatedConcealability", () => weapon.CalculatedConcealability()),
					Value("CalculatedDamage", () => weapon.CalculatedDamage()),
				};
			}),
			Of("weapon-accessories", "weapons.xml", "/chummer/accessories/accessory", (node, character, weapons, run) =>
			{
				WeaponAccessory accessory = NewWeaponAccessory(node, character, new TreeNode());
				accessory.Parent = ParentWeapon(character);
				return new[]
				{
					Value("TotalCost", () => accessory.TotalCost), Value("TotalAvail", () => accessory.TotalAvail),
				};
			}),
			Of("weapon-mods", "weapons.xml", "/chummer/mods/mod", (node, character, weapons, run) =>
			{
				WeaponMod mod = NewWeaponMod(node, character, new TreeNode());
				mod.Parent = ParentWeapon(character);
				return new[] { Value("TotalCost", () => mod.TotalCost), Value("TotalAvail", () => mod.TotalAvail) };
			}),
			Of("metatypes", "metatypes.xml", "/chummer/metatypes/metatype", (node, character, weapons, run) =>
				SelectMetatype("metatypes.xml", node, character, run)),
			// - three parts, each well below the hang timeout: a critter takes about half a second
			Critters("critters-mundane", "category = 'Mundane Critters'"),
			Critters("critters-paranormal", "category = 'Paranormal Critters'"),
			Critters("critters", "category != 'Mundane Critters' and category != 'Paranormal Critters'"),
		};

		private static List Critters(string name, string condition)
		{
			return Of(name, "critters.xml", "/chummer/metatypes/metatype[" + condition + "]",
				(node, character, weapons, run) => SelectMetatype("critters.xml", node, character, run));
		}

		private static readonly string[] AttributeNames =
			{ "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "INI", "MAG", "RES", "EDG", "ESS" };

		// - the real form: frmTest kept a copy of MetatypeSelected that has since drifted
		// - the record's own book: the default list hides most critters from the form
		// - Force stays at the form's minimum of 1, as in frmTest
		private static KeyValuePair<string, string>[] SelectMetatype(string file, XmlNode node, Character character,
			FormHost.Result run)
		{
			List<string> books = character.Options.BookLinq();
			if (!books.Contains(node["source"].InnerText))
				books.Add(node["source"].InnerText);
			string name = node["name"].InnerText;
			using (QuietMetatype form = new QuietMetatype(character))
			{
				form.XmlFile = file;
				FormHost.ShowQuietly(form, run);
				FormHost.ControlField<ComboBox>(form, "cboCategory").SelectedValue = node["category"].InnerText;
				ListBox metatypes = FormHost.ControlField<ListBox>(form, "lstMetatypes");
				metatypes.SelectedValue = name;
				if ((string)metatypes.SelectedValue != name)
					throw new InvalidOperationException(name + " is not in the form's list.");
				FormHost.Click(form, "cmdOK_Click");
			}
			return new[]
			{
				Value("MetatypeBP", () => character.MetatypeBP), Value("Movement", () => character.Movement),
				Value("MAGEnabled", () => character.MAGEnabled), Value("RESEnabled", () => character.RESEnabled),
				Value("CritterEnabled", () => character.CritterEnabled),
			}.Concat(AttributeNames.Select(code => Value(code, () => Limits(character.GetAttribute(code))))).ToArray();
		}

		private static string Limits(Attribute attribute)
		{
			return attribute.MetatypeMinimum + "/" + attribute.MetatypeMaximum + " ("
				+ attribute.MetatypeAugmentedMaximum + ") " + attribute.Value;
		}

		private sealed class QuietMetatype : frmMetatype
		{
			public QuietMetatype(Character character) : base(character) { }
			protected override bool ShowWithoutActivation => true;
		}

		// - mod and accessory costs refer to their carrier: the app never builds one without it
		// - one fixed, ordinary carrier of each kind
		private static Weapon ParentWeapon(Character character)
		{
			return NewWeapon(Record("weapons", "Ares Predator IV"), character, new TreeNode());
		}

		private static Armor ParentArmor(Character character)
		{
			return NewArmor(Record("armor", "Armor Jacket"), character, new TreeNode());
		}

		internal static XmlNode Record(string list, string name)
		{
			return Records(Named(list)).Cast<XmlNode>().Single(node => node["name"].InnerText == name);
		}

		internal static List Named(string name)
		{
			return Lists.Single(list => list.Name == name);
		}

		private static XmlNodeList Records(List list)
		{
			return XmlManager.Instance.Load(list.File).SelectNodes(list.XPath);
		}

		internal static Armor NewArmor(XmlNode node, Character character, TreeNode treeNode,
			ContextMenuStrip modMenu = null)
		{
			Armor armor = new Armor(character);
			armor.Create(node, treeNode, modMenu);
			return armor;
		}

		internal static ArmorMod NewArmorMod(XmlNode node, Character character, TreeNode treeNode,
			List<Weapon> weapons, List<TreeNode> weaponNodes)
		{
			ArmorMod mod = new ArmorMod(character);
			mod.Create(node, treeNode, 1, weapons, weaponNodes);
			return mod;
		}

		internal static Quality NewQuality(XmlNode node, Character character, QualitySource source,
			TreeNode treeNode, List<Weapon> weapons, List<TreeNode> weaponNodes)
		{
			Quality quality = new Quality(character);
			quality.Create(node, character, source, treeNode, weapons, weaponNodes);
			return quality;
		}

		internal static Vehicle NewVehicle(XmlNode node, Character character, TreeNode treeNode,
			ContextMenuStrip menu = null, ContextMenuStrip gearMenu = null, ContextMenuStrip weaponMenu = null,
			ContextMenuStrip accessoryMenu = null, ContextMenuStrip weaponModMenu = null)
		{
			Vehicle vehicle = new Vehicle(character);
			vehicle.Create(node, treeNode, menu, gearMenu, weaponMenu, accessoryMenu, weaponModMenu);
			return vehicle;
		}

		internal static VehicleMod NewVehicleMod(XmlNode node, Character character, TreeNode treeNode)
		{
			VehicleMod mod = new VehicleMod(character);
			mod.Create(node, treeNode, LowestRating(node, anyRatingIsRated: false, readsMinRating: false));
			return mod;
		}

		internal static Weapon NewWeapon(XmlNode node, Character character, TreeNode treeNode,
			ContextMenuStrip menu = null, ContextMenuStrip accessoryMenu = null, ContextMenuStrip modMenu = null)
		{
			Weapon weapon = new Weapon(character);
			weapon.Create(node, character, treeNode, menu, accessoryMenu, modMenu);
			return weapon;
		}

		internal static WeaponAccessory NewWeaponAccessory(XmlNode node, Character character, TreeNode treeNode)
		{
			WeaponAccessory accessory = new WeaponAccessory(character);
			accessory.Create(node, treeNode, "");
			return accessory;
		}

		internal static WeaponMod NewWeaponMod(XmlNode node, Character character, TreeNode treeNode)
		{
			WeaponMod mod = new WeaponMod(character);
			mod.Create(node, treeNode);
			return mod;
		}

		private static KeyValuePair<string, string>[] CreateCyberware(XmlNode node, Character character,
			List<Weapon> weapons, Improvement.ImprovementSource source)
		{
			Cyberware cyberware = NewCyberware(node, character, source, new TreeNode(), weapons, new List<TreeNode>());
			return new[]
			{
				Value("TotalCost", () => cyberware.TotalCost), Value("TotalAvail", () => cyberware.TotalAvail),
				Value("TotalAgility", () => cyberware.TotalAgility), Value("TotalBody", () => cyberware.TotalBody),
				Value("TotalStrength", () => cyberware.TotalStrength),
				Value("CalculatedCapacity", () => cyberware.CalculatedCapacity),
				Value("CalculatedESS", () => cyberware.CalculatedESS),
			};
		}

		internal static Cyberware NewCyberware(XmlNode node, Character character,
			Improvement.ImprovementSource source, TreeNode treeNode, List<Weapon> weapons, List<TreeNode> weaponNodes)
		{
			Cyberware cyberware = new Cyberware(character);
			cyberware.Create(node, character, GlobalOptions.CyberwareGrades.GetGrade("Standard"), source,
				LowestRating(node, anyRatingIsRated: true, readsMinRating: true), treeNode, weapons, weaponNodes);
			return cyberware;
		}

		// - cyberware counts any <rating> as rated, even 0: its dialog then clamps to 1
		// - frmSelectVehicleMod ignores minrating
		// - armor mods stay at 1: their dialog's minimum is fixed in the designer
		private static int LowestRating(XmlNode node, bool anyRatingIsRated, bool readsMinRating)
		{
			XmlNode rating = node["rating"];
			bool rated = rating != null
				&& (anyRatingIsRated || rating.InnerText == "qty" || Convert.ToInt32(rating.InnerText) > 0);
			if (!rated)
				return 0;
			XmlNode minimum = readsMinRating ? node["minrating"] : null;
			return minimum == null ? 1 : Convert.ToInt32(minimum.InnerText);
		}

		private static KeyValuePair<string, string>[] CreateGear(XmlNode node, Character character,
			List<Weapon> weapons, FormHost.Result run)
		{
			Gear gear = NewGear(node, character, new TreeNode(), weapons, new List<TreeNode>());
			return new[]
			{
				Value("Class", () => gear.GetType().Name), Value("TotalCost", () => gear.TotalCost),
				Value("TotalAvail", () => gear.TotalAvail()),
				Value("CalculatedCapacity", () => gear.CalculatedCapacity),
				Value("CalculatedArmorCapacity", () => gear.CalculatedArmorCapacity),
				Value("CalculatedCost", () => gear.CalculatedCost),
			};
		}

		// The class follows the category, as in frmCreate's gear selection.
		internal static Gear NewGear(XmlNode node, Character character, TreeNode treeNode,
			List<Weapon> weapons, List<TreeNode> weaponNodes)
		{
			int rating = LowestRating(node, anyRatingIsRated: false, readsMinRating: true);
			switch (node["category"].InnerText)
			{
				case "Commlink":
				case "Commlink Upgrade":
					Commlink commlink = new Commlink(character);
					commlink.Create(node, character, treeNode, rating);
					return commlink;
				case "Commlink Operating System":
				case "Commlink Operating System Upgrade":
					OperatingSystem system = new OperatingSystem(character);
					system.Create(node, character, treeNode, rating);
					return system;
				default:
					Gear gear = new Gear(character);
					gear.Create(node, character, treeNode, rating, weapons, weaponNodes, "Blades");
					return gear;
			}
		}

		// - runs on the FormHost thread: the dialogs of a record are read off its result
		// - Create throwing is written, not rethrown: one broken record must not hide the rest
		internal static string Of(List list, FormHost.Result result)
		{
			using (MemoryStream stream = new MemoryStream())
			{
				XmlTextWriter writer = new XmlTextWriter(stream, NoBom);
				writer.WriteStartDocument();
				writer.WriteStartElement("create");
				writer.WriteAttributeString("list", list.File + " " + list.XPath);
				foreach (XmlNode node in Records(list))
					Write(writer, list, node, result);
				writer.WriteEndElement();
				writer.WriteEndDocument();
				writer.Flush();
				return NoBom.GetString(stream.ToArray());
			}
		}

		private static void Write(XmlTextWriter writer, List list, XmlNode node, FormHost.Result result)
		{
			Character character = new Character();
			List<Weapon> weapons = new List<Weapon>();
			int dialogsBefore = result.DialogTitles.Length;
			writer.WriteStartElement("record");
			writer.WriteAttributeString("name", node["name"].InnerText);
			KeyValuePair<string, string>[] values;
			try
			{
				values = list.Create(node, character, weapons, result);
			}
			catch (Exception e)
			{
				values = new[] { new KeyValuePair<string, string>("Create", "throws " + e.GetType().Name) };
			}
			foreach (KeyValuePair<string, string> value in values)
				writer.WriteAttributeString(value.Key, value.Value);
			foreach (string title in result.DialogTitles.Skip(dialogsBefore))
				writer.WriteElementString("dialog", title);
			foreach (Weapon weapon in weapons)
				writer.WriteElementString("weapon", weapon.Name);
			WriteCharacter(writer, character);
			foreach (Improvement improvement in character.Improvements)
				Write(writer, improvement);
			writer.WriteEndElement();
		}

		// An item's Create leaves these lists empty: a metatype fills them.
		private static void WriteCharacter(XmlTextWriter writer, Character character)
		{
			foreach (Quality quality in character.Qualities)
				Child(writer, "quality", "name", quality.Name, "extra", quality.Extra);
			foreach (CritterPower power in character.CritterPowers)
				Child(writer, "power", "name", power.Name, "extra", power.Extra);
			foreach (SkillGroup group in character.SkillGroups.Where(group => group.Rating > 0))
				Child(writer, "skillgroup", "name", group.Name, "rating", group.Rating.ToString());
			foreach (Skill skill in character.Skills.Where(skill => skill.Rating > 0))
				Child(writer, "skill", "name", skill.Name, "rating", skill.Rating.ToString(),
					"spec", skill.Specialization);
			foreach (TechProgram program in character.TechPrograms)
				Child(writer, "complexform", "name", program.Name, "rating", program.Rating.ToString());
			foreach (Gear gear in character.Gear)
				Child(writer, "gear", "name", gear.Name, "rating", gear.Rating.ToString(), "extra", gear.Extra);
			foreach (Weapon weapon in character.Weapons)
				Child(writer, "naturalweapon", "name", weapon.Name);
		}

		private static void Child(XmlTextWriter writer, string element, params string[] attributes)
		{
			writer.WriteStartElement(element);
			for (int i = 0; i < attributes.Length; i += 2)
				writer.WriteAttributeString(attributes[i], attributes[i + 1]);
			writer.WriteEndElement();
		}

		// SourceName is left out: for items it is the new object's GUID.
		private static void Write(XmlTextWriter writer, Improvement improvement)
		{
			writer.WriteStartElement("improvement");
			writer.WriteAttributeString("type", improvement.ImproveType.ToString());
			writer.WriteAttributeString("source", improvement.ImproveSource.ToString());
			writer.WriteAttributeString("name", improvement.ImprovedName);
			writer.WriteAttributeString("value", improvement.Value.ToString());
			writer.WriteAttributeString("rating", improvement.Rating.ToString());
			writer.WriteAttributeString("min", improvement.Minimum.ToString());
			writer.WriteAttributeString("max", improvement.Maximum.ToString());
			writer.WriteAttributeString("aug", improvement.Augmented.ToString());
			writer.WriteAttributeString("augmax", improvement.AugmentedMaximum.ToString());
			writer.WriteAttributeString("exclude", improvement.Exclude);
			writer.WriteAttributeString("unique", improvement.UniqueName);
			writer.WriteAttributeString("addtorating", improvement.AddToRating.ToString());
			writer.WriteEndElement();
		}
	}
}
