using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the bonuses of equipment in both forms: put on, taken off, rated, bound, stacked and re-applied
	// - re-applying covers the magic, the qualities and the programs as well
	// - a case lists what its items give once it is done
	[Collection(AppHost.Collection)]
	public class EquipmentBonusTests
	{
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string Reapply = "mnuSpecialReapplyImprovements_Click";

		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"career | all armor, in another group",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"career | all armor, put on twice",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; spare Skill Climbing 1; suit Skill Climbing 1; upgrade Attribute STR 3; feywear "
				+ "chose Harp as Feywear (Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; "
				+ "asked by hidden frmSelectText; dirty"
			},
			{
				"career | all armor, taken off",
				"feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"career | armor, put on again",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"career | armor, put on without a part",
				"feywear Skill Artisan 2; feywear Text Harp 0; suit Skill Climbing 1; feywear chose Harp "
				+ "as Feywear (Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"career | armor, selected gear after one that is off",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); clean"
			},
			{
				"career | armor, selected mod after one that is off",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); clean"
			},
			{
				"career | armor, selected part that is off after one that is on",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); "
				+ "clean"
			},
			{
				"career | armor, taken off",
				"feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"career | focus, at the limit in other gear and another bound",
				"combat SpellCategory Combat 45; combat bonded; bound Spellcasting Focus (Combat) (Force "
				+ "45); listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 45) x; dirty; told Cannot Bond Focus"
			},
			{
				"career | focus, bound",
				"power SkillAttribute MAG 2; power bonded; bound Power Focus (Force 2); listed Power "
				+ "Focus (Force 2) x; listed Spellcasting Focus (Health) (Force 1); listed Spellcasting "
				+ "Focus (Combat) (Force 5); dirty"
			},
			{
				"career | focus, bound and freed",
				"listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 5); dirty"
			},
			{
				"career | focus, bound while it is off",
				"power bonded; bound Power Focus (Force 2); listed Power Focus (Force 2) x; listed "
				+ "Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus (Combat) (Force 5); "
				+ "dirty"
			},
			{
				"career | focus, dragged into other gear",
				"power SkillAttribute MAG 2; power bonded; bound Power Focus (Force 2); listed "
				+ "Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Power Focus (Force 2) x; dirty"
			},
			{
				"career | focus, dragged into other gear and freed",
				"listed Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus (Combat) (Force "
				+ "5); listed Power Focus (Force 2); dirty"
			},
			{
				"career | focus, dragged into other gear, taken off and put on",
				"bag Skill Disguise 1; power SkillAttribute MAG 2; power bonded; bound Power Focus "
				+ "(Force 2); listed Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus "
				+ "(Combat) (Force 5); listed Power Focus (Force 2) x; dirty"
			},
			{
				"career | focus, in other gear after adding plugins",
				"inner SkillAttribute MAG 3; listed Power Focus (Force 2); listed Spellcasting Focus "
				+ "(Health) (Force 1); listed Spellcasting Focus (Combat) (Force 5); listed Power Focus "
				+ "(Force 3); clean"
			},
			{ "career | gear in a weapon, taken off", "dirty" },
			{
				"career | gear, taken off and put on with a plugin that is off",
				"case Skill Disguise 2; soft Text Fish 0; soft chose Fish as Datasoft (Rating 1) (Fish); "
				+ "asked by hidden frmSelectText; dirty"
			},
			{
				"career | gear, taken off with its plugins",
				"soft chose Fish as Datasoft (Rating 1) (Fish); dirty"
			},
			{
				"career | mod, taken off",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); "
				+ "dirty"
			},
			{
				"career | part, put on again",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"career | part, put on while the armor is off",
				"feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"career | re-applied, armor",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"career | re-applied, armor with parts that are off",
				"feywear Skill Artisan 2; feywear Text Harp 0; suit Skill Climbing 1; feywear chose Harp "
				+ "as Feywear (Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"career | re-applied, bonuses that were missing",
				"amplifier Memory  1; arm PhysicalCM  1; case Skill Disguise 2; feywear Skill Artisan 2; "
				+ "feywear Text Harp 0; lost Skill Disguise 1; plugin Attribute REA 2; plugin "
				+ "InitiativePass  2; recorder Skill Pistols 1; suit Skill Climbing 1; toner Attribute AGI "
				+ "2; upgrade Attribute STR 3; feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); "
				+ "arm chose Right as Obvious Full Arm (Right); recorder chose Pistols as Reflex Recorder "
				+ "(Skill) (Pistols); asked by hidden frmSelectSkill; asked by hidden frmSelectText; dirty"
			},
			{
				"career | re-applied, foci",
				"bag Skill Disguise 1; power SkillAttribute MAG 2; power bonded; bound Power Focus "
				+ "(Force 2); listed Power Focus (Force 2) x; listed Spellcasting Focus (Health) (Force "
				+ "1); listed Spellcasting Focus (Combat) (Force 5); dirty"
			},
			{
				"career | re-applied, gear",
				"case Skill Disguise 2; chip Text Birds 0; soft Text Fish 0; soft chose Fish as Datasoft "
				+ "(Rating 1) (Fish); chip chose Birds as Datasoft (Rating 2) (Birds); asked by hidden "
				+ "frmSelectText; asked by hidden frmSelectText; dirty"
			},
			{
				"career | re-applied, implants",
				"arm PhysicalCM  1; recorder Skill Pistols 1; toner Attribute AGI 2; arm chose Right as "
				+ "Obvious Full Arm (Right); recorder chose Pistols as Reflex Recorder (Skill) (Pistols); "
				+ "asked by hidden frmSelectSkill; dirty"
			},
			{
				"career | re-applied, talents with their choices",
				"advantage WeaponCategoryDV Clubs 1; critter armor BallisticArmor  4; critter attack "
				+ "Text Saved 0; echo Skillwire  3; metamagic QuickeningMetamagic  0; option Text Saved 0; "
				+ "power UnarmedDV  2; program SkillCategory Social Active 3; quality Text Saved 0; spell "
				+ "Text Saved 0; quality chose Saved as Allergy (Common, Mild) (Saved); spell chose Saved "
				+ "as [Element] Grenade (Saved); option chose Saved as Limitation (Saved); critter armor "
				+ "chose 4 as Armor (Ballistic) (4); critter attack chose Saved as Elemental Attack "
				+ "(Saved); asked by hidden frmSelectText; asked by hidden frmSelectText; asked by hidden "
				+ "frmSelectText; asked by hidden frmSelectText; asked by hidden frmSelectText; asked by "
				+ "hidden frmSelectText; asked by hidden frmSelectText; asked by hidden frmSelectText; "
				+ "dirty"
			},
			{
				"career | re-applied, talents without a choice",
				"advantage WeaponCategoryDV Clubs 1; critter armor BallisticArmor  4; critter attack "
				+ "Text Test 0; echo Skillwire  3; metamagic QuickeningMetamagic  0; option Text Test 0; "
				+ "power UnarmedDV  2; program SkillCategory Social Active 3; quality Text Test 0; spell "
				+ "Text Test 0; quality chose Test as Allergy (Common, Mild) (Test); spell chose Test as "
				+ "[Element] Grenade (Test); option chose Test as Limitation (Test); critter armor chose 4 "
				+ "as Armor (Ballistic) (4); critter attack chose Test as Elemental Attack (Test); asked "
				+ "by frmSelectText; asked by frmSelectText; asked by frmSelectText; asked by "
				+ "frmSelectText; dirty"
			},
			{
				"career | stack, bound",
				"stack SkillAttribute MAG 2; stack SpellCategory Health 1; power bonded; health bonded; "
				+ "stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); listed Stacked Focus: "
				+ "Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; dirty"
			},
			{
				"career | stack, bound and freed",
				"power bonded; health bonded; stack of 2; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1); "
				+ "dirty"
			},
			{
				"career | stack, bound and taken off",
				"power bonded; health bonded; stack of 2 bonded; listed Spellcasting Focus (Combat) "
				+ "(Force 5); listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) "
				+ "(Rating 1) x; dirty"
			},
			{
				"career | stack, bound, taken off and put on",
				"stack SkillAttribute MAG 2; stack SpellCategory Health 1; power bonded; health bonded; "
				+ "stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); listed Stacked Focus: "
				+ "Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; dirty"
			},
			{
				"career | stack, cancelled after one",
				"listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 5); clean; told Cannot Create Stacked Focus"
			},
			{
				"career | stack, dragged into other gear",
				"stack SkillAttribute MAG 2; stack SpellCategory Health 1; power bonded; health bonded; "
				+ "stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); listed Stacked Focus: "
				+ "Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; dirty"
			},
			{
				"career | stack, dragged into other gear and freed",
				"power bonded; health bonded; stack of 2; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1); "
				+ "dirty"
			},
			{
				"career | stack, dragged into other gear that is taken off",
				"power bonded; health bonded; stack of 2 bonded; listed Spellcasting Focus (Combat) "
				+ "(Force 5); listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) "
				+ "(Rating 1) x; dirty"
			},
			{
				"career | stack, dragged into other gear, taken off and put on",
				"bag Skill Disguise 1; stack SkillAttribute MAG 2; stack SpellCategory Health 1; power "
				+ "bonded; health bonded; stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; "
				+ "dirty"
			},
			{
				"career | stack, of two",
				"power bonded; health bonded; stack of 2; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1); "
				+ "dirty"
			},
			{
				"career | stack, only one free",
				"listed Power Focus (Force 2); clean; told Cannot Create Stacked Focus"
			},
			{
				"career | stack, strong by a house rule",
				"power bonded; combat bonded; stack of 2; listed Spellcasting Focus (Health) (Force 1); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Combat) (Rating 5); "
				+ "dirty"
			},
			{
				"career | stack, too strong",
				"listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 5); clean; told Cannot Create Stacked Focus"
			},
			{
				"creation | all armor, in another group",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"creation | all armor, put on twice",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; spare Skill Climbing 1; suit Skill Climbing 1; upgrade Attribute STR 3; feywear "
				+ "chose Harp as Feywear (Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; "
				+ "asked by hidden frmSelectText; dirty"
			},
			{
				"creation | all armor, taken off",
				"feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"creation | armor, put on again",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"creation | armor, put on without a part",
				"feywear Skill Artisan 2; feywear Text Harp 0; suit Skill Climbing 1; feywear chose Harp "
				+ "as Feywear (Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"creation | armor, rated mod and gear",
				"amplifier Memory  1; case Skill Disguise 1; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 2; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"creation | armor, rated mod and gear while it is off",
				"feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"creation | armor, selected gear after one that is off",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); clean"
			},
			{
				"creation | armor, selected mod after one that is off",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); clean"
			},
			{
				"creation | armor, selected part that is off after one that is on",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); "
				+ "clean"
			},
			{
				"creation | armor, taken off",
				"feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"creation | focus, at the limit in other gear and another bound",
				"combat SpellCategory Combat 25; combat bonded; bound Spellcasting Focus (Combat) (Force "
				+ "25); listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 25) x; dirty; told Cannot Bond Focus"
			},
			{
				"creation | focus, bound",
				"power SkillAttribute MAG 2; power bonded; bound Power Focus (Force 2); listed Power "
				+ "Focus (Force 2) x; listed Spellcasting Focus (Health) (Force 1); listed Spellcasting "
				+ "Focus (Combat) (Force 5); dirty"
			},
			{
				"creation | focus, bound and freed",
				"listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 5); dirty"
			},
			{
				"creation | focus, bound while it is off",
				"power bonded; bound Power Focus (Force 2); listed Power Focus (Force 2) x; listed "
				+ "Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus (Combat) (Force 5); "
				+ "dirty"
			},
			{
				"creation | focus, dragged into other gear",
				"power SkillAttribute MAG 2; power bonded; bound Power Focus (Force 2); listed "
				+ "Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Power Focus (Force 2) x; dirty"
			},
			{
				"creation | focus, dragged into other gear and freed",
				"listed Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus (Combat) (Force "
				+ "5); listed Power Focus (Force 2); dirty"
			},
			{
				"creation | focus, dragged into other gear, taken off and put on",
				"bag Skill Disguise 1; power SkillAttribute MAG 2; power bonded; bound Power Focus "
				+ "(Force 2); listed Spellcasting Focus (Health) (Force 1); listed Spellcasting Focus "
				+ "(Combat) (Force 5); listed Power Focus (Force 2) x; dirty"
			},
			{
				"creation | focus, in other gear after adding plugins",
				"inner SkillAttribute MAG 3; listed Power Focus (Force 2); listed Spellcasting Focus "
				+ "(Health) (Force 1); listed Spellcasting Focus (Combat) (Force 5); listed Power Focus "
				+ "(Force 3); clean"
			},
			{ "creation | gear in a weapon, taken off", "dirty" },
			{ "creation | gear, rated", "case Skill Disguise 1; dirty" },
			{
				"creation | gear, rated focus that is not bound",
				"listed Power Focus (Force 1); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 5); dirty"
			},
			{
				"creation | gear, taken off and put on with a plugin that is off",
				"case Skill Disguise 2; soft Text Fish 0; soft chose Fish as Datasoft (Rating 1) (Fish); "
				+ "asked by hidden frmSelectText; dirty"
			},
			{
				"creation | gear, taken off with its plugins",
				"soft chose Fish as Datasoft (Rating 1) (Fish); dirty"
			},
			{
				"creation | implant, rated",
				"arm PhysicalCM  1; recorder Skill Pistols 1; toner Attribute AGI 1; arm chose Right as "
				+ "Obvious Full Arm (Right); recorder chose Pistols as Reflex Recorder (Skill) (Pistols); "
				+ "dirty"
			},
			{
				"creation | implant, rated gear in it",
				"arm PhysicalCM  1; plugin Skill Disguise 1; recorder Skill Pistols 1; toner Attribute "
				+ "AGI 2; arm chose Right as Obvious Full Arm (Right); recorder chose Pistols as Reflex "
				+ "Recorder (Skill) (Pistols); dirty"
			},
			{
				"creation | mod, taken off",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); "
				+ "dirty"
			},
			{
				"creation | part, put on again",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"creation | part, put on while the armor is off",
				"feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); dirty"
			},
			{
				"creation | re-applied, armor",
				"amplifier Memory  1; case Skill Disguise 2; feywear Skill Artisan 2; feywear Text Harp "
				+ "0; suit Skill Climbing 1; upgrade Attribute STR 3; feywear chose Harp as Feywear "
				+ "(Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"creation | re-applied, armor with parts that are off",
				"feywear Skill Artisan 2; feywear Text Harp 0; suit Skill Climbing 1; feywear chose Harp "
				+ "as Feywear (Inspired) (Rating 1) (Harp); asked by hidden frmSelectText; dirty"
			},
			{
				"creation | re-applied, bonuses that were missing",
				"amplifier Memory  1; arm PhysicalCM  1; case Skill Disguise 2; feywear Skill Artisan 2; "
				+ "feywear Text Harp 0; lost Skill Disguise 1; plugin Attribute REA 2; plugin "
				+ "InitiativePass  2; recorder Skill Pistols 1; suit Skill Climbing 1; toner Attribute AGI "
				+ "2; upgrade Attribute STR 3; feywear chose Harp as Feywear (Inspired) (Rating 1) (Harp); "
				+ "arm chose Right as Obvious Full Arm (Right); recorder chose Pistols as Reflex Recorder "
				+ "(Skill) (Pistols); asked by hidden frmSelectSkill; asked by hidden frmSelectText; dirty"
			},
			{
				"creation | re-applied, foci",
				"bag Skill Disguise 1; power SkillAttribute MAG 2; power bonded; bound Power Focus "
				+ "(Force 2); listed Power Focus (Force 2) x; listed Spellcasting Focus (Health) (Force "
				+ "1); listed Spellcasting Focus (Combat) (Force 5); dirty"
			},
			{
				"creation | re-applied, gear",
				"case Skill Disguise 2; chip Text Birds 0; soft Text Fish 0; soft chose Fish as Datasoft "
				+ "(Rating 1) (Fish); chip chose Birds as Datasoft (Rating 2) (Birds); asked by hidden "
				+ "frmSelectText; asked by hidden frmSelectText; dirty"
			},
			{
				"creation | re-applied, implants",
				"arm PhysicalCM  1; recorder Skill Pistols 1; toner Attribute AGI 2; arm chose Right as "
				+ "Obvious Full Arm (Right); recorder chose Pistols as Reflex Recorder (Skill) (Pistols); "
				+ "asked by hidden frmSelectSkill; dirty"
			},
			{
				"creation | re-applied, talents with their choices",
				"advantage WeaponCategoryDV Clubs 1; critter armor BallisticArmor  4; critter attack "
				+ "Text Saved 0; echo Skillwire  3; metamagic QuickeningMetamagic  0; option Text Saved 0; "
				+ "power UnarmedDV  2; program SkillCategory Social Active 3; quality Text Saved 0; spell "
				+ "Text Saved 0; quality chose Saved as Allergy (Common, Mild) (Saved); spell chose Saved "
				+ "as [Element] Grenade (Saved); option chose Saved as Limitation (Saved); critter armor "
				+ "chose 4 as Armor (Ballistic) (4); critter attack chose Saved as Elemental Attack "
				+ "(Saved); asked by hidden frmSelectText; asked by hidden frmSelectText; asked by hidden "
				+ "frmSelectText; asked by hidden frmSelectText; asked by hidden frmSelectText; asked by "
				+ "hidden frmSelectText; asked by hidden frmSelectText; asked by hidden frmSelectText; "
				+ "dirty"
			},
			{
				"creation | re-applied, talents without a choice",
				"advantage WeaponCategoryDV Clubs 1; critter armor BallisticArmor  4; critter attack "
				+ "Text Test 0; echo Skillwire  3; metamagic QuickeningMetamagic  0; option Text Test 0; "
				+ "power UnarmedDV  2; program SkillCategory Social Active 3; quality Text Test 0; spell "
				+ "Text Test 0; quality chose Test as Allergy (Common, Mild) (Test); spell chose Test as "
				+ "[Element] Grenade (Test); option chose Test as Limitation (Test); critter armor chose 4 "
				+ "as Armor (Ballistic) (4); critter attack chose Test as Elemental Attack (Test); asked "
				+ "by frmSelectText; asked by frmSelectText; asked by frmSelectText; asked by "
				+ "frmSelectText; dirty"
			},
			{
				"creation | stack, bound",
				"stack SkillAttribute MAG 2; stack SpellCategory Health 1; power bonded; health bonded; "
				+ "stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); listed Stacked Focus: "
				+ "Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; dirty"
			},
			{
				"creation | stack, bound and freed",
				"power bonded; health bonded; stack of 2; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1); "
				+ "dirty"
			},
			{
				"creation | stack, bound and taken off",
				"power bonded; health bonded; stack of 2 bonded; listed Spellcasting Focus (Combat) "
				+ "(Force 5); listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) "
				+ "(Rating 1) x; dirty"
			},
			{
				"creation | stack, bound, taken off and put on",
				"stack SkillAttribute MAG 2; stack SpellCategory Health 1; power bonded; health bonded; "
				+ "stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); listed Stacked Focus: "
				+ "Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; dirty"
			},
			{
				"creation | stack, cancelled after one",
				"listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 5); clean; told Cannot Create Stacked Focus"
			},
			{
				"creation | stack, dragged into other gear",
				"stack SkillAttribute MAG 2; stack SpellCategory Health 1; power bonded; health bonded; "
				+ "stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); listed Stacked Focus: "
				+ "Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; dirty"
			},
			{
				"creation | stack, dragged into other gear and freed",
				"power bonded; health bonded; stack of 2; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1); "
				+ "dirty"
			},
			{
				"creation | stack, dragged into other gear that is taken off",
				"power bonded; health bonded; stack of 2 bonded; listed Spellcasting Focus (Combat) "
				+ "(Force 5); listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) "
				+ "(Rating 1) x; dirty"
			},
			{
				"creation | stack, dragged into other gear, taken off and put on",
				"bag Skill Disguise 1; stack SkillAttribute MAG 2; stack SpellCategory Health 1; power "
				+ "bonded; health bonded; stack of 2 bonded; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1) x; "
				+ "dirty"
			},
			{
				"creation | stack, of two",
				"power bonded; health bonded; stack of 2; listed Spellcasting Focus (Combat) (Force 5); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Health) (Rating 1); "
				+ "dirty"
			},
			{
				"creation | stack, only one free",
				"listed Power Focus (Force 2); clean; told Cannot Create Stacked Focus"
			},
			{
				"creation | stack, strong by a house rule",
				"power bonded; combat bonded; stack of 2; listed Spellcasting Focus (Health) (Force 1); "
				+ "listed Stacked Focus: Power Focus (Rating 2), Spellcasting Focus (Combat) (Rating 5); "
				+ "dirty"
			},
			{
				"creation | stack, too strong",
				"listed Power Focus (Force 2); listed Spellcasting Focus (Health) (Force 1); listed "
				+ "Spellcasting Focus (Combat) (Force 5); clean; told Cannot Create Stacked Focus"
			},
		};

		// Items with bonuses, named by what the cases call them.
		private sealed class Kit
		{
			// By name: the form takes the tabs off that the character does not use.
			private static readonly string[] Trees =
				{ "treArmor", "treCyberware", "treGear", "treWeapons", "treQualities", "treSpells", "treComplexForms", "treCritterPowers" };

			internal readonly Dictionary<string, object> Items = new Dictionary<string, object>();
			internal readonly Character Character;
			internal Form Form;
			// What the dialogs are answered with.
			internal readonly Queue<string> Choices = new Queue<string>();
			internal readonly List<string> Asked = new List<string>();

			internal Kit(Character character)
			{
				Character = character;
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 1000;
				// Re-applying would ask for the choices of the fixture.
				character.Qualities.Clear();
				character.MartialArts.Clear();
				character.Spells.Clear();
				character.Powers.Clear();
				character.TechPrograms.Clear();
				character.CritterPowers.Clear();
				character.Metamagics.Clear();
				character.Foci.Clear();
				character.StackedFoci.Clear();
				character.Armor.Clear();
				character.Cyberware.Clear();
				character.Gear.Clear();
				character.Improvements.RemoveAll(improvement => improvement.ImproveSource == Improvement.ImprovementSource.Gear
					|| improvement.ImproveSource == Improvement.ImprovementSource.StackedFocus);
			}

			internal string Id(string name)
			{
				object item = name == "stack" ? Character.StackedFoci.Single() : Items[name];
				return Read(item, "InternalId");
			}

			private static string Read(object item, string property)
			{
				return (string)item.GetType().GetProperty(property)?.GetValue(item) ?? "";
			}

			internal T Get<T>(string name)
			{
				return (T)Items[name];
			}

			internal T Add<T>(string name, T item, List<T> holder)
			{
				holder.Add(item);
				Items.Add(name, item);
				return item;
			}

			internal Armor AddArmor(string name, string dataName)
			{
				Armor armor = new Armor(Character);
				armor.Create(KarmaUndoTests.Data("armor.xml", "/chummer/armors/armor", dataName), false, false);
				return Add(name, armor, Character.Armor);
			}

			internal void AddMod(string name, string dataName, int rating, Armor armor, string extra = "")
			{
				ArmorMod mod = new ArmorMod(Character);
				XmlNode data = KarmaUndoTests.Data("armor.xml", "/chummer/mods/mod", dataName);
				mod.Create(data, rating, new List<Weapon>(), true);
				mod.Extra = extra;
				mod.Parent = armor;
				Add(name, mod, armor.ArmorMods);
				Give(Improvement.ImprovementSource.ArmorMod, name, data, rating, extra);
			}

			internal Gear AddGear(string name, string dataName, int rating, Gear parent, string extra = "")
			{
				Gear gear = AddGear(name, dataName, rating, parent.Children, extra);
				gear.Parent = parent;
				return gear;
			}

			internal Gear AddGear(string name, string dataName, int rating, List<Gear> holder, string extra = "", bool gives = true)
			{
				Gear gear = new Gear(Character);
				XmlNode data = KarmaUndoTests.Data("gear.xml", "/chummer/gears/gear", dataName);
				gear.Create(data, Character, rating, new List<Weapon>(), extra, false, false, false);
				Add(name, gear, holder);
				if (gives)
					Give(Improvement.ImprovementSource.Gear, name, data, rating, extra);
				return gear;
			}

			internal Cyberware AddWare(string name, string file, string dataName, int rating, string choice = "")
			{
				bool bioware = file == "bioware";
				Improvement.ImprovementSource source = bioware ? Improvement.ImprovementSource.Bioware : Improvement.ImprovementSource.Cyberware;
				Cyberware ware = new Cyberware(Character);
				ware.Create(KarmaUndoTests.Data(file + ".xml", "/chummer/" + file + "s/" + file, dataName), Character,
					(bioware ? GlobalOptions.BiowareGrades : GlobalOptions.CyberwareGrades).GetGrade("Standard"), source, rating, new List<Weapon>(),
					true, false, choice);
				return Add(name, ware, Character.Cyberware);
			}

			private void Give(Improvement.ImprovementSource source, string name, XmlNode data, int rating, string choice)
			{
				new ImprovementManager(Character) { ForcedValue = choice }.CreateImprovements(source, Id(name), data["bonus"], false, rating, name);
			}

			internal void Select(string tree, string name)
			{
				KarmaUndoTests.Pick(Form, tree, Id(name));
			}

			internal void SelectFirstGroup(string tree)
			{
				AdditionProbe.Group(tree)(Form, Character);
			}

			internal void Check(string box, bool value)
			{
				FormHost.ControlField<CheckBox>(Form, box).Checked = value;
			}

			internal void Rate(string box, int rating)
			{
				FormHost.ControlField<NumericUpDown>(Form, box).Value = rating;
			}

			internal void Bind(string name, bool value)
			{
				KarmaUndoTests.Node(Form, "treFoci", Id(name)).Checked = value;
			}

			// An entry that is missing cannot be freed.
			internal void Free(string name)
			{
				TreeNode entry = FormHost.Nodes(FormHost.ControlField<TreeView>(Form, "treFoci").Nodes).SingleOrDefault(node => (string)node.Tag == Id(name));
				if (entry != null)
					entry.Checked = false;
			}

			// As with the right mouse button: into the other item.
			internal void DragInto(string name, string holder)
			{
				KarmaUndoTests.Pick(Form, "treGear", name == "stack" ? Character.StackedFoci.Single().GearId : Id(name));
				TreeView tree = FormHost.ControlField<TreeView>(Form, "treGear");
				TreeNode target = KarmaUndoTests.Node(Form, "treGear", Id(holder));
				target.EnsureVisible();
				Point place = tree.PointToScreen(new Point(target.Bounds.X + 2, target.Bounds.Y + 2));
				FormHost.SetField(Form, "_objDragButton", MouseButtons.Right);
				FormHost.Click(Form, "treGear_DragDrop", new DragEventArgs(null, 0, place.X, place.Y, DragDropEffects.Move, DragDropEffects.Move), tree);
			}

			internal string State()
			{
				return string.Join("; ", Character.Improvements.Select(Describe).Where(line => line != null).OrderBy(line => line, StringComparer.Ordinal)
					.Concat(Items.Select(item => Choice(item.Key)).Where(line => line != null))
					.Concat(Items.Where(item => item.Value is Gear gear && gear.Bonded).Select(item => item.Key + " bonded"))
					.Concat(Character.StackedFoci.Select(stack => "stack of " + stack.Gear.Count + (stack.Bonded ? " bonded" : "")))
					.Concat(Character.Foci.Select(focus => "bound " + focus.Name))
					.Concat(FormHost.Nodes(FormHost.ControlField<TreeView>(Form, "treFoci").Nodes).Select(node => "listed " + node.Text + (node.Checked ? " x" : "")))
					.Concat(Asked)
					.Concat(new[] { FormHost.IsDirty(Form) ? "dirty" : "clean" }));
			}

			private string Describe(Improvement improvement)
			{
				string name = Items.Keys.Concat(Character.StackedFoci.Count == 1 ? new[] { "stack" } : new string[0])
					.FirstOrDefault(item => Id(item) == improvement.SourceName);
				return name == null ? null : name + " " + improvement.ImproveType + " " + improvement.ImprovedName + " "
					+ (improvement.Value == 0 ? improvement.Augmented : improvement.Value);
			}

			// What the item has stored, and how its node shows it.
			private string Choice(string name)
			{
				string choice = Read(Items[name], Items[name] is Cyberware ? "Location" : "Extra");
				string shown = Trees.SelectMany(tree => FormHost.Nodes(FormHost.ControlField<TreeView>(Form, tree).Nodes))
					.Where(node => Convert.ToString(node.Tag) == Id(name)).Select(node => node.Text).FirstOrDefault();
				return choice == "" ? null : name + " chose " + choice + " as " + shown;
			}
		}

		private sealed class Case
		{
			internal Action<Kit> Prepare;
			internal Action<Kit> Act;
			// The form of creation has controls that career lacks.
			internal bool CreationOnly;
		}

		private static Case Of(Action<Kit> prepare, Action<Kit> act, bool creationOnly = false)
		{
			return new Case { Prepare = prepare, Act = act, CreationOnly = creationOnly };
		}

		private static void Suit(Kit kit)
		{
			Armor suit = kit.AddArmor("suit", "Polar Survival Suit");
			kit.AddMod("upgrade", "Strength Upgrade", 3, suit);
			kit.AddMod("feywear", "Feywear (Inspired)", 1, suit, "Harp");
			kit.AddGear("amplifier", "Neural Amplifiers, Recall", 1, kit.AddGear("case", "Face Case", 2, suit.Gear));
		}

		private static void TwoSuits(Kit kit)
		{
			Suit(kit);
			Armor spare = kit.AddArmor("spare", "Polar Survival Suit");
			TakeOff(kit, "spare", Improvement.ImprovementSource.Armor);
			spare.Equipped = false;
		}

		private static void TakeOff(Kit kit, string name, Improvement.ImprovementSource source)
		{
			new ImprovementManager(kit.Character).RemoveImprovements(source, kit.Id(name));
		}

		private static void Foci(Kit kit)
		{
			kit.AddGear("power", "Power Focus", 2, kit.Character.Gear, "", false);
			kit.AddGear("health", "Spellcasting Focus (Health)", 1, kit.Character.Gear, "", false);
			kit.AddGear("combat", "Spellcasting Focus (Combat)", 5, kit.Character.Gear, "", false);
			kit.AddGear("bag", "Face Case", 1, kit.Character.Gear, "", false);
		}

		private static void Implants(Kit kit)
		{
			kit.AddWare("arm", "cyberware", "Obvious Full Arm", 0, "Right");
			kit.AddWare("recorder", "bioware", "Reflex Recorder (Skill)", 0, "Pistols");
			kit.AddWare("regulator", "bioware", "Sleep Regulator", 0);
			kit.AddWare("toner", "bioware", "Muscle Toner", 2);
		}

		private static void Scope(Kit kit)
		{
			Weapon pistol = new Weapon(kit.Character);
			pistol.Create(KarmaUndoTests.Data("weapons.xml", "/chummer/weapons/weapon", "Colt America L36"));
			kit.Character.Weapons.Add(pistol);
			WeaponAccessory scope = new WeaponAccessory(kit.Character) { Name = "scope", Avail = "0", Cost = "0", RC = "0", Parent = pistol };
			pistol.WeaponAccessories.Add(scope);
			kit.AddGear("case", "Face Case", 2, scope.Gear);
		}

		// The data does not know the "lost" one.
		private static void WithoutBonuses(Kit kit)
		{
			Suit(kit);
			Implants(kit);
			Cyberware plugin = kit.AddWare("plugin", "cyberware", "Wired Reflexes", 2), arm = kit.Get<Cyberware>("arm");
			kit.Character.Cyberware.Remove(plugin);
			plugin.Parent = arm;
			arm.Children.Add(plugin);
			kit.Character.Improvements.RemoveAll(improvement => kit.Items.Keys.Any(name => kit.Id(name) == improvement.SourceName));
			kit.AddGear("lost", "Face Case", 1, kit.Character.Gear).Name = "Not in the data";
		}

		// - an empty choice is asked for again
		// - the bonuses are missing: only re-applying creates them
		private static Action<Kit> Talents(string choice)
		{
			return kit =>
			{
				Character character = kit.Character;
				kit.Add("quality", new Quality(character) { Name = "Allergy (Common, Mild)", Extra = choice }, character.Qualities);
				kit.Add("spell", new Spell(character) { Name = "[Element] Grenade", Category = "Combat", Extra = choice }, character.Spells);
				kit.Add("power", new Power(character) { Name = "Critical Strike", Rating = 2 }, character.Powers);
				TechProgram program = kit.Add("program", new TechProgram(character) { Name = "Empathy Software", Category = "Sensor Software", Capacity = "0", Rating = 3 },
					character.TechPrograms);
				kit.Add("option", new TechProgramOption(character) { Name = "Limitation", Extra = choice }, program.Options);
				kit.Add("critter armor", new CritterPower(character) { Name = "Armor (Ballistic)", Category = "Mundane", Extra = "4" }, character.CritterPowers);
				kit.Add("critter attack", new CritterPower(character) { Name = "Elemental Attack", Category = "Paranormal", Extra = choice }, character.CritterPowers);
				kit.Add("metamagic", new Metamagic(character) { Name = "Quickening", SourceType = Improvement.ImprovementSource.Metamagic }, character.Metamagics);
				kit.Add("echo", new Metamagic(character) { Name = "Biowire", SourceType = Improvement.ImprovementSource.Echo }, character.Metamagics);
				character.SubmersionGrade = 3;
				MartialArt art = new MartialArt(character) { Name = "Arnis De Mano" };
				character.MartialArts.Add(art);
				kit.Add("advantage", new MartialArtAdvantage(character) { Name = "+1 DV on Club attacks" }, art.Advantages);
			};
		}

		private static void ReapplyTwice(Kit kit)
		{
			FormHost.Click(kit.Form, Reapply);
			FormHost.Click(kit.Form, Reapply);
		}

		private static Action<Kit> Stack(params string[] names)
		{
			return kit =>
			{
				foreach (string name in names)
					kit.Choices.Enqueue(kit.Id(name));
				FormHost.Click(kit.Form, "cmdCreateStackedFocus_Click");
			};
		}

		// Selects the stack in the gear.
		private static void StackAndBind(Kit kit)
		{
			Stack("power", "health")(kit);
			kit.Bind("stack", true);
			KarmaUndoTests.Pick(kit.Form, "treGear", kit.Character.StackedFoci.Single().GearId);
		}

		// Leaves the holder selected.
		private static void DragAndToggle(Kit kit, string name)
		{
			kit.DragInto(name, "bag");
			kit.Select("treGear", "bag");
			kit.Check("chkGearEquipped", false);
			kit.Check("chkGearEquipped", true);
		}

		private static readonly Dictionary<string, Case> Cases = new Dictionary<string, Case>
		{
			{ "armor, taken off", Of(Suit, kit => { kit.Select("treArmor", "suit"); kit.Check("chkArmorEquipped", false); }) },
			{ "armor, put on again", Of(Suit, kit => { kit.Select("treArmor", "suit"); kit.Check("chkArmorEquipped", false); kit.Check("chkArmorEquipped", true); }) },
			{ "armor, put on without a part", Of(Suit, kit =>
				{
					kit.Select("treArmor", "upgrade"); kit.Check("chkArmorEquipped", false);
					kit.Select("treArmor", "case"); kit.Check("chkArmorEquipped", false);
					kit.Select("treArmor", "suit"); kit.Check("chkArmorEquipped", false); kit.Check("chkArmorEquipped", true);
				}) },
			{ "part, put on again", Of(Suit, kit =>
				{
					foreach (string part in new[] { "upgrade", "case" })
					{
						kit.Select("treArmor", part); kit.Check("chkArmorEquipped", false); kit.Check("chkArmorEquipped", true);
					}
				}) },
			{ "part, put on while the armor is off", Of(Suit, kit =>
				{
					kit.Select("treArmor", "suit"); kit.Check("chkArmorEquipped", false);
					foreach (string part in new[] { "upgrade", "case" })
					{
						kit.Select("treArmor", part); kit.Check("chkArmorEquipped", false); kit.Check("chkArmorEquipped", true);
					}
				}) },
			{ "all armor, put on twice", Of(TwoSuits, kit =>
				{
					kit.SelectFirstGroup("treArmor");
					FormHost.Click(kit.Form, "cmdArmorEquipAll_Click"); FormHost.Click(kit.Form, "cmdArmorEquipAll_Click");
				}) },
			{ "all armor, taken off", Of(TwoSuits, kit => { kit.SelectFirstGroup("treArmor"); FormHost.Click(kit.Form, "cmdArmorUnEquipAll_Click"); }) },
			{ "all armor, in another group", Of(kit =>
				{
					TwoSuits(kit);
					kit.Character.ArmorBundles.Add("shelf");
					kit.Get<Armor>("suit").Location = "shelf";
				}, kit => { kit.SelectFirstGroup("treArmor"); FormHost.Click(kit.Form, "cmdArmorUnEquipAll_Click"); }) },
			{ "armor, selected mod after one that is off", Of(TwoSuits, kit => { kit.Select("treArmor", "spare"); kit.Select("treArmor", "upgrade"); }) },
			{ "armor, selected gear after one that is off", Of(TwoSuits, kit => { kit.Select("treArmor", "spare"); kit.Select("treArmor", "case"); }) },
			{ "armor, selected part that is off after one that is on", Of(kit =>
				{
					Suit(kit);
					kit.Get<ArmorMod>("upgrade").Equipped = false;
					TakeOff(kit, "upgrade", Improvement.ImprovementSource.ArmorMod);
				}, kit => { kit.Select("treArmor", "suit"); kit.Select("treArmor", "upgrade"); }) },
			{ "armor, rated mod and gear", Of(Suit, kit =>
				{
					kit.Select("treArmor", "upgrade"); kit.Rate("nudArmorRating", 2);
					kit.Select("treArmor", "case"); kit.Rate("nudArmorRating", 1);
				}, true) },
			{ "armor, rated mod and gear while it is off", Of(Suit, kit =>
				{
					kit.Select("treArmor", "suit"); kit.Check("chkArmorEquipped", false);
					kit.Select("treArmor", "upgrade"); kit.Rate("nudArmorRating", 2);
					kit.Select("treArmor", "case"); kit.Rate("nudArmorRating", 1);
				}, true) },
			{ "implant, rated", Of(Implants, kit => { kit.Select("treCyberware", "toner"); kit.Rate("nudCyberwareRating", 1); }, true) },
			{ "implant, rated gear in it", Of(kit =>
				{
					Implants(kit);
					kit.AddGear("plugin", "Face Case", 2, kit.Get<Cyberware>("arm").Gear);
				}, kit => { kit.Select("treCyberware", "plugin"); kit.Rate("nudCyberwareRating", 1); }, true) },
			{ "gear, taken off and put on with a plugin that is off", Of(kit =>
				{
					Gear box = kit.AddGear("case", "Face Case", 2, kit.Character.Gear);
					kit.AddGear("soft", "Datasoft", 1, box, "Fish");
					kit.AddGear("amplifier", "Neural Amplifiers, Recall", 1, box).Equipped = false;
					TakeOff(kit, "amplifier", Improvement.ImprovementSource.Gear);
				}, kit => { kit.Select("treGear", "case"); kit.Check("chkGearEquipped", false); kit.Check("chkGearEquipped", true); }) },
			{ "gear, taken off with its plugins", Of(
				kit => kit.AddGear("soft", "Datasoft", 1, kit.AddGear("case", "Face Case", 2, kit.Character.Gear), "Fish"),
				kit => { kit.Select("treGear", "case"); kit.Check("chkGearEquipped", false); }) },
			{ "gear, rated", Of(kit => kit.AddGear("case", "Face Case", 2, kit.Character.Gear),
				kit => { kit.Select("treGear", "case"); kit.Rate("nudGearRating", 1); }, true) },
			{ "gear, rated focus that is not bound", Of(Foci, kit => { kit.Select("treGear", "power"); kit.Rate("nudGearRating", 1); }, true) },
			{ "focus, bound", Of(Foci, kit => kit.Bind("power", true)) },
			{ "focus, bound and freed", Of(Foci, kit => { kit.Bind("power", true); kit.Bind("power", false); }) },
			{ "focus, bound while it is off", Of(kit => { Foci(kit); kit.Get<Gear>("power").Equipped = false; }, kit => kit.Bind("power", true)) },
			{ "focus, dragged into other gear", Of(Foci, kit => { kit.Bind("power", true); kit.DragInto("power", "bag"); }) },
			{ "stack, of two", Of(Foci, Stack("power", "health")) },
			{ "stack, bound", Of(Foci, kit => { Stack("power", "health")(kit); kit.Bind("stack", true); }) },
			{ "stack, bound and freed", Of(Foci, kit => { Stack("power", "health")(kit); kit.Bind("stack", true); kit.Bind("stack", false); }) },
			{ "stack, bound and taken off", Of(Foci, kit => { StackAndBind(kit); kit.Check("chkGearEquipped", false); }) },
			{ "stack, bound, taken off and put on", Of(Foci, kit => { StackAndBind(kit); kit.Check("chkGearEquipped", false); kit.Check("chkGearEquipped", true); }) },
			{ "focus, dragged into other gear and freed", Of(Foci, kit => { kit.Bind("power", true); kit.DragInto("power", "bag"); kit.Free("power"); }) },
			{ "focus, in other gear after adding plugins", Of(Foci, kit =>
				{
					kit.AddGear("inner", "Power Focus", 3, kit.Get<Gear>("bag"));
					kit.Select("treGear", "bag");
					FormHost.Click(kit.Form, "tsGearAddAsPlugin_Click");
				}) },
			{ "focus, at the limit in other gear and another bound", Of(kit =>
				{
					Foci(kit);
					kit.Character.Karma = 1000;
					kit.Get<Gear>("combat").MaxRating = kit.Character.MAG.TotalValue * 5;
					kit.Get<Gear>("combat").Rating = kit.Character.MAG.TotalValue * 5;
				}, kit => { kit.Bind("combat", true); kit.DragInto("combat", "bag"); kit.Bind("power", true); }) },
			{ "stack, dragged into other gear and freed", Of(Foci, kit => { StackAndBind(kit); kit.DragInto("stack", "bag"); kit.Free("stack"); }) },
			{ "focus, dragged into other gear, taken off and put on", Of(Foci, kit => { kit.Bind("power", true); DragAndToggle(kit, "power"); }) },
			{ "stack, dragged into other gear", Of(Foci, kit => { StackAndBind(kit); kit.DragInto("stack", "bag"); }) },
			{ "stack, dragged into other gear that is taken off", Of(Foci, kit =>
				{
					StackAndBind(kit);
					kit.DragInto("stack", "bag");
					kit.Select("treGear", "bag");
					kit.Check("chkGearEquipped", false);
				}) },
			{ "stack, dragged into other gear, taken off and put on", Of(Foci, kit => { StackAndBind(kit); DragAndToggle(kit, "stack"); }) },
			{ "stack, cancelled after one", Of(Foci, Stack("power")) },
			{ "stack, too strong", Of(Foci, Stack("power", "combat")) },
			{ "stack, strong by a house rule", Of(kit => { Foci(kit); kit.Character.Options.AllowHigherStackedFoci = true; }, Stack("power", "combat")) },
			{ "stack, only one free", Of(kit => kit.AddGear("power", "Power Focus", 2, kit.Character.Gear, "", false), Stack()) },
			{ "mod, taken off", Of(Suit, kit => { kit.Select("treArmor", "upgrade"); kit.Check("chkArmorEquipped", false); }) },
			{ "gear in a weapon, taken off", Of(Scope, kit => { kit.Select("treWeapons", "case"); kit.Check("chkWeaponAccessoryInstalled", false); }) },
			{ "re-applied, bonuses that were missing", Of(WithoutBonuses, kit => FormHost.Click(kit.Form, Reapply)) },
			{ "re-applied, armor", Of(TwoSuits, kit => FormHost.Click(kit.Form, Reapply)) },
			{ "re-applied, armor with parts that are off", Of(kit =>
				{
					Suit(kit);
					kit.Get<ArmorMod>("upgrade").Equipped = false;
					TakeOff(kit, "upgrade", Improvement.ImprovementSource.ArmorMod);
					kit.Get<Armor>("suit").Gear.Single().Equipped = false;
					TakeOff(kit, "case", Improvement.ImprovementSource.Gear);
				}, kit => FormHost.Click(kit.Form, Reapply)) },
			{ "re-applied, talents with their choices", Of(Talents("Saved"), ReapplyTwice) },
			{ "re-applied, talents without a choice", Of(Talents(""), kit => FormHost.Click(kit.Form, Reapply)) },
			{ "re-applied, implants", Of(Implants, kit => FormHost.Click(kit.Form, Reapply)) },
			{ "re-applied, foci", Of(Foci, kit => { kit.Bind("power", true); FormHost.Click(kit.Form, Reapply); }) },
			{ "re-applied, gear", Of(kit =>
				{
					Gear box = kit.AddGear("case", "Face Case", 2, kit.Character.Gear);
					kit.AddGear("chip", "Datasoft", 2, kit.AddGear("soft", "Datasoft", 1, box, "Fish"), "Birds");
					Gear off = kit.AddGear("off", "Face Case", 1, kit.Character.Gear, "", false);
					off.Equipped = false;
				}, kit => FormHost.Click(kit.Form, Reapply)) },
		};

		public static IEnumerable<object[]> Names()
		{
			return new[] { Creation, Career }.SelectMany(fixture => Cases.Where(pair => fixture == Creation || !pair.Value.CreationOnly)
				.Select(pair => new object[] { fixture, pair.Key }));
		}

		[Theory]
		[MemberData(nameof(Names))]
		public void WhatTheItemsGive(string fixture, string name)
		{
			string prefix = AdditionProbe.Case(fixture, name);
			PinnedLines.AssertEqual("bonuses", Pinned.Where(pair => pair.Key == prefix).ToDictionary(pair => pair.Key, pair => pair.Value),
				new Dictionary<string, string> { { prefix, Run(fixture, Cases[name]) } });
		}

		private static string Run(string fixture, Case test)
		{
			Kit kit = null;
			string state = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				kit.Form = form;
				foreach (string tree in new[] { "treFoci", "treGear", "treCyberware", "treArmor", "treWeapons" })
					KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, tree));
				FormHost.SetClean(form);
				kit.Asked.Clear();
				test.Act(kit);
				state = kit.State();
			}, dialog => Answer(dialog, kit), character =>
			{
				kit = new Kit(character);
				test.Prepare(kit);
			}, new[] { FormHost.IDYES, FormHost.IDOK });
			// Without the questions answered with yes: those buttons follow the Windows language.
			string[] confirmed = { "Re-apply Improvements", "Un-bind Focus" };
			return state + string.Concat(result.DialogTitles.Where((title, i) => !result.DialogTexts[i].EndsWith("-> answered") && !confirmed.Contains(title))
				.Select(title => "; told " + title));
		}

		private static bool Answer(Form dialog, Kit kit)
		{
			if (dialog is frmSelectGear)
				return FormHost.CancelIfLeftOpen(dialog);
			if (!(dialog is frmSelectItem))
			{
				kit.Asked.Add("asked by " + PromptHost.Window(dialog));
				return KarmaUndoTests.EnterText(dialog) || FormHost.Confirm<Form>(dialog, () => { });
			}
			if (kit.Choices.Count == 0)
				return FormHost.CancelIfLeftOpen(dialog);
			string id = kit.Choices.Dequeue();
			return FormHost.Confirm<frmSelectItem>(dialog, () => FormHost.ControlField<ComboBox>(dialog, "cboAmmo").SelectedValue = id);
		}
	}
}
