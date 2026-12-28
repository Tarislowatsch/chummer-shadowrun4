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
					+ "<excludeattribute>BOD</excludeattribute><min>1</min><val>Rating</val><max>3</max><aug>4</aug>"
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
				{ "skill", new Prompt("<selectskill><val>Rating</val><max>1</max><applytorating>yes</applytorating></selectskill>",
					"cboSkill", "Pistols", "Con") },
				{ "skill, exotic", new Prompt("<selectskill skillcategory=\"Combat Active\"><val>1</val><max>3</max></selectskill>",
					"cboSkill", "Exotic Melee Weapon (Whip)", "Exotic Melee Weapon (Whip)") },
				{ "skill of a group", new Prompt("<selectskill skillgroup=\"Influence\"><val>1</val></selectskill>",
					"cboSkill", "Leadership", "Con") },
				{ "skill outside categories", new Prompt("<selectskill excludecategory=\"Combat Active,Magical Active,Resonance Active,"
					+ "Physical Active,Technical Active,Vehicle Active\"><max>1</max><applytorating>no</applytorating></selectskill>",
					"cboSkill", "Leadership", "Con") },
				{ "skill of a list", new Prompt("<selectskill limittoskill=\"Con, Pistols\"><val>1</val></selectskill>",
					"cboSkill", "Pistols", "Con") },
				{ "skill group", new Prompt("<selectskillgroup><bonus>Rating</bonus></selectskillgroup>",
					"cboSkillGroup", "Influence", "Stealth") },
				{ "skill group outside categories", new Prompt("<selectskillgroup excludecategory=\"Combat Active,Social Active\">"
					+ "<bonus>1</bonus><applytorating>yes</applytorating></selectskillgroup>", "cboSkillGroup", "Stealth", "Influence") },
				{ "spell", new Prompt("<selectspell />", "treSpells", "Heal", "Fireball") },
				{ "spell of a category", new Prompt("<selectspell category=\"Health\" />", "treSpells", "Heal", "Fireball") },
				{ "side", new Prompt("<selectside />", "cboSide", "Right", "Right") },
			};

		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "attribute | answered", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [AGI, REA, STR, CHA, INT, LOG, WIL, MAG, RES] -> 'MAG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'MAG' once from 'pin (MAG)' 0/1/1/3/2/4" },
				{ "attribute | answered, not in the name", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [AGI, REA, STR, CHA, INT, LOG, WIL, MAG, RES] -> 'MAG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'MAG' once from 'pin' 0/1/1/3/2/4" },
				{ "attribute | cancelled", "frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [AGI, REA, STR, CHA, INT, LOG, WIL, MAG, RES] -> (cancelled), no tab" },
				{ "attribute | forced", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG] -> 'LOG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'LOG' once from 'pin (LOG)' 0/1/1/3/2/4" },
				{ "attribute | in a vehicle", "nothing asked -> ''" },
				{ "attribute | limited", "hidden frmSelectAttribute 'Choose an Attribute for Friendly to affect.' [LOG] -> 'LOG'; tab from 'pin' 0/0/0/0/0/0; Attribute 'LOG' once from 'pin (LOG)' 0/1/1/3/2/4" },
				{ "attribute | without a name", "frmSelectAttribute 'Choose an Attribute to affect.' [AGI, REA, STR, CHA, INT, LOG, WIL, MAG, RES] -> (cancelled), no tab" },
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
				{ "side | answered", "frmSelectSide 'Select a side to install Friendly on.' [Left, Right] -> 'Right'; tab from 'pin' 0/0/0/0/0/0" },
				{ "side | answered, not in the name", "frmSelectSide 'Select a side to install Friendly on.' [Left, Right] -> 'Right'; tab from 'pin' 0/0/0/0/0/0" },
				{ "side | cancelled", "frmSelectSide 'Select a side to install Friendly on.' [Left, Right] -> (cancelled), no tab" },
				{ "side | forced", "nothing asked -> 'Right'; tab from 'pin' 0/0/0/0/0/0" },
				{ "side | in a vehicle", "nothing asked -> ''" },
				{ "side | limited", "frmSelectSide 'Select a side to install Friendly on.' [Left, Right] -> (cancelled), no tab" },
				{ "skill group outside categories | answered", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [11 from Animal Husbandry] -> 'Stealth'; tab from 'pin' 0/0/0/0/0/0; SkillGroup 'Stealth' once from 'pin' 1/1/0/0/0/0 outside 2 to rating" },
				{ "skill group outside categories | answered, not in the name", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [11 from Animal Husbandry] -> 'Stealth'; tab from 'pin' 0/0/0/0/0/0; SkillGroup 'Stealth' once from 'pin' 1/1/0/0/0/0 outside 2 to rating" },
				{ "skill group outside categories | cancelled", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [11 from Animal Husbandry] -> (cancelled), no tab" },
				{ "skill group outside categories | forced", "hidden frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [Influence] -> 'Influence'; tab from 'pin' 0/0/0/0/0/0; SkillGroup 'Influence' once from 'pin' 1/1/0/0/0/0 outside 2 to rating" },
				{ "skill group outside categories | in a vehicle", "nothing asked -> ''" },
				{ "skill group outside categories | limited", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [11 from Animal Husbandry] -> (cancelled), no tab" },
				{ "skill group | answered", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [14 from Animal Husbandry] -> 'Influence'; tab from 'pin' 0/0/0/0/0/0; SkillGroup 'Influence' once from 'pin' 2/1/0/0/0/0" },
				{ "skill group | answered, not in the name", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [14 from Animal Husbandry] -> 'Influence'; tab from 'pin' 0/0/0/0/0/0; SkillGroup 'Influence' once from 'pin' 2/1/0/0/0/0" },
				{ "skill group | cancelled", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [14 from Animal Husbandry] -> (cancelled), no tab" },
				{ "skill group | forced", "hidden frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [Stealth] -> 'Stealth'; tab from 'pin' 0/0/0/0/0/0; SkillGroup 'Stealth' once from 'pin' 2/1/0/0/0/0" },
				{ "skill group | in a vehicle", "nothing asked -> ''" },
				{ "skill group | limited", "frmSelectSkillGroup 'Choose a Skill Group for Friendly to affect.' [14 from Animal Husbandry] -> (cancelled), no tab" },
				{ "skill group | without a name", "frmSelectSkillGroup 'Choose a Skill Group to affect.' [14 from Animal Husbandry] -> (cancelled), no tab" },
				{ "skill of a group | answered", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Leadership, Negotiation] -> 'Leadership'; tab from 'pin' 0/0/0/0/0/0; Skill 'Leadership' once from 'pin (Leadership)' 1/1/0/0/0/0" },
				{ "skill of a group | answered, not in the name", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Leadership, Negotiation] -> 'Leadership'; tab from 'pin' 0/0/0/0/0/0; Skill 'Leadership' once from 'pin' 1/1/0/0/0/0" },
				{ "skill of a group | cancelled", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Leadership, Negotiation] -> (cancelled), no tab" },
				{ "skill of a group | forced", "hidden frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con] -> 'Con'; tab from 'pin' 0/0/0/0/0/0; Skill 'Con' once from 'pin (Con)' 1/1/0/0/0/0" },
				{ "skill of a group | in a vehicle", "nothing asked -> ''" },
				{ "skill of a group | limited", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Leadership, Negotiation] -> (cancelled), no tab" },
				{ "skill of a list | answered", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Pistols] -> 'Pistols'; tab from 'pin' 0/0/0/0/0/0; Skill 'Pistols' once from 'pin (Pistols)' 1/1/0/0/0/0" },
				{ "skill of a list | answered, not in the name", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Pistols] -> 'Pistols'; tab from 'pin' 0/0/0/0/0/0; Skill 'Pistols' once from 'pin' 1/1/0/0/0/0" },
				{ "skill of a list | cancelled", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Pistols] -> (cancelled), no tab" },
				{ "skill of a list | forced", "hidden frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con] -> 'Con'; tab from 'pin' 0/0/0/0/0/0; Skill 'Con' once from 'pin (Con)' 1/1/0/0/0/0" },
				{ "skill of a list | in a vehicle", "nothing asked -> ''" },
				{ "skill of a list | limited", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Pistols] -> (cancelled), no tab" },
				{ "skill outside categories | answered", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Instruction, Intimidation, Leadership, Negotiation] -> 'Leadership'; tab from 'pin' 0/0/0/0/0/0; Skill 'Leadership' once from 'pin (Leadership)' 0/1/0/1/0/0" },
				{ "skill outside categories | answered, not in the name", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Instruction, Intimidation, Leadership, Negotiation] -> 'Leadership'; tab from 'pin' 0/0/0/0/0/0; Skill 'Leadership' once from 'pin' 0/1/0/1/0/0" },
				{ "skill outside categories | cancelled", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Instruction, Intimidation, Leadership, Negotiation] -> (cancelled), no tab" },
				{ "skill outside categories | forced", "hidden frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con] -> 'Con'; tab from 'pin' 0/0/0/0/0/0; Skill 'Con' once from 'pin (Con)' 0/1/0/1/0/0" },
				{ "skill outside categories | in a vehicle", "nothing asked -> ''" },
				{ "skill outside categories | limited", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con, Etiquette, Instruction, Intimidation, Leadership, Negotiation] -> (cancelled), no tab" },
				{ "skill | answered", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [76 from Aeronautics Mechanic] -> 'Pistols'; tab from 'pin' 0/0/0/0/0/0; Skill 'Pistols' once from 'pin (Pistols)' 2/1/0/0/0/0 to rating; Skill 'Pistols' once from 'pin (Pistols)' 0/1/0/1/0/0 to rating" },
				{ "skill | answered, not in the name", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [76 from Aeronautics Mechanic] -> 'Pistols'; tab from 'pin' 0/0/0/0/0/0; Skill 'Pistols' once from 'pin' 2/1/0/0/0/0 to rating; Skill 'Pistols' once from 'pin' 0/1/0/1/0/0 to rating" },
				{ "skill | cancelled", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [76 from Aeronautics Mechanic] -> (cancelled), no tab" },
				{ "skill | forced", "hidden frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Con] -> 'Con'; tab from 'pin' 0/0/0/0/0/0; Skill 'Con' once from 'pin (Con)' 2/1/0/0/0/0 to rating; Skill 'Con' once from 'pin (Con)' 0/1/0/1/0/0 to rating" },
				{ "skill | in a vehicle", "nothing asked -> ''" },
				{ "skill | limited", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [76 from Aeronautics Mechanic] -> (cancelled), no tab" },
				{ "skill | without a name", "frmSelectSkill 'Choose an Active Skill to affect.' [76 from Aeronautics Mechanic] -> (cancelled), no tab" },
				{ "skill, exotic | answered", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [11 from Archery] -> 'Exotic Melee Weapon (Whip)'; tab from 'pin' 0/0/0/0/0/0; Skill 'Exotic Melee Weapon (Whip)' once from 'pin (Exotic Melee Weapon (Whip))' 1/1/0/0/0/0; Skill 'Exotic Melee Weapon (Whip)' once from 'pin (Exotic Melee Weapon (Whip))' 0/1/0/3/0/0" },
				{ "skill, exotic | answered, not in the name", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [11 from Archery] -> 'Exotic Melee Weapon (Whip)'; tab from 'pin' 0/0/0/0/0/0; Skill 'Exotic Melee Weapon (Whip)' once from 'pin' 1/1/0/0/0/0; Skill 'Exotic Melee Weapon (Whip)' once from 'pin' 0/1/0/3/0/0" },
				{ "skill, exotic | cancelled", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [11 from Archery] -> (cancelled), no tab" },
				{ "skill, exotic | forced", "hidden frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [Exotic Melee Weapon (Whip)] -> 'Exotic Melee Weapon (Whip)'; tab from 'pin' 0/0/0/0/0/0; Skill 'Exotic Melee Weapon (Whip)' once from 'pin (Exotic Melee Weapon (Whip))' 1/1/0/0/0/0; Skill 'Exotic Melee Weapon (Whip)' once from 'pin (Exotic Melee Weapon (Whip))' 0/1/0/3/0/0" },
				{ "skill, exotic | in a vehicle", "nothing asked -> ''" },
				{ "skill, exotic | limited", "frmSelectSkill 'Choose an Active Skill for Friendly to affect.' [11 from Archery] -> (cancelled), no tab" },
				{ "spell of a category | answered", "frmSelectSpell [Health 33] -> 'Heal'; tab from 'pin' 0/0/0/0/0/0; Text 'Heal' once from 'pin (Heal)' 0/1/0/0/0/0" },
				{ "spell of a category | answered, not in the name", "frmSelectSpell [Health 33] -> 'Heal'; tab from 'pin' 0/0/0/0/0/0; Text 'Heal' once from 'pin' 0/1/0/0/0/0" },
				{ "spell of a category | cancelled", "frmSelectSpell [Health 33] -> (cancelled), no tab" },
				{ "spell of a category | forced", "hidden frmSelectSpell [Health 33] -> 'Fireball'; tab from 'pin' 0/0/0/0/0/0; Text 'Fireball' once from 'pin (Fireball)' 0/1/0/0/0/0" },
				{ "spell of a category | in a vehicle", "nothing asked -> ''" },
				{ "spell of a category | limited", "frmSelectSpell [Health 33] -> (cancelled), no tab" },
				{ "spell | answered", "frmSelectSpell [Combat 49, Detection 39, Geomancy Ritual 4, Health 33, Illusion 43, Manipulation 78] -> 'Heal'; tab from 'pin' 0/0/0/0/0/0; Text 'Heal' once from 'pin (Heal)' 0/1/0/0/0/0" },
				{ "spell | answered, not in the name", "frmSelectSpell [Combat 49, Detection 39, Geomancy Ritual 4, Health 33, Illusion 43, Manipulation 78] -> 'Heal'; tab from 'pin' 0/0/0/0/0/0; Text 'Heal' once from 'pin' 0/1/0/0/0/0" },
				{ "spell | cancelled", "frmSelectSpell [Combat 49, Detection 39, Geomancy Ritual 4, Health 33, Illusion 43, Manipulation 78] -> (cancelled), no tab" },
				{ "spell | forced", "hidden frmSelectSpell [Combat 49, Detection 39, Geomancy Ritual 4, Health 33, Illusion 43, Manipulation 78] -> 'Fireball'; tab from 'pin' 0/0/0/0/0/0; Text 'Fireball' once from 'pin (Fireball)' 0/1/0/0/0/0" },
				{ "spell | in a vehicle", "nothing asked -> ''" },
				{ "spell | limited", "frmSelectSpell [Combat 49, Detection 39, Geomancy Ritual 4, Health 33, Illusion 43, Manipulation 78] -> (cancelled), no tab" },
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

			foreach (string prompt in new[] { "attribute", "skill", "skill group" })
				actual.Add(prompt + " | without a name", Outcome(Prompts[prompt], null, name: "", friendlyName: ""));

			PinnedLines.AssertEqual("Prompts differ from the pin", Pinned, actual);
		}

		// Answers a text and a mentor, and cancels every item.
		private sealed class OwnPrompt : ISelectionPrompt
		{
			internal MentorChoice Mentor { get; set; }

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
				item = null;
				return false;
			}

			public bool TryPickMentor(Character character, string file, out MentorChoice mentor)
			{
				mentor = Mentor;
				return true;
			}

			public bool TryPickSkill(Character character, string description, SkillFilter filter, string forced, out string skill)
			{
				throw new NotSupportedException();
			}

			public bool TryPickSkillGroup(string description, string excluded, string forced, out string group)
			{
				throw new NotSupportedException();
			}

			public bool TryPickSpell(Character character, string category, string forced, out string spell)
			{
				throw new NotSupportedException();
			}

			public bool TryPickSide(string description, string forced, out string side)
			{
				throw new NotSupportedException();
			}

			public bool TryPickRestrictedItem(Character character, string forced, out string item)
			{
				throw new NotSupportedException();
			}

			public bool TryPickNumber(string description, int minimum, int maximum, out int number)
			{
				throw new NotSupportedException();
			}

			public bool TryPickWeaponCategory(string description, string forced, out string category)
			{
				throw new NotSupportedException();
			}
		}

		[Fact]
		public void APromptOfItsOwnAnswersInsteadOfTheDefault()
		{
			ImprovementManager manager = new ImprovementManager(new Character(), new OwnPrompt());

			Assert.True(Create(manager, "<selecttext />"));
			Assert.Equal("own answer", manager.SelectedValue);
		}

		// No shipped mentor has a choice that can be cancelled: its questions get the choice as forced value.
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void ACancelledQuestionOfAChoiceTakesTheMentorBack(int choice)
		{
			XmlNode question = Node("<bonus><selectsprite /></bonus>");
			MentorChoice mentor = new MentorChoice
			{
				Name = "Own",
				Choice1 = "first",
				Choice1Bonus = choice == 1 ? question : null,
				Choice2 = "second",
				Choice2Bonus = choice == 2 ? question : null,
			};
			Character character = new Character();

			Assert.False(Create(new ImprovementManager(character, new OwnPrompt { Mentor = mentor }), Tab + "<selectmentorspirit />"));
			Assert.Empty(character.Improvements);
			Assert.False(character.InitiationEnabled);
		}

		[Fact]
		public void AMissingDefaultIsNamed()
		{
			ISelectionPrompt installed = SelectionPrompt.Default;
			SelectionPrompt.Default = null;
			try
			{
				InvalidOperationException error = Assert.Throws<InvalidOperationException>(
					() => Create(new ImprovementManager(new Character()), "<selecttext />"));
				Assert.Contains("SelectionPrompt.Default", error.Message);
			}
			finally
			{
				SelectionPrompt.Default = installed;
			}
		}

		private static string Outcome(Prompt prompt, string answer, bool concat = true, string forced = "", string limit = "",
			bool vehicle = false, string name = "pin", string friendlyName = "Friendly")
		{
			string offered = "nothing asked";
			string output = Run(prompt.Bonus, dialog =>
			{
				Control choice = FormHost.ControlField<Control>(dialog, prompt.Control);
				offered = Question(dialog) + " [" + Offered(choice) + "]";
				return answer != null ? FormHost.Confirm<Form>(dialog, () => Choose(choice, answer)) : FormHost.CancelIfLeftOpen(dialog);
			}, () =>
			{
				// Gear in a vehicle belongs to no character.
				Character character = vehicle ? null : NewCharacter();
				ImprovementManager manager = new ImprovementManager(character) { ForcedValue = forced, LimitSelection = limit };
				bool created = manager.CreateImprovements(Improvement.ImprovementSource.Quality, name,
					Node("<bonus unique=\"once\">" + Tab + prompt.Bonus + "</bonus>"), concat, 2, friendlyName);
				return (created ? "'" + manager.SelectedValue + "'" : Cancelled)
					+ (manager.LimitSelection == "" ? "" : ", still limited")
					+ (character == null || character.InitiationEnabled ? "" : ", no tab")
					+ string.Concat(character?.Improvements.Select(Describe) ?? new string[0]);
			});
			return offered + " -> " + output;
		}

		internal static string Question(Form dialog)
		{
			Control description = dialog.Controls.Find("lblDescription", true).SingleOrDefault();
			return (dialog.Opacity == 0 ? "hidden " : "") + dialog.GetType().Name
				+ (description == null ? "" : " '" + description.Text + "'");
		}

		internal static string Run(string label, Func<Form, bool> answer, Func<string> body)
		{
			FormHost.Result result = FormHost.Shared.Run(label, run =>
			{
				run.Answer = answer;
				return body();
			});
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			return result.Output;
		}

		private static bool Create(ImprovementManager manager, string bonus)
		{
			return manager.CreateImprovements(Improvement.ImprovementSource.Quality, "pin", Node("<bonus>" + bonus + "</bonus>"));
		}

		// The sprite prompt can be cancelled despite a forced value.
		[Fact]
		public void ACancelledPromptDropsTheForcedValue()
		{
			Run("forced", FormHost.CancelIfLeftOpen, () =>
			{
				ImprovementManager manager = new ImprovementManager(new Character()) { ForcedValue = "Dust" };
				Assert.False(Create(manager, "<selectsprite />"));
				Assert.False(Create(manager, "<selecttext />"));
				return null;
			});
		}

		// - the shipped settings turn the option on, which hides the extended spells
		// - without it the list has them as spells of their own
		[Theory]
		[InlineData("Detection", true, false)]
		[InlineData("Detection", false, true)]
		[InlineData("", true, false)]
		[InlineData("", false, true)]
		public void TheExtendedSpellsFollowTheOption(string category, bool option, bool listed)
		{
			string[] spells = null;
			Run("spell", dialog =>
			{
				dialog.BeginInvoke((Action)(() => spells = FormHost.Nodes(
					FormHost.ControlField<TreeView>(dialog, "treSpells").Nodes)
					.Select(node => (string)node.Tag).ToArray()));
				return FormHost.CancelIfLeftOpen(dialog);
			}, () =>
			{
				Character character = NewCharacter();
				character.Options.ExtendAnyDetectionSpell = option;
				Create(new ImprovementManager(character), category == "" ? "<selectspell />"
					: "<selectspell category=\"" + category + "\" />");
				return null;
			});
			Assert.Contains("Detect Enemies", spells);
			Assert.Equal(listed, spells.Any(name => name.Contains(", Extended")));
		}

		// The user may want to enter another item.
		[Fact]
		public void ASingleRestrictedItemIsNotTakenUnasked()
		{
			Run("single", FormHost.CancelIfLeftOpen, () =>
			{
				Character character = NewCharacter();
				character.Weapons.Clear();
				character.Gear.RemoveAll(gear => gear.Name != "Voice Mask");
				Assert.False(Create(new ImprovementManager(character), "<selectrestricted />"));
				return null;
			});
		}

		// - tag, mentor, second choices instead of the first, answer to the mentor's own question
		// - Dragonslayer is the one mentor whose own bonus asks for something, a skill
		private static readonly IReadOnlyDictionary<string, Tuple<string, string, bool, string>> Mentors =
			new Dictionary<string, Tuple<string, string, bool, string>>(StringComparer.Ordinal)
			{
				{ "both first choices", Tuple.Create("selectmentorspirit", "Sun", false, "") },
				{ "both second choices", Tuple.Create("selectmentorspirit", "Sun", true, "") },
				{ "own bonus", Tuple.Create("selectmentorspirit", "Dragonslayer", false, "Con") },
				{ "own bonus cancelled", Tuple.Create("selectmentorspirit", "Dragonslayer", false, "") },
				{ "cancelled", Tuple.Create("selectmentorspirit", "", false, "") },
				{ "paragon", Tuple.Create("selectparagon", "Babel", true, "") },
				{ "paragon without a bonus", Tuple.Create("selectparagon", "01", false, "") },
				{ "paragon cancelled", Tuple.Create("selectparagon", "", false, "") },
			};

		private static readonly IReadOnlyDictionary<string, string> PinnedMentors =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "both first choices", "frmSelectMentorSpirit 'Select a Mentor Spirit', hidden frmSelectText 'Select a Value' -> 'Sun'; tab from 'pin' 0/0/0/0/0/0; Text '+2 dice for fire spirits' from 'pin (Sun) (+2 dice for fire spirits)' 0/1/0/0/0/0 note '+2 dice for fire spirits'; SpellCategory 'Combat' from 'pin (Sun)' 2/1/0/0/0/0 note '+2 dice for Combat Spells'; Smartlink '' smartlink from 'pin (Sun)' 0/1/0/0/0/0" },
				{ "both first choices, not in the name", "frmSelectMentorSpirit 'Select a Mentor Spirit', hidden frmSelectText 'Select a Value' -> 'Sun'; tab from 'pin' 0/0/0/0/0/0; Text '+2 dice for fire spirits' from 'pin' 0/1/0/0/0/0 note '+2 dice for fire spirits'; SpellCategory 'Combat' from 'pin' 2/1/0/0/0/0 note '+2 dice for Combat Spells'; Smartlink '' smartlink from 'pin' 0/1/0/0/0/0" },
				{ "both second choices", "frmSelectMentorSpirit 'Select a Mentor Spirit', hidden frmSelectText 'Select a Value', hidden frmSelectText 'Select a Value' -> 'Sun'; tab from 'pin' 0/0/0/0/0/0; Text '+2 dice for guardian spirits' from 'pin (Sun) (+2 dice for guardian spirits)' 0/1/0/0/0/0 note '+2 dice for guardian spirits'; Text '+2 dice for Healing Spells' from 'pin (Sun) (+2 dice for Healing Spells)' 0/1/0/0/0/0 note '+2 dice for Healing Spells'; Smartlink '' smartlink from 'pin (Sun)' 0/1/0/0/0/0" },
				{ "both second choices, not in the name", "frmSelectMentorSpirit 'Select a Mentor Spirit', hidden frmSelectText 'Select a Value', hidden frmSelectText 'Select a Value' -> 'Sun'; tab from 'pin' 0/0/0/0/0/0; Text '+2 dice for guardian spirits' from 'pin' 0/1/0/0/0/0 note '+2 dice for guardian spirits'; Text '+2 dice for Healing Spells' from 'pin' 0/1/0/0/0/0 note '+2 dice for Healing Spells'; Smartlink '' smartlink from 'pin' 0/1/0/0/0/0" },
				{ "cancelled", "frmSelectMentorSpirit 'Select a Mentor Spirit' -> (cancelled), no tab" },
				{ "cancelled, not in the name", "frmSelectMentorSpirit 'Select a Mentor Spirit' -> (cancelled), no tab" },
				{ "own bonus", "frmSelectMentorSpirit 'Select a Mentor Spirit', frmSelectSkill 'Choose a Skill' -> 'Dragonslayer'; tab from 'pin' 0/0/0/0/0/0; Skill 'Con' from 'pin (Dragonslayer) (Con)' 2/1/0/0/0/0; SpellCategory 'Combat' from 'pin (Dragonslayer) (Con)' 2/1/0/0/0/0; Smartlink '' smartlink from 'pin (Dragonslayer)' 0/1/0/0/0/0" },
				{ "own bonus cancelled", "frmSelectMentorSpirit 'Select a Mentor Spirit', frmSelectSkill 'Choose a Skill' -> (cancelled), no tab" },
				{ "own bonus cancelled, not in the name", "frmSelectMentorSpirit 'Select a Mentor Spirit', frmSelectSkill 'Choose a Skill' -> (cancelled), no tab" },
				{ "own bonus, not in the name", "frmSelectMentorSpirit 'Select a Mentor Spirit', frmSelectSkill 'Choose a Skill' -> 'Dragonslayer'; tab from 'pin' 0/0/0/0/0/0; Skill 'Con' from 'pin' 2/1/0/0/0/0; SpellCategory 'Combat' from 'pin' 2/1/0/0/0/0; Smartlink '' smartlink from 'pin' 0/1/0/0/0/0" },
				{ "paragon", "frmSelectMentorSpirit 'Select a Paragon', hidden frmSelectText 'Select a Value' -> 'Babel'; tab from 'pin' 0/0/0/0/0/0; Text '+1 die for Tutor sprites' from 'pin (Babel) (+1 die for Tutor sprites)' 0/1/0/0/0/0 note '+1 die for Tutor sprites'; Smartlink '' smartlink from 'pin (Babel)' 0/1/0/0/0/0" },
				{ "paragon cancelled", "frmSelectMentorSpirit 'Select a Paragon' -> (cancelled), no tab" },
				{ "paragon cancelled, not in the name", "frmSelectMentorSpirit 'Select a Paragon' -> (cancelled), no tab" },
				{ "paragon without a bonus", "frmSelectMentorSpirit 'Select a Paragon' -> '01'; tab from 'pin' 0/0/0/0/0/0; Smartlink '' smartlink from 'pin (01)' 0/1/0/0/0/0" },
				{ "paragon without a bonus, not in the name", "frmSelectMentorSpirit 'Select a Paragon' -> '01'; tab from 'pin' 0/0/0/0/0/0; Smartlink '' smartlink from 'pin' 0/1/0/0/0/0" },
				{ "paragon, not in the name", "frmSelectMentorSpirit 'Select a Paragon', hidden frmSelectText 'Select a Value' -> 'Babel'; tab from 'pin' 0/0/0/0/0/0; Text '+1 die for Tutor sprites' from 'pin' 0/1/0/0/0/0 note '+1 die for Tutor sprites'; Smartlink '' smartlink from 'pin' 0/1/0/0/0/0" },
			};

		[Fact]
		public void MentorsArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, Tuple<string, string, bool, string>> mentor in Mentors)
			{
				actual.Add(mentor.Key, MentorOutcome(mentor.Value, true));
				actual.Add(mentor.Key + ", not in the name", MentorOutcome(mentor.Value, false));
			}

			PinnedLines.AssertEqual("Mentors differ from the pin", PinnedMentors, actual);
		}

		private static string MentorOutcome(Tuple<string, string, bool, string> mentor, bool concat)
		{
			List<string> asked = new List<string>();
			string output = Run(mentor.Item2, dialog =>
			{
				asked.Add((dialog.Opacity == 0 ? "hidden " : "") + dialog.GetType().Name + " '" + dialog.Text + "'");
				if (dialog is frmSelectMentorSpirit && mentor.Item2 != "")
					return FormHost.Confirm<Form>(dialog, () => ChooseMentor(dialog, mentor.Item2, mentor.Item3));
				if (dialog is frmSelectSkill && mentor.Item4 != "")
					return FormHost.Confirm<Form>(dialog, () => Choose(FormHost.ControlField<ComboBox>(dialog, "cboSkill"), mentor.Item4));
				return FormHost.CancelIfLeftOpen(dialog);
			}, () =>
			{
				Character character = NewCharacter();
				character.Options.Books.Add("SM");
				character.Options.Books.Add("UN");
				ImprovementManager manager = new ImprovementManager(character);
				bool created = manager.CreateImprovements(Improvement.ImprovementSource.Quality, "pin",
					Node("<bonus>" + Tab + "<" + mentor.Item1 + " /><smartlink /></bonus>"), concat, 1, "Friendly");
				return (created ? "'" + manager.SelectedValue + "'" : Cancelled) + (character.InitiationEnabled ? "" : ", no tab")
					+ string.Concat(character.Improvements.Select(Describe));
			});
			return string.Join(", ", asked) + " -> " + output;
		}

		private static void ChooseMentor(Form dialog, string name, bool secondChoices)
		{
			ComboBox category = FormHost.ControlField<ComboBox>(dialog, "cboCategory");
			ListBox mentors = FormHost.ControlField<ListBox>(dialog, "lstMentor");
			for (int i = 0; i < category.Items.Count && !Equals(mentors.SelectedValue, name); i++)
			{
				category.SelectedIndex = i;
				mentors.SelectedValue = name;
			}
			Assert.Equal(name, mentors.SelectedValue);
			foreach (string choice in new[] { "cboChoice1", "cboChoice2" })
			{
				ComboBox list = FormHost.ControlField<ComboBox>(dialog, choice);
				if (secondChoices && list.Items.Count > 1)
					list.SelectedIndex = 1;
			}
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
			character.Skills.Add(ProbeObjects.NewSkill(character, "Exotic Melee Weapon", "AGI", true, 1, "Whip"));
			character.Skills.Last().SkillCategory = "Combat Active";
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
			TreeView tree = choice as TreeView;
			if (list == null && tree == null)
				return choice.Text;
			string[] values = tree != null
				? tree.Nodes.Cast<TreeNode>().Select(node => node.Tag + " " + node.Nodes.Count).ToArray()
				: list.Items.Cast<ListItem>().Select(item => item.Value).ToArray();
			return values.Length < 10 ? string.Join(", ", values) : values.Length + " from " + values[0];
		}

		private static void Choose(Control choice, string answer)
		{
			ComboBox list = choice as ComboBox;
			TreeView tree = choice as TreeView;
			if (tree != null)
			{
				tree.SelectedNode = FormHost.Nodes(tree.Nodes).Single(node => node.Level > 0 && (string)node.Tag == answer);
				return;
			}

			// An answer that is not in the list clears the selection, as typing does.
			if (list != null)
				list.SelectedValue = answer;
			if (list == null || list.SelectedIndex == -1)
				choice.Text = answer;
		}

		private static string Describe(Improvement improvement)
		{
			string name = improvement.UniqueName == "enabletab" ? "tab"
				: improvement.ImproveType + " '" + improvement.ImprovedName + "'" + (improvement.UniqueName == "" ? "" : " " + improvement.UniqueName);
			string values = string.Join("/", improvement.Value, improvement.Rating, improvement.Minimum,
				improvement.Maximum, improvement.Augmented, improvement.AugmentedMaximum);
			return "; " + name + " from '" + improvement.SourceName + "' " + values
				+ (improvement.Exclude == "" ? "" : " outside " + improvement.Exclude.Split(',').Length)
				+ (improvement.AddToRating ? " to rating" : "") + (improvement.Notes == "" ? "" : " note '" + improvement.Notes + "'");
		}
	}
}
