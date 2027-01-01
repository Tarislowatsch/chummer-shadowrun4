using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What the selection windows offer a character.
	[Collection(AppHost.Collection)]
	public class OfferDialogTests
	{
		private static readonly Dictionary<string, Func<Form>> Windows = new Dictionary<string, Func<Form>>
		{
			{ "powers | human", () => CritterPowers("Human", "Metahuman") },
			{ "powers | free spirit", () => CritterPowers("Free Spirit", "Special") },
			{ "powers | shapeshifter", () => CritterPowers("Bear Shapeshifter", "Shapeshifter") },
			{ "powers | A.I.", () => CritterPowers("A.I.", "A.I.s") },
			{ "powers | free sprite", () => CritterPowers("Courier Sprite", "Free Sprite", true) },
			{ "powers | sprite", () => CritterPowers("Courier Sprite", "Sprites", true) },
			{ "powers | toxic critter", () => CritterPowers("Borax Burro", "Toxic Critters", true) },
			{ "powers | spirit", () => CritterPowers("Spirit of Air", "Spirits", true) },
			{ "powers | spirit that materializes", () => CritterPowers("Spirit of Air", "Spirits", true, "Materialization") },
			{ "powers | spirit that possesses", () => CritterPowers("Spirit of Air", "Spirits", true, "Possession") },
			{ "powers | technocritter", () => CritterPowers("Ahi", "Technocritters", true) },
			{ "powers | protosapient", () => CritterPowers("Daemon", "Protosapients", true) },
			{ "powers | spirit with another power", () => CritterPowers("Spirit of Air", "Spirits", true, "Accident") },
			{ "forms | human", () => new frmSelectProgram(Of("Human", "Metahuman")) },
			{ "forms | biowire", () => new frmSelectProgram(With("Human", character =>
				character.Metamagics.Add(new Metamagic(character) { Name = "Biowire" }))) },
			{ "forms | ignores rules", () => new frmSelectProgram(With("Human", character => character.IgnoreRules = true)) },
			{ "forms | autosofts", () => new frmSelectProgram(With("Human", character => character.Options.TechnomancerAllowAutosoft = true)) },
			{ "forms | machine sprite", () =>
				{
					Character sprite = Of("Machine Sprite", "Sprites", true);
					sprite.Options.TechnomancerAllowAutosoft = true;
					return new frmSelectProgram(sprite);
				} },
			{ "forms | sprite", () => new frmSelectProgram(Of("Courier Sprite", "Sprites", true)) },
			{ "forms | critter", () => new frmSelectProgram(Of("Spirit of Air", "Spirits", true)) },
			{ "forms | search", () => Searching(new frmSelectProgram(Human()), "a") },
			{ "forms | search with biowire", () => Searching(new frmSelectProgram(With("Human", character =>
				character.Metamagics.Add(new Metamagic(character) { Name = "Biowire" }))), "soft") },
			{ "forms | search ignoring rules", () => Searching(new frmSelectProgram(With("Human", character => character.IgnoreRules = true)), "soft") },
			{ "forms | search for a sprite", () => Searching(new frmSelectProgram(Of("Courier Sprite", "Sprites", true)), "a") },
			{ "qualities | A.I. search", () => Searching(new frmSelectQuality(Of("A.I.", "A.I.s")), "bio") },
			{ "gear | mook", () => Gears(form => form.Offer.AddonCategories = new[] { "Mook", "Program Options" }) },
			{ "options | none", () => new frmSelectProgramOption(Of("Human", "Metahuman")) },
			{ "options | Hacking", () => new frmSelectProgramOption(Of("Human", "Metahuman")) { ProgramCategory = "Hacking" } },
			{ "skills | all", () => new frmSelectSkill(Gunner()) },
			{ "skills | group", () => new frmSelectSkill(Gunner()) { Filter = new SkillFilter { SkillGroup = "Firearms" } } },
			{ "skills | category", () => new frmSelectSkill(Gunner()) { Filter = new SkillFilter { Category = "Combat Active" } } },
			{ "skills | without categories", () => new frmSelectSkill(Gunner()) { Filter = new SkillFilter { ExcludedCategories = "Combat Active, Magical Active" } } },
			{ "skills | some", () => new frmSelectSkill(Gunner()) { Filter = new SkillFilter { Skills = "Pistols, Dodge,Exotic Ranged Weapon" } } },
			{ "skills | one", () => new frmSelectSkill(Gunner()) { OnlySkill = "Pistols" } },
			{ "skills | one exotic", () => new frmSelectSkill(Gunner()) { OnlySkill = "Exotic Ranged Weapon (Lasers)" } },
			{ "skills | knowledge", () => new frmSelectSkill(Gunner()) { ShowKnowledgeSkills = true } },
			{ "groups | all", () => new frmSelectSkillGroup() },
			{ "groups | without categories", () => new frmSelectSkillGroup { ExcludeCategory = "Combat Active, Technical Active" } },
			{ "groups | one", () => new frmSelectSkillGroup { OnlyGroup = "Firearms" } },
			{ "cyberware | all", () => Ware() },
			{ "cyberware | modular", () => Ware(form => form.AllowModularPlugins = true) },
			{ "cyberware | subsystems", () => Ware(form => form.ShowOnlySubsystems = true) },
			{ "cyberware | plugins of an alphaware piece", () => Ware(form =>
				{
					form.ShowOnlySubsystems = true;
					form.SetGrade = "Alphaware";
					form.LockGrade();
				}) },
			{ "cyberware | adapsin", () => new frmSelectCyberware(With("Human", character => character.Improvements.Add(
				new Improvement { ImproveType = Improvement.ImprovementType.Adapsin, Enabled = true }))) },
			{ "cyberware | search", () => Searching(Ware(), "eye") },
			{ "cyberware | modular search", () => Searching(Ware(form => form.AllowModularPlugins = true), "hand") },
			{ "cyberware | search for a subsystem", () => Searching(Ware(form => form.ShowOnlySubsystems = true), "eye") },
			{ "bioware | all", () => Ware(form => form.WindowMode = frmSelectCyberware.Mode.Bioware) },
			{ "bioware | search for a symbiont", () => Searching(Ware(form =>
				{
					form.WindowMode = frmSelectCyberware.Mode.Bioware;
					form.SetGrade = "Alphaware";
				}), "carapace") },
			{ "gear | all", () => Gears() },
			{ "gear | categories", () => Gears(form => form.Offer.AllowedCategories = new[] { "Ammunition", "Commlink Upgrade", "Simsense" }) },
			{ "gear | hidden category", () => Gears(form => form.Offer.AllowedCategories = new[] { "Commlink Module", "Vision Enhancements" }) },
			{ "gear | further category", () => Gears(form => { form.Offer.AllowedCategories = new[] { "Simsense" }; form.Offer.AddonCategories = new[] { "Ammunition", "Tools" }; }) },
			{ "gear | armor plugins", () => Gears(form => form.Offer.OnlyForArmor = true) },
			{ "gear | holders", () => Gears(form => form.Offer.OnlyStandalone = true) },
			{ "gear | commlink", () => Gears(form => SetCommlink(form, 2, 3, 1, 4)) },
			{ "gear | operating system", () => Gears(form =>
				{
					form.Offer.AllowedCategories = new[] { "Commlink Operating System Upgrade" };
					form.Offer.LimitToUpgradesOf(new OperatingSystem(Human()) { Category = "Commlink Operating System", Firewall = 8, System = 7 });
				}) },
			{ "gear | custom commlink", () => Gears(form => SetCommlink(form, 0, 0, 0, 0)) },
			{ "gear | response 0", () => Gears(form => SetCommlink(form, 0, 3, 0, 0)) },
			{ "gear | search", () => Searching(Gears(), "sens") },
			{ "gear | search for armor", () => Searching(Gears(form => form.Offer.OnlyForArmor = true), "sens") },
			{ "gear | search in categories", () => Searching(Gears(form => form.Offer.AllowedCategories = new[] { "Sensors" }), "sens") },
			{ "gear | search for holders", () => Searching(Gears(form => form.Offer.OnlyStandalone = true), "micro") },
			{ "gear | search for an upgrade", () => Searching(Gears(form => SetCommlink(form, 2, 3, 1, 4)), "response") },
			{ "armor mods | none", () => new frmSelectArmorMod(Human()) },
			{ "armor mods | helmets", () => new frmSelectArmorMod(Human()) { AllowedCategories = "Full Body Armor,Helmets" } },
			{ "armor mods | military armor", () => new frmSelectArmorMod(Human()) { AllowedCategories = "Military Grade Armor" } },
			{ "armor mods | military armor, core rules", () => new frmSelectArmorMod(CoreRulesOnly()) { AllowedCategories = "Military Grade Armor" } },
			{ "vehicle mods | rating 0", () => new frmSelectVehicleMod(Human()) { DeviceRating = 0 } },
			{ "vehicle mods | rating 3", () => new frmSelectVehicleMod(Human()) { DeviceRating = 3 } },
			{ "vehicle mods | modular", () => new frmSelectVehicleMod(Human()) { DeviceRating = 3, HasModularElectronics = true } },
			{ "vehicle mods | search", () => Searching(new frmSelectVehicleMod(Human()) { DeviceRating = 3 }, "armor") },
			{ "weapon mods | all", () => new frmSelectVehicleMod(Human()) { InputFile = "weapons" } },
			{ "accessories | none", () => new frmSelectWeaponAccessory(Human()) },
			{ "accessories | barrel", () => new frmSelectWeaponAccessory(Human()) { AllowedMounts = "Barrel" } },
			{ "accessories | two mounts", () => new frmSelectWeaponAccessory(Human()) { AllowedMounts = "Under/Top" } },
			{ "qualities | human", () => new frmSelectQuality(Human()) },
			{ "qualities | A.I.", () => new frmSelectQuality(Of("A.I.", "A.I.s")) },
			{ "qualities | A.I. without limit", () => Unlimited(new frmSelectQuality(Of("A.I.", "A.I.s"))) },
			{ "qualities | search", () => Searching(new frmSelectQuality(Human()), "bio") },
			{ "qualities | metagenetic", () => Metagenetic(new frmSelectQuality(Human())) },
			{ "qualities | metagenetic search", () => Searching(Metagenetic(new frmSelectQuality(Human())), "bio") },
			{ "qualities | only negative", () => new frmSelectQuality(Human()) { ForceCategory = "Negative" } },
			{ "qualities | only negative search", () => Searching(new frmSelectQuality(Human()) { ForceCategory = "Negative" }, "bio") },
			{ "metamagics | magician", () => Metamagics(character => character.MagicianEnabled = true) },
			{ "metamagics | adept", () => Metamagics(character => character.AdeptEnabled = true) },
			{ "metamagics | mystic adept", () => Metamagics(character => character.AdeptEnabled = character.MagicianEnabled = true) },
			{ "metamagics | no magic", () => Unlimited(new frmSelectMetamagic(Human())) },
			{ "echoes | all", () => Unlimited(new frmSelectMetamagic(Human()) { WindowMode = frmSelectMetamagic.Mode.Echo }) },
			{ "mentors | all", () => new frmSelectMentorSpirit(Human()) },
			{ "mentors | core rules", () => new frmSelectMentorSpirit(CoreRulesOnly()) },
			{ "mentors | paragons", () => new frmSelectMentorSpirit(Human()) { XmlFile = "paragons.xml" } },
			{ "adept powers | all", () => new frmSelectPower(Human()) },
			{ "adept powers | search", () => Searching(new frmSelectPower(Human()), "combat") },
		};

		// - per category: the number of entries, the first and the last of them
		// - the hash covers every entry with its shown name
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{ "powers | human", "Mundane: 21 Adaptive Camouflage to Wall Walking #3EE73400; Paranormal: 72 Accident to Weather Control #1AE4661C; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | free spirit", "Allowed Optional Powers: 34 Accident to Weather Control #915DD975; Free Spirit: 34 Accident to Weather Control #915DD975; Mundane: 34 Accident to Weather Control #915DD975; Paranormal: 34 Accident to Weather Control #915DD975; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | shapeshifter", "Mundane: 21 Adaptive Camouflage to Wall Walking #3EE73400; Paranormal: 72 Accident to Weather Control #1AE4661C; Shapeshifter: 6 Shift (Drake) to Shift (Troll) #F826BA24; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | A.I.", "Emergent: 42 Anthropomorphism to Watermark #FECC6F4E; Mundane: 21 Adaptive Camouflage to Wall Walking #3EE73400; Paranormal: 72 Accident to Weather Control #1AE4661C; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | free sprite", "Echoes: 34 Acceleration to Widget Crafting #139505B4; Emergent: 42 Anthropomorphism to Watermark #FECC6F4E; Mundane: 21 Adaptive Camouflage to Wall Walking #3EE73400; Paranormal: 72 Accident to Weather Control #1AE4661C; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | sprite", "Emergent: 42 Anthropomorphism to Watermark #FECC6F4E; Mundane: 21 Adaptive Camouflage to Wall Walking #3EE73400; Paranormal: 72 Accident to Weather Control #1AE4661C; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | toxic critter", "Allowed Optional Powers: 3 Corrosive Spit to Natural Weapon #7450930B; Mundane: 3 Corrosive Spit to Natural Weapon #7450930B; Paranormal: 3 Corrosive Spit to Natural Weapon #7450930B; Toxic Critter Powers: 19 Anaphylaxis to Venom #8DAF16A1; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | spirit", "Allowed Optional Powers: 17 Accident to Search #2FAF3B9E; Mundane: 17 Accident to Search #2FAF3B9E; Paranormal: 17 Accident to Search #2FAF3B9E; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | spirit that materializes", "Allowed Optional Powers: 14 Accident to Search #92C446AD; Mundane: 14 Accident to Search #92C446AD; Paranormal: 14 Accident to Search #92C446AD; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | spirit that possesses", "Allowed Optional Powers: 14 Accident to Search #92C446AD; Mundane: 14 Accident to Search #92C446AD; Paranormal: 14 Accident to Search #92C446AD; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | technocritter", "Emergent: 42 Anthropomorphism to Watermark #FECC6F4E; Mundane: 21 Adaptive Camouflage to Wall Walking #3EE73400; Paranormal: 72 Accident to Weather Control #1AE4661C; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | protosapient", "Emergent: 42 Anthropomorphism to Watermark #FECC6F4E; Mundane: 21 Adaptive Camouflage to Wall Walking #3EE73400; Paranormal: 72 Accident to Weather Control #1AE4661C; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "powers | spirit with another power", "Allowed Optional Powers: 16 Astral Form to Search #872762BD; Mundane: 16 Astral Form to Search #872762BD; Paranormal: 16 Astral Form to Search #872762BD; Weakness: 10 Allergy to Vulnerability #1C009340" },
			{ "forms | human", "65 Advanced to Tactical AR Software\\Tacsoft #D2F1DC46" },
			{ "forms | biowire", "69 Advanced to Tactical AR Software\\Tacsoft #D6F98FAE" },
			{ "forms | ignores rules", "69 Advanced to Tactical AR Software\\Tacsoft #D6F98FAE" },
			{ "forms | autosofts", "76 Advanced to Tactical AR Software\\Tacsoft #024F2B95" },
			{ "forms | machine sprite", "16 Autosoft to Hacking\\Medic #A8E07B17" },
			{ "forms | sprite", "7 Common Use to Hacking\\Exploit #EA86A0A8" },
			{ "forms | critter", "65 Advanced to Tactical AR Software\\Tacsoft #D2F1DC46" },
			{ "forms | search", "45 Advanced to Tactical AR Software\\Tacsoft #209005DC" },
			{ "forms | search with biowire", "17 Sensor Software to Tactical AR Software\\Tacsoft #1C63C938" },
			{ "forms | search ignoring rules", "17 Sensor Software to Tactical AR Software\\Tacsoft #1C63C938" },
			{ "forms | search for a sprite", "3 Common Use to Common Use\\Scan #F8C3F53A" },
			{ "qualities | A.I. search", "nothing" },
			{ "gear | mook", "106 categories #6350CC64" },
			{ "options | none", "nothing" },
			{ "options | Hacking", "18 Area to Viral Resistance #9ECAD5FD" },
			{ "skills | all", "76 Aeronautics Mechanic to VetTech #2D72E6F0" },
			{ "skills | group", "3 Automatics to Pistols #ABE6E3F3" },
			{ "skills | category", "11 Archery to Unarmed Combat #892F4643" },
			{ "skills | without categories", "55 Aeronautics Mechanic to VetTech #B40BFD03" },
			{ "skills | some", "3 Dodge to Pistols #33F6E87F" },
			{ "skills | one", "1 Pistols" },
			{ "skills | one exotic", "1 Exotic Ranged Weapon (Lasers)" },
			{ "skills | knowledge", "1 History" },
			{ "groups | all", "14 Animal Husbandry to Tasking #5B89D40E" },
			{ "groups | without categories", "8 Animal Husbandry to Tasking #91C9C24C" },
			{ "groups | one", "1 Firearms" },
			{ "cyberware | all", "Headware: 27 Attention Coprocessor to Voice Modulator (Secondary Pattern) #13550C6A in 6 grades at Standard; Eyeware: 21 Cybereyes Basic System to Vision Magnification #F20E626D in 6 grades at Standard; Earware: 10 Audio Enhancement to Spatial Recognizer #DD4F2636 in 6 grades at Standard; Biodrone Control: 5 CAST to TRACES #0D51A1E9 in 6 grades at Standard; Bodyware: 40 Auto-Injector (One-shot) to Wired Reflexes #10BEE79F in 6 grades at Standard; Cyberlimb: 17 Jigsaw Skull to Synthetic Torso #B54499C0 in 6 grades at Standard; Cyberlimb Enhancement: 17 Armor to Rotational Joints #50776D46 in 6 grades at Standard; Cyberlimb Accessory: 11 Cyber Holster to Telescoping Cyberlimb #9B279ABD in 6 grades at Standard; Cyberweapon: 27 Arm Blade to Taser #0B466861 in 6 grades at Standard; Cosmetic Modification: 13 Cybergland to Wet Sheath #77DA9DA5 in 6 grades at Standard; Cosmetic Implant: 7 Breast Implants to Retractable Horn Implants #6E91BF87 in 6 grades at Standard; Nanocybernetics: 7 Dynamic Handprints to Voice Mimic #5146BA17 in 6 grades at Standard" },
			{ "cyberware | modular", "Headware: 27 Attention Coprocessor to Voice Modulator (Secondary Pattern) #13550C6A in 6 grades at Standard; Eyeware: 21 Cybereyes Basic System to Vision Magnification #F20E626D in 6 grades at Standard; Earware: 10 Audio Enhancement to Spatial Recognizer #DD4F2636 in 6 grades at Standard; Biodrone Control: 5 CAST to TRACES #0D51A1E9 in 6 grades at Standard; Bodyware: 40 Auto-Injector (One-shot) to Wired Reflexes #10BEE79F in 6 grades at Standard; Cyberlimb: 17 Jigsaw Skull to Synthetic Torso #B54499C0 in 6 grades at Standard; Cyberlimb Enhancement: 17 Armor to Rotational Joints #50776D46 in 6 grades at Standard; Cyberlimb Accessory: 11 Cyber Holster to Telescoping Cyberlimb #9B279ABD in 6 grades at Standard; Cyberweapon: 27 Arm Blade to Taser #0B466861 in 6 grades at Standard; Cosmetic Modification: 13 Cybergland to Wet Sheath #77DA9DA5 in 6 grades at Standard; Cosmetic Implant: 7 Breast Implants to Retractable Horn Implants #6E91BF87 in 6 grades at Standard; Modular Plug-In: 12 Built-in Medkit to Welding Laser #3BFE4DDA in 6 grades at Standard; Nanocybernetics: 7 Dynamic Handprints to Voice Mimic #5146BA17 in 6 grades at Standard" },
			{ "cyberware | subsystems", "Headware: 12 Commlink to Ultrasound Sensor #46C4600F in 6 grades at Standard; Eyeware: 19 Eye Laser Designator to Vision Magnification #6A57695A in 6 grades at Standard; Earware: 9 Audio Enhancement to Spatial Recognizer #3FCCDB87 in 6 grades at Standard; Biodrone Control: nothing in 6 grades at Standard; Bodyware: 18 Auto-Injector (One-shot) to Smuggling Compartment #67C5ACE3 in 6 grades at Standard; Cyberlimb: nothing in 6 grades at Standard; Cyberlimb Enhancement: 17 Armor to Rotational Joints #50776D46 in 6 grades at Standard; Cyberlimb Accessory: 11 Cyber Holster to Telescoping Cyberlimb #9B279ABD in 6 grades at Standard; Cyberweapon: 27 Arm Blade to Taser #0B466861 in 6 grades at Standard; Cosmetic Modification: 13 Cybergland to Wet Sheath #77DA9DA5 in 6 grades at Standard; Cosmetic Implant: 7 Breast Implants to Retractable Horn Implants #6E91BF87 in 6 grades at Standard; Nanocybernetics: 1 Nanohive in 6 grades at Standard" },
			{ "cyberware | plugins of an alphaware piece", "Headware: 12 Commlink to Ultrasound Sensor #46C4600F in 6 grades, fixed at Alphaware; Eyeware: 19 Eye Laser Designator to Vision Magnification #6A57695A in 6 grades, fixed at Alphaware; Earware: 9 Audio Enhancement to Spatial Recognizer #3FCCDB87 in 6 grades, fixed at Alphaware; Biodrone Control: nothing in 6 grades, fixed at Alphaware; Bodyware: 18 Auto-Injector (One-shot) to Smuggling Compartment #67C5ACE3 in 6 grades, fixed at Alphaware; Cyberlimb: nothing in 6 grades, fixed at Alphaware; Cyberlimb Enhancement: 17 Armor to Rotational Joints #50776D46 in 6 grades, fixed at Alphaware; Cyberlimb Accessory: 11 Cyber Holster to Telescoping Cyberlimb #9B279ABD in 6 grades, fixed at Alphaware; Cyberweapon: 27 Arm Blade to Taser #0B466861 in 6 grades, fixed at Alphaware; Cosmetic Modification: 13 Cybergland to Wet Sheath #77DA9DA5 in 6 grades, fixed at Alphaware; Cosmetic Implant: 7 Breast Implants to Retractable Horn Implants #6E91BF87 in 6 grades, fixed at Alphaware; Nanocybernetics: 1 Nanohive in 6 grades, fixed at Alphaware" },
			{ "cyberware | adapsin", "Headware: 27 Attention Coprocessor to Voice Modulator (Secondary Pattern) #13550C6A in 12 grades at Standard; Eyeware: 21 Cybereyes Basic System to Vision Magnification #F20E626D in 12 grades at Standard; Earware: 10 Audio Enhancement to Spatial Recognizer #DD4F2636 in 12 grades at Standard; Biodrone Control: 5 CAST to TRACES #0D51A1E9 in 12 grades at Standard; Bodyware: 40 Auto-Injector (One-shot) to Wired Reflexes #10BEE79F in 12 grades at Standard; Cyberlimb: 17 Jigsaw Skull to Synthetic Torso #B54499C0 in 12 grades at Standard; Cyberlimb Enhancement: 17 Armor to Rotational Joints #50776D46 in 12 grades at Standard; Cyberlimb Accessory: 11 Cyber Holster to Telescoping Cyberlimb #9B279ABD in 12 grades at Standard; Cyberweapon: 27 Arm Blade to Taser #0B466861 in 12 grades at Standard; Cosmetic Modification: 13 Cybergland to Wet Sheath #77DA9DA5 in 12 grades at Standard; Cosmetic Implant: 7 Breast Implants to Retractable Horn Implants #6E91BF87 in 12 grades at Standard; Nanocybernetics: 7 Dynamic Handprints to Voice Mimic #5146BA17 in 12 grades at Standard" },
			{ "cyberware | search", "12 Cybereyes Basic System [Eyeware]=Cybereyes Basic System to Single Cybereye [Eyeware]=Single Cybereye #A577D368 in 6 grades at Standard" },
			{ "cyberware | modular search", "10 Cyberlimb Casemod Hand [Cosmetic Modification]=Cyberlimb Casemod Hand to Synthetic Hand [Cyberlimb]=Synthetic Hand #DA40A028 in 6 grades at Standard" },
			{ "cyberware | search for a subsystem", "10 Eye Dart [Cyberweapon]=Eye Dart to Single Cybereye [Eyeware]=Single Cybereye #EE1FB3EE in 6 grades at Standard" },
			{ "bioware | all", "Basic: 47 Adrenal Regulator to Vocal Range Enhancer #BD5DEB2E in 5 grades at Standard; Biosculpting: 7 Biosculpting, Metatype Change to Biosculpting, Sex Change #C5356F87 in 5 grades at Standard; Cosmetic: 9 Chameleon Skin to Skin Pigmentation + Biotattoos #08BD8954 in 5 grades at Standard; Cultured: 12 Cerebral Booster to Trauma Damper #9D2620DA in 4 grades at Standard; Endosymbiont: 6 Booster to Stalwart #5B86EFA9 in 5 grades at Standard; Genetech: Genetic Restoration: 8 Age Rejuvenation, Léonization to Revitalization #196D0623 in 5 grades, fixed at Standard; Genetech: Phenotype Adjustments: 9 DNA Masking, Genewipe to Phenotypic Alteration, Print Removal #31A82E37 in 5 grades, fixed at Standard; Genetech: Transgenics: 26 Enhanced Protein Exchange, Adapsin to Transgenic Alteration, Animal Features #2D55739D in 5 grades, fixed at Standard; Genetic Infusions: 4 Braveheart to Sideways #F5F34A60 in 5 grades, fixed at Standard; Organs and Limbs: 14 Eye to Spinal Cord #99EC6932 in 5 grades at Standard; Symbiont: 3 Carapace to Sac #277D7B5E in 5 grades, fixed at Standard" },
			{ "bioware | search for a symbiont", "1 Carapace [Symbiont]=Carapace in 5 grades, fixed at Standard" },
			{ "gear | all", "104 categories #BB7CD394" },
			{ "gear | categories", "Ammunition: 242 Ammo Drum/Box to Vehicle Missile: Trafalgar Anti-Ship Missile #E0F2D439; Commlink Upgrade: 20 Response 1 to Signal 9 #5950D512; Simsense: 3 BTL Recording to VR Game #110F59AF" },
			{ "gear | hidden category", "Vision Enhancements: 14 Cryptochromic to Vision Magnification #4EC2BEFC" },
			{ "gear | further category", "Ammunition: 242 Ammo Drum/Box to Vehicle Missile: Trafalgar Anti-Ship Missile #E0F2D439; Simsense: 3 BTL Recording to VR Game #110F59AF; Tools: 15 Chemistry Facility to Tool Shop #38D667EB" },
			{ "gear | armor plugins", "Audio Enhancements: 3 Audio Enhancement to Spatial Recognizer #E587AE18; B&E Gear: 3 Autopicker to Wire Clippers #28744558; Biotech: 2 Biomonitor to Medkit #2011AA85; Camping and Survival Gear: 5 Climbing Gear to Survival Kit #0F916DEC; Commlink: 16 CMT Clip to Transys Cybernaut #441719FD; Commlink Accessories: 3 Sim Module (Cold) to Simrig #0A8EF070; Communications: 3 Jammer, Area to Micro-Transceiver #2A1F5DFC; Electronics and Sensor Options: 1 Skinlink; Nanotech: 1 Savior Medkit; Odds and Ends: 2 Concealable Holster to Quick-Draw Holster #6AE322ED; Peripherals: 7 Average Peripheral to Smart Peripheral #4E931192; RFID Tags: 4 Security Tags to Stealth Tags #E3AB6F35; Sensor Functions: 22 Atmosphere Sensor to Ultrawideband Radar #DFC66192; Tools: 1 Tool Kit; Vision Enhancements: 14 Cryptochromic to Vision Magnification #4EC2BEFC" },
			{ "gear | holders", "99 categories #492C22E6" },
			{ "gear | commlink", "Commlink Operating System Upgrade: 15 Firewall 10 to System 9 #F2A39981; Commlink Upgrade: 4 Response 3 to Signal 5 #4FABE3F3" },
			{ "gear | operating system", "Commlink Operating System Upgrade: 5 Firewall 10 to System 9 #25959ABC" },
			{ "gear | custom commlink", "Commlink Operating System Upgrade: 20 Firewall 1 to System 9 #3FB82E9E; Commlink Upgrade: 20 Response 1 to Signal 9 #5950D512" },
			{ "gear | response 0", "Commlink Operating System Upgrade: 20 Firewall 1 to System 9 #3FB82E9E; Commlink Upgrade: 4 Response 1 to Signal 5 #71FE1210" },
			{ "gear | search", "35 Ammo: Sensor Rounds [Ammunition]=Ammo: Sensor Rounds^Ammunition to Vehicle Sensor [Sensors]=Vehicle Sensor^Sensors #018EC762" },
			{ "gear | search for armor", "5 Atmosphere Sensor [Sensor Functions]=Atmosphere Sensor^Sensor Functions to Sensor Tags [RFID Tags]=Sensor Tags^RFID Tags #24719AE9" },
			{ "gear | search in categories", "11 Extra-Large Vehicle Sensor [Sensors]=Extra-Large Vehicle Sensor^Sensors to Vehicle Sensor [Sensors]=Vehicle Sensor^Sensors #128F8F15" },
			{ "gear | search for holders", "17 Alchemy Microlab [Enchanting Tools]=Alchemy Microlab^Enchanting Tools to Subvocal Microphone [Commlink Accessories]=Subvocal Microphone^Commlink Accessories #10B645E5" },
			{ "gear | search for an upgrade", "2 Response 3 [Commlink Upgrade]=Response 3^Commlink Upgrade to Response 4 [Commlink Upgrade]=Response 4^Commlink Upgrade #7EFB4EEC" },
			{ "armor mods | none", "30 AR Enhanced to YNT SoftWeave #6B7DAB0F" },
			{ "armor mods | helmets", "31 AR Enhanced to YNT SoftWeave #E9E42851" },
			{ "armor mods | military armor", "54 AR Enhanced to YNT SoftWeave #08C04A19" },
			{ "armor mods | military armor, core rules", "19 Biomonitor to Thermal Damping #54D4AB5B" },
			{ "vehicle mods | rating 0", "298 Additional Fuel Tank to Zapper Strip #E016B97F" },
			{ "vehicle mods | rating 3", "292 Additional Fuel Tank to Zapper Strip #6C373363" },
			{ "vehicle mods | modular", "302 Additional Fuel Tank to Zapper Strip #8B2ADA36" },
			{ "vehicle mods | search", "57 Armor, Concealed to Weapon Mount (Reinforced, Internal, Turret, Armored) #7B16AE75" },
			{ "weapon mods | all", "99 Additional Clip to Weapon Focus #681CAF01" },
			{ "accessories | none", "39 Advanced Safety System to Weapon Personality #3B05AAAE" },
			{ "accessories | barrel", "47 Advanced Safety System to Weapon Personality #87C1CE8B" },
			{ "accessories | two mounts", "59 Advanced Safety System to Weapon Personality #53A7F1EA" },
			{ "qualities | human", "Positive: 140 Adept to Will to Live (Rating 3) #0F03B253; Negative: 178 Addiction (Burnout) to Will to Die #08EEEF27" },
			{ "qualities | A.I.", "Positive: 27 Aptitude to Spawn #A81DF8C4; Negative: 28 Addiction (Burnout) to Uneducated #9858B9C4" },
			{ "qualities | A.I. without limit", "Positive: 258 360-degree Eyesight to Will to Live (Rating 3) #9D5DA614; Negative: 224 Addiction (Burnout) to Will to Die #0C380DB9" },
			{ "qualities | only negative", "Negative: 178 Addiction (Burnout) to Will to Die #08EEEF27" },
			{ "qualities | only negative search", "1 Biosystem Overstress [Negative]=Biosystem Overstress" },
			{ "qualities | search", "3 Biocompatability (Bioware) [Positive]=Biocompatability (Bioware) to Biosystem Overstress [Negative]=Biosystem Overstress #3BA82A4A" },
			{ "qualities | metagenetic", "Positive: 82 360-degree Eyesight to Webbed Hands and Toes #33E25F61; Negative: 49 Adiposis to Weak Immune System #634AD908" },
			{ "qualities | metagenetic search", "6 Biocompatability (Bioware) [Positive]=Biocompatability (Bioware) to Symbiosis [Negative]=Symbiosis #F2D1D61F" },
			{ "metamagics | magician", "34 Absorption to Taint #48D01DF9" },
			{ "metamagics | adept", "21 Additional Power Point to Somatic Control #ABA310F1" },
			{ "metamagics | mystic adept", "46 Absorption to Taint #CBABEF35" },
			{ "metamagics | no magic", "46 Absorption to Taint #CBABEF35" },
			{ "echoes | all", "37 Acceleration to Widget Crafting #D59632E9" },
			{ "mentors | all", "Animal: 19 Bear to Wolf #80FB5701; Other: 17 Adversary to Wise Warrior #53CCFC64; Toxic: 6 Doom to Radiation #AE755F92" },
			{ "mentors | core rules", "Animal: 10 Bear to Wolf #9FF5A549; Other: 9 Dark King to Wise Warrior #7FDBDBB3; Toxic: nothing" },
			{ "mentors | paragons", "Resonance: 17 01 to The World Tree #7CF6C3FB; Dissonance: 7 Abort to Tiamat #56A83AD8" },
			{ "adept powers | all", "89 Analytics to Wall Running #F7617F91" },
			{ "adept powers | search", "3 Combat Sense to Improved Ability (Non-Combat) #0A643153" },
		};

		[Theory]
		[InlineData("powers")]
		[InlineData("forms")]
		[InlineData("options")]
		[InlineData("skills")]
		[InlineData("groups")]
		[InlineData("cyberware")]
		[InlineData("bioware")]
		[InlineData("gear")]
		[InlineData("armor mods")]
		[InlineData("vehicle mods")]
		[InlineData("weapon mods")]
		[InlineData("accessories")]
		[InlineData("qualities")]
		[InlineData("metamagics")]
		[InlineData("mentors")]
		[InlineData("echoes")]
		[InlineData("adept powers")]
		public void AWindowOffersWhatTheRulesAllow(string kind)
		{
			PinnedLines.AssertEqual("Offers differ from the pin", kind + " | ", Pinned,
				Windows.Where(pair => pair.Key.StartsWith(kind + " | "))
					.ToDictionary(pair => pair.Key, pair => Offer(pair.Value)));
		}

		[Fact]
		public void TheOffersAreTranslated()
		{
			PinnedLines.AssertEqual("German offers differ from the pin", new[]
			{
				"Programmoption: 24 Biofeedback to Virenresistenz=Viral Resistance #2A9349D2; SimSinn: 3 BTL-Aufzeichnung=BTL Recording to VR-Spiel=VR Game #6C97BD11",
				"11 Augenarbeitslaser [Augen-Cyberware]=Eye Tool Laser to Einzelnes Cyberauge [Augen-Cyberware]=Single Cybereye #AF32D5B9 in 6 grades at Standard",
				"4 Sensor=Sensor Software to Standardprogramm\\Analyse=Analyze #F3589D69",
				"1 Exotische Fernkampfwaffe (Lasers)=Exotic Ranged Weapon (Lasers)",
				"8 Athletik=Athletics to Tierhaltung=Animal Husbandry #8B30B435",
				"Aztekisch",
			}, TranslatedLoad.InLanguage<German>("de", worker => worker.Offers()));
		}

		public sealed class German : LanguageWorker
		{
			public string[] Offers()
			{
				return new[]
				{
					Offer(() => Gears(form =>
					{
						form.Offer.AllowedCategories = new[] { "Simsense" };
						form.Offer.AddonCategories = new[] { "Program Options" };
					})),
					Offer(() => Searching(Ware(), "auge")),
					Offer(() => Searching(new frmSelectProgram(Human()), "analy")),
					Offer(() => new frmSelectSkill(Gunner()) { OnlySkill = "Exotic Ranged Weapon (Lasers)" }),
					Offer(() => new frmSelectSkillGroup { ExcludeCategory = "Combat Active, Technical Active" }),
					TraditionList.Of("traditions.xml", CoreRulesOnly().Options, "Aztec").Single(item => item.Value == "Aztec").Name,
				};
			}
		}

		[Theory]
		[InlineData("Animal", "Bear", false, false)]
		[InlineData("Animal", "Cat", true, false)]
		[InlineData("Other", "Sun", true, true)]
		public void AMentorShowsTheChoicesItHas(string category, string mentor, bool first, bool second)
		{
			Assert.Equal(first + " " + second, PromptHost.Run("choices", run =>
			{
				using (Form form = new frmSelectMentorSpirit(Human()))
				{
					FormHost.ShowQuietly(form, run);
					FormHost.Choose(form, "lstMentor", category, mentor);
					return FormHost.ControlField<ComboBox>(form, "cboChoice1").Visible + " "
						+ FormHost.ControlField<ComboBox>(form, "cboChoice2").Visible;
				}
			}));
		}

		[Theory]
		[InlineData("", true)]
		[InlineData("Ammunition", true)]
		[InlineData("Tools", false)]
		[InlineData("Ammunition,Tools", false)]
		public void OnlyAmmunitionIsBoughtInBulkForAHolder(string categories, bool expected)
		{
			Assert.Equal(expected.ToString(), PromptHost.Run("quantity", run =>
			{
				using (Form form = Gears(gears => gears.Offer.AllowedCategories = categories.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)))
				{
					FormHost.ShowQuietly(form, run);
					return FormHost.ControlField<NumericUpDown>(form, "nudGearQty").Enabled.ToString();
				}
			}));
		}

		[Theory]
		[InlineData(true, "[2]")]
		[InlineData(false, "0")]
		public void AnArmorHasItsOwnCapacities(bool armor, string expected)
		{
			Assert.Equal(expected, PromptHost.Run("capacity", run =>
			{
				using (Form form = Gears(gears => gears.Offer.OnlyForArmor = armor))
				{
					FormHost.ShowQuietly(form, run);
					FormHost.Choose(form, "lstGear", "Commlink", "Meta Link");
					return FormHost.ControlField<Label>(form, "lblCapacity").Text;
				}
			}));
		}

		[Theory]
		[InlineData("Adrenal Regulator", "Alphaware", "Alphaware of 5")]
		[InlineData("Carapace", "Standard", "Standard of 5, fixed")]
		public void TheGradeOfAnAddedImplantFollowsTheOffer(string name, string grade, string expected)
		{
			Cyberware implant = null;
			FormHost.Shared.OpenChecked(Fixtures.MagicianInCreation, (form, character) =>
			{
				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treCyberware"));
				FormHost.Pick(form, "treCyberware", implant.InternalId);
				ComboBox grades = FormHost.ControlField<ComboBox>(form, "cboCyberwareGrade");
				Assert.Equal(expected, grades.SelectedValue + " of " + grades.Items.Count + (grades.Enabled ? "" : ", fixed"));
			}, loaded: character =>
			{
				implant = CreateBaseline.NewCyberware(ProbeObjects.Data("bioware.xml", "/chummer/biowares/bioware", name), character,
					Improvement.ImprovementSource.Bioware, new List<Weapon>());
				implant.Grade = GlobalOptions.BiowareGrades.GetGrade(grade);
				character.Cyberware.Add(implant);
			});
		}

		[Theory]
		[InlineData("Free Spirit", "Accident", "0.5 -> OK Accident for 0.5")]
		[InlineData("Weakness", "Allergy", "no price -> OK Allergy for 0")]
		public void AFreeSpiritPaysForItsPowers(string category, string power, string expected)
		{
			Assert.Equal(expected, PromptHost.Run("price", run =>
			{
				using (frmSelectCritterPower form = CritterPowers("Free Spirit", "Special"))
				{
					FormHost.ShowQuietly(form, run);
					FormHost.ControlField<ComboBox>(form, "cboCategory").SelectedValue = category;
					FormHost.Pick(form, "trePowers", power);
					Label price = FormHost.ControlField<Label>(form, "lblPowerPoints");
					string shown = price.Visible ? price.Text : "no price";
					FormHost.Click(form, "cmdOK_Click");
					return shown + " -> " + form.DialogResult + " " + form.SelectedPower + " for " + form.PowerPoints;
				}
			}));
		}

		[Fact]
		public void AFixedGradeEndsWithItsEntry()
		{
			PinnedLines.AssertEqual("Grades differ from the pin", new[]
			{
				"open: Alphaware",
				"fixed entry: Standard, fixed",
				"other entry: Alphaware",
				"fixed after another choice: Standard, fixed",
				"choice: Betaware",
				"fixed category: Standard, fixed",
				"other category: Betaware",
				"transgenic: Standard, fixed",
				"other entry, transgenic: Standard, fixed",
				"not transgenic: Betaware",
				"fixed entry, no longer transgenic: Standard, fixed",
				"second-hand: Standard (Second-Hand)",
				"fixed after second-hand: Standard, fixed",
				"category without second-hand: Standard",
			}, PromptHost.Run("grades", run =>
			{
				using (Form form = Ware(ware => { ware.WindowMode = frmSelectCyberware.Mode.Bioware; ware.SetGrade = "Alphaware"; }))
				{
					FormHost.ShowQuietly(form, run);
					ComboBox grade = FormHost.ControlField<ComboBox>(form, "cboGrade");
					ComboBox category = FormHost.ControlField<ComboBox>(form, "cboCategory");
					TextBox search = FormHost.ControlField<TextBox>(form, "txtSearch");
					CheckBox transgenic = FormHost.ControlField<CheckBox>(form, "chkTransgenic");
					List<string> seen = new List<string>();
					Action<string, Action> step = (name, act) =>
					{
						act();
						seen.Add(name + ": " + grade.SelectedValue + (grade.Enabled ? "" : ", fixed"));
					};
					step("open", () => { });
					step("fixed entry", () => search.Text = "carapace");
					step("other entry", () => search.Text = "adrenal");
					grade.SelectedValue = "Betaware";
					step("fixed after another choice", () => search.Text = "carapace");
					step("choice", () => search.Text = "");
					step("fixed category", () => category.SelectedValue = "Symbiont");
					step("other category", () => category.SelectedValue = "Basic");
					step("transgenic", () => transgenic.Checked = true);
					step("other entry, transgenic", () => search.Text = "adrenal");
					step("not transgenic", () => transgenic.Checked = false);
					step("fixed entry, no longer transgenic", () =>
					{
						search.Text = "carapace";
						transgenic.Checked = true;
						transgenic.Checked = false;
					});
					search.Text = "";
					step("second-hand", () => grade.SelectedValue = "Standard (Second-Hand)");
					step("fixed after second-hand", () => category.SelectedValue = "Symbiont");
					step("category without second-hand", () => category.SelectedValue = "Cultured");
					return string.Join("\n", seen);
				}
			}).Split('\n'));
		}

		// Every shipped one with a forced grade also has a category with a fixed one.
		[Fact]
		public void AnEntryCanForceAnotherGrade()
		{
			XmlDocument data = new XmlDocument();
			data.LoadXml("<bioware><category>Basic</category><forcegrade>Alphaware</forcegrade></bioware>");

			Assert.Equal("Alphaware", ImplantOffer.FixedGradeOf(data.DocumentElement));
		}

		// Custom data adds its own categories to the shipped ones, also those that exist already.
		[Fact]
		public void ARepeatedCategoryIsOfferedOnce()
		{
			XmlDocument data = new XmlDocument();
			data.LoadXml("<chummer><categories><category translate=\"first\">Simsense</category><category>Tools</category>"
				+ "<category>Simsense</category></categories></chummer>");

			Assert.Equal(new[] { "Simsense=first", "Tools=Tools" },
				CatalogLookup.Categories(data).Select(ListItem.OfCategory).Select(item => item.Value + "=" + item.Name));
		}

		private static string Offer(Func<Form> open)
		{
			return PromptHost.Run("offer", run =>
			{
				using (Form form = open())
				{
					FormHost.ShowQuietly(form, run);
					ComboBox category = form.Controls.Find("cboCategory", true).OfType<ComboBox>().SingleOrDefault();
					bool searching = form.Controls.Find("txtSearch", true).Any(box => box.Text != "");
					if (category == null || searching)
						return Shown(form);
					string[] categories = FormHost.ListItems(category).ToArray().Select(item =>
					{
						category.SelectedValue = item.Value;
						return item.Name + ": " + Shown(form);
					}).ToArray();
					return categories.Length > 15 ? categories.Length + " categories #" + Hash(categories) : string.Join("; ", categories);
				}
			});
		}

		private static string Shown(Form form)
		{
			string[] entries = Entries(form).ToArray();
			string shown = entries.Length == 0 ? "nothing"
				: entries.Length + " " + entries.First() + (entries.Length == 1 ? "" : " to " + entries.Last() + " #" + Hash(entries));
			ComboBox grade = form.Controls.Find("cboGrade", true).OfType<ComboBox>().SingleOrDefault();
			if (grade != null)
				shown += " in " + FormHost.ListItems(grade).Count() + " grades" + (grade.Enabled ? "" : ", fixed") + " at " + grade.SelectedValue;
			return shown;
		}

		private static IEnumerable<string> Entries(Form form)
		{
			TreeView tree = FormHost.Controls(form).OfType<TreeView>().SingleOrDefault();
			if (tree != null)
				return FormHost.Nodes(tree.Nodes).Select(node => node.FullPath + (Equals(node.Tag, node.Text) ? "" : "=" + node.Tag));
			ListControl list = FormHost.Controls(form).OfType<ListBox>().SingleOrDefault()
				?? (ListControl)FormHost.Controls(form).OfType<ComboBox>().Single(box => box.Name.StartsWith("cboSkill"));
			return FormHost.ListItems(list).Select(item => list.GetItemText(item) + (item.Value == item.Name ? "" : "=" + item.Value));
		}

		private static string Hash(string[] entries)
		{
			return PinnedLines.Hash(string.Join("\n", entries));
		}

		private static Character Of(string metatype, string category, bool critter = false)
		{
			Character character = ProbeObjects.NewCharacter(metatype, category, "SM", "UN", "WA", "RC", "AR", "AU", "RW");
			character.IsCritter = critter;
			return character;
		}

		private static Character With(string metatype, Action<Character> arrange)
		{
			Character character = Of(metatype, "Metahuman");
			arrange(character);
			return character;
		}

		private static Character Human()
		{
			return Of("Human", "Metahuman");
		}

		private static Character CoreRulesOnly()
		{
			return With("Human", character => character.Options.Books.RemoveAll(book => book != "SR4"));
		}

		private static Character Gunner()
		{
			return With("Human", character =>
			{
				Skill laser = ProbeObjects.NewSkill(character, "Exotic Ranged Weapon", "AGI", true, 1, "Lasers");
				laser.SkillCategory = "Combat Active";
				character.Skills.Add(laser);
				Skill history = ProbeObjects.NewSkill(character, "History", "LOG", false, 1, "");
				history.KnowledgeSkill = true;
				character.Skills.Add(history);
			});
		}

		private static frmSelectCritterPower CritterPowers(string metatype, string category, bool critter = false, string power = null)
		{
			Character character = Of(metatype, category, critter);
			if (power != null)
				character.CritterPowers.Add(new CritterPower(character) { Name = power });
			return new frmSelectCritterPower(character);
		}

		private static frmSelectCyberware Ware(Action<frmSelectCyberware> prepare = null)
		{
			frmSelectCyberware form = new frmSelectCyberware(Human());
			prepare?.Invoke(form);
			return form;
		}

		private static frmSelectGear Gears(Action<frmSelectGear> prepare = null)
		{
			frmSelectGear form = new frmSelectGear(Human());
			prepare?.Invoke(form);
			return form;
		}

		private static void SetCommlink(frmSelectGear form, int response, int signal, int firewall, int system)
		{
			form.Offer.AllowedCategories = new[] { "Commlink Upgrade", "Commlink Operating System Upgrade" };
			Commlink commlink = new Commlink(Human()) { Category = "Commlink", Response = response, Signal = signal };
			commlink.Children.Add(new OperatingSystem(Human()) { Firewall = firewall, System = system, Equipped = true });
			form.Offer.LimitToUpgradesOf(commlink);
		}

		private static Form Metamagics(Action<Character> arrange)
		{
			return Unlimited(new frmSelectMetamagic(With("Human", character =>
			{
				character.MAGEnabled = true;
				arrange(character);
			})));
		}

		// Shown by now: the list is built anew on every change.
		private static Form Searching(Form form, string text)
		{
			form.Shown += (sender, e) => FormHost.ControlField<TextBox>(form, "txtSearch").Text = text;
			return form;
		}

		private static Form Unlimited(Form form)
		{
			form.Shown += (sender, e) => FormHost.ControlField<CheckBox>(form, "chkLimitList").Checked = false;
			return form;
		}

		private static Form Metagenetic(Form form)
		{
			form.Shown += (sender, e) => FormHost.ControlField<CheckBox>(form, "chkMetagenetic").Checked = true;
			return Unlimited(form);
		}
	}
}
