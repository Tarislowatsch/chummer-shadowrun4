using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	internal static class ProbeObjects
	{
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
	}
}
