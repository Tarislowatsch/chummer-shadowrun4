using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	internal static class ProbeObjects
	{
		// Uses these books on top of the default ones.
		internal static Character NewCharacter(string metatype, string category, params string[] books)
		{
			Character character = new Character { Metatype = metatype, MetatypeCategory = category };
			character.ESS.MetatypeMaximum = 6;
			character.Options.Books.AddRange(books.Except(character.Options.Books).ToArray());
			return character;
		}

		// An entry of a data file, by its name.
		internal static XmlNode Data(string file, string path, string name)
		{
			return XmlManager.Instance.Load(file).SelectSingleNode(path + "[name = \"" + name + "\"]");
		}

		internal static Gear NewGear(Character character, XmlNode node, string forced = "")
		{
			Gear gear = new Gear(character);
			gear.Create(node, character, 0, new List<Weapon>(), forced);
			return gear;
		}

		// With weapons given, the gear brings one named after it.
		internal static Gear NewGear(Character character, string name, ICollection<Weapon> weapons)
		{
			Gear gear = new Gear(character) { Name = name };
			if (weapons != null)
			{
				Weapon weapon = new Weapon(character) { Name = name + " weapon" };
				weapons.Add(weapon);
				gear.WeaponID = weapon.InternalId;
			}
			return gear;
		}

		// Equipment with every field the forms read, added to the holder.
		internal static Gear AddPlainGear(Character character, string name, int quantity, List<Gear> holder)
		{
			Gear gear = new Gear(character) { Name = name, Category = "Tools", Avail = "0", Cost = "0", Capacity = "0", Quantity = quantity };
			holder.Add(gear);
			return gear;
		}

		internal static Weapon PlainWeapon(Character character, string name, string category, string ammo = "1", string mode = "SS")
		{
			return new Weapon(character) { Name = name, Category = category, Avail = "0", RC = "0", AP = "0", Damage = "1P", Ammo = ammo, Mode = mode };
		}

		internal static Gear AddAmmo(Character character, XmlNode bonus, string name = "Ammo")
		{
			Gear ammo = new Gear(character) { Name = name, WeaponBonus = bonus };
			character.Gear.Add(ammo);
			return ammo;
		}

		internal static void AddMod(Weapon weapon, string name)
		{
			WeaponMod mod = new WeaponMod(new Character()) { Parent = weapon };
			mod.Create(Data("weapons.xml", "/chummer/mods/mod", name));
			weapon.WeaponMods.Add(mod);
		}

		internal static Vehicle AddPlainVehicle(Character character, string name, params string[] mods)
		{
			Vehicle vehicle = new Vehicle(character) { Name = name, Avail = "0", Cost = "0", Accel = "0/0" };
			vehicle.Mods.AddRange(mods.Select(mod => new VehicleMod(character) { Name = mod, Avail = "0", Cost = "0" }));
			character.Vehicles.Add(vehicle);
			return vehicle;
		}

		// The book with the plugins of programs.
		internal static void EnableUnwired(Character character)
		{
			if (!character.Options.Books.Contains("UN"))
				character.Options.Books.Add("UN");
		}

		// - pass an object's Save, e.g. Saved(weapon.Save)
		internal static XmlDocument Saved(Action<XmlTextWriter> save)
		{
			StringBuilder text = new StringBuilder();
			using (XmlTextWriter writer = new XmlTextWriter(new StringWriter(text)))
				save(writer);
			XmlDocument document = new XmlDocument();
			document.LoadXml(text.ToString());
			return document;
		}

		internal static XmlNode Printed(Weapon weapon)
		{
			return Saved(writer => weapon.Print(writer, "")).DocumentElement;
		}

		internal static XmlNode Bonus(string content)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml("<bonus>" + content + "</bonus>");
			return document.DocumentElement;
		}

		// Without a value the field is missing.
		internal static void SetField(XmlNode node, string name, string value)
		{
			if (node[name] != null)
				node.RemoveChild(node[name]);
			if (value != null)
				node.AppendChild(node.OwnerDocument.CreateElement(name)).InnerText = value;
		}

		internal static Weapon NewWeapon(Character character, XmlNode node, bool createChildren = false)
		{
			Weapon weapon = new Weapon(character);
			weapon.Create(node, createChildren);
			return weapon;
		}

		// Value feeds ValueOf, Augmented times Rating feeds the attribute.
		internal static Improvement NewImprovement(Improvement.ImprovementType type, string improvedName,
			string unique, int value, Improvement.ImprovementSource source, string sourceName, bool custom)
		{
			Improvement improvement = new Improvement();
			improvement.ImproveType = type;
			improvement.ImproveSource = source;
			improvement.ImprovedName = improvedName;
			improvement.SourceName = sourceName;
			improvement.UniqueName = unique;
			improvement.Value = value;
			improvement.Augmented = value;
			improvement.Custom = custom;
			return improvement;
		}

		internal static Skill NewSkill(Character character, string name, string attribute, bool exotic, int rating, string spec)
		{
			return new Skill(character)
			{
				Name = name,
				Attribute = attribute,
				ExoticSkill = exotic,
				Rating = rating,
				Specialization = spec,
			};
		}

		internal static string[] ImprovementLines(Character character)
		{
			return character.Improvements.Select(improvement => string.Join("|",
					improvement.ImproveSource, improvement.SourceName, improvement.ImproveType,
					improvement.ImprovedName, improvement.Value, improvement.Rating,
					improvement.Minimum, improvement.Maximum, improvement.Augmented,
					improvement.AugmentedMaximum))
				.OrderBy(line => line, StringComparer.Ordinal).ToArray();
		}
	}
}
