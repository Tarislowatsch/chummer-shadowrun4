using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - Weapon picks the exotic skill by an English spec: a literal for two categories, else its name
	// - this pins which stored spec finds the skill
	[Collection(AppHost.Collection)]
	public class LiteralSpecTests
	{
		private static readonly string[] Languages = { "en-us", "de", "fr", "jp" };

		// "language | category, spec as stored" -> dice pool | tooltip, read off the running code
		private static readonly IReadOnlyDictionary<string, string> PinnedPools =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de | Flamethrowers, Flamethrowers", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Flamethrowers, Flammenwerfer", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Flamethrowers, Laser", "0 | Exotische Fernkampfwaffe (0)" },
				{ "de | Flamethrowers, Laser then Flammenwerfer", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Grapple Gun, Enterhakenkanone", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Grapple Gun, Grapple Gun", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Grapple Gun, Other", "0 | Exotische Fernkampfwaffe (0)" },
				{ "de | Monofilament Whip, Monofilament Whip", "4 | Exotische Nahkampfwaffe (4)" },
				{ "de | Monofilament Whip, Monofilamentpeitsche", "4 | Exotische Nahkampfwaffe (4)" },
				{ "de | Monofilament Whip, Other", "0 | Exotische Nahkampfwaffe (0)" },
				{ "de | Parashield Dart Pistol, Other", "0 | Exotische Fernkampfwaffe (0)" },
				{ "de | Parashield Dart Pistol, Parashield Dart Pistol", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Laser Weapons, Flammenwerfer", "0 | Exotische Fernkampfwaffe (0)" },
				{ "de | Laser Weapons, Flammenwerfer then Laser", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Laser Weapons, Laser", "5 | Exotische Fernkampfwaffe (5)" },
				{ "de | Laser Weapons, Laser Weapons", "5 | Exotische Fernkampfwaffe (5)" },
				{ "en-us | Flamethrowers, Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Flamethrowers, Laser Weapons", "0 | Exotic Ranged Weapon (0)" },
				{ "en-us | Flamethrowers, Laser Weapons then Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Grapple Gun, Grapple Gun", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Grapple Gun, Other", "0 | Exotic Ranged Weapon (0)" },
				{ "en-us | Monofilament Whip, Monofilament Whip", "4 | Exotic Melee Weapon (4)" },
				{ "en-us | Monofilament Whip, Other", "0 | Exotic Melee Weapon (0)" },
				{ "en-us | Parashield Dart Pistol, Other", "0 | Exotic Ranged Weapon (0)" },
				{ "en-us | Parashield Dart Pistol, Parashield Dart Pistol", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Laser Weapons, Flamethrowers", "0 | Exotic Ranged Weapon (0)" },
				{ "en-us | Laser Weapons, Flamethrowers then Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Laser Weapons, Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "fr | Flamethrowers, Flamethrowers", "5 | Arme à distance exotique (5)" },
				{ "fr | Flamethrowers, Laser Weapons", "0 | Arme à distance exotique (0)" },
				{ "fr | Flamethrowers, Laser Weapons then Flamethrowers", "5 | Arme à distance exotique (5)" },
				{ "fr | Grapple Gun, Grapple Gun", "5 | Arme à distance exotique (5)" },
				{ "fr | Grapple Gun, Lance-grappin", "5 | Arme à distance exotique (5)" },
				{ "fr | Grapple Gun, Other", "0 | Arme à distance exotique (0)" },
				{ "fr | Monofilament Whip, Fouet Monofilament", "4 | Arme de mêlée exotique (4)" },
				{ "fr | Monofilament Whip, Monofilament Whip", "4 | Arme de mêlée exotique (4)" },
				{ "fr | Monofilament Whip, Other", "0 | Arme de mêlée exotique (0)" },
				{ "fr | Parashield Dart Pistol, Other", "0 | Arme à distance exotique (0)" },
				{ "fr | Parashield Dart Pistol, Parashield Dart Pistol", "5 | Arme à distance exotique (5)" },
				{ "fr | Parashield Dart Pistol, Pistolet à Fléchettes Parashield", "5 | Arme à distance exotique (5)" },
				{ "fr | Laser Weapons, Flamethrowers", "0 | Arme à distance exotique (0)" },
				{ "fr | Laser Weapons, Flamethrowers then Laser Weapons", "5 | Arme à distance exotique (5)" },
				{ "fr | Laser Weapons, Laser Weapons", "5 | Arme à distance exotique (5)" },
				{ "jp | Flamethrowers, Flamethrowers", "5 | 特殊射撃武器 (5)" },
				{ "jp | Flamethrowers, Laser Weapons", "0 | 特殊射撃武器 (0)" },
				{ "jp | Flamethrowers, Laser Weapons then Flamethrowers", "5 | 特殊射撃武器 (5)" },
				{ "jp | Grapple Gun, Grapple Gun", "5 | 特殊射撃武器 (5)" },
				{ "jp | Grapple Gun, Other", "0 | 特殊射撃武器 (0)" },
				{ "jp | Grapple Gun, グラップル・ガン", "5 | 特殊射撃武器 (5)" },
				{ "jp | Monofilament Whip, Monofilament Whip", "4 | 特殊近接武器 (4)" },
				{ "jp | Monofilament Whip, Other", "0 | 特殊近接武器 (0)" },
				{ "jp | Monofilament Whip, モノフィラメント・ウィップ", "4 | 特殊近接武器 (4)" },
				{ "jp | Parashield Dart Pistol, Other", "0 | 特殊射撃武器 (0)" },
				{ "jp | Parashield Dart Pistol, Parashield Dart Pistol", "5 | 特殊射撃武器 (5)" },
				{ "jp | Parashield Dart Pistol, パラシールド・ダート・ピストル", "5 | 特殊射撃武器 (5)" },
				{ "jp | Laser Weapons, Flamethrowers", "0 | 特殊射撃武器 (0)" },
				{ "jp | Laser Weapons, Flamethrowers then Laser Weapons", "5 | 特殊射撃武器 (5)" },
				{ "jp | Laser Weapons, Laser Weapons", "5 | 特殊射撃武器 (5)" },
			};

		[Fact]
		public void DicePoolFindsTheSkillInEveryLanguage()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (string language in Languages)
			{
				foreach (string line in TranslatedLoad.InLanguage<Probe>(language, probe => probe.Pools()))
				{
					int split = line.IndexOf(" -> ", StringComparison.Ordinal);
					actual[language + " | " + line.Substring(0, split)] = line.Substring(split + 4);
				}
			}

			PinnedLines.AssertEqual("Dice pools differ from the pin", PinnedPools, actual);
		}

		public sealed class Probe : LanguageWorker
		{
			private const string Skill = "Exotic Ranged Weapon";

			private static readonly string[] Categories = { "Flamethrowers", "Laser Weapons" };

			// Two weapons with an exotic category, one with a useskill.
			private static readonly string[] Named = { "Grapple Gun", "Monofilament Whip", "Parashield Dart Pistol" };

			public string[] Pools()
			{
				XmlDocument weapons = XmlManager.Instance.Load("weapons.xml");
				XmlNode skill = XmlManager.Instance.Load("skills.xml")
					.SelectSingleNode("/chummer/skills/skill[name = \"" + Skill + "\"]");
				string[] shown = Categories
					.Select(category => skill.SelectSingleNode("specs/spec[. = \"" + category + "\"]").Attributes["translate"]?.Value ?? category)
					.ToArray();
				List<string> pools = new List<string>();
				for (int i = 0; i < Categories.Length; i++)
				{
					// The other category's spec must not find the skill.
					string[] stored = { Categories[i], shown[i], shown[1 - i] };
					foreach (string spec in stored.Distinct(StringComparer.Ordinal))
						pools.Add(Categories[i] + ", " + spec + " -> " + Pool(weapons, Categories[i], spec));

					// A mismatching skill first: the second must match the translation looked up for the first.
					pools.Add(Categories[i] + ", " + shown[1 - i] + " then " + shown[i] + " -> "
						+ Pool(weapons, Categories[i], shown[1 - i], shown[i]));
				}

				foreach (string name in Named)
				{
					XmlNode node = weapons.SelectSingleNode("/chummer/weapons/weapon[name = \"" + name + "\"]");
					string[] stored = { name, node["translate"]?.InnerText ?? name, "Other" };
					foreach (string spec in stored.Distinct(StringComparer.Ordinal))
						pools.Add(name + ", " + spec + " -> " + Pool(node, spec));
				}

				return pools.ToArray();
			}

			private static string Pool(XmlDocument weapons, string category, params string[] specs)
			{
				return Pool(weapons.SelectSingleNode("/chummer/weapons/weapon[category = \"" + category + "\"]"), specs);
			}

			private static string Pool(XmlNode node, params string[] specs)
			{
				Character character = new Character();
				foreach (string spec in specs)
				{
					character.Skills.Add(ProbeObjects.NewSkill(character, Skill, "AGI", true, 4, spec));
					character.Skills.Add(ProbeObjects.NewSkill(character, "Exotic Melee Weapon", "AGI", true, 3, spec));
				}

				Weapon weapon = ProbeObjects.NewWeapon(character, node);
				return weapon.DicePool + " | " + weapon.DicePoolTooltip;
			}
		}
	}
}
