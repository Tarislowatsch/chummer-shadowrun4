using System;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class ImprovementLoadTests
	{
		[Fact]
		public void EveryTypeSurvivesSavingAndLoading()
		{
			Assert.Empty(Enum.GetValues(typeof(Improvement.ImprovementType)).Cast<Improvement.ImprovementType>()
				.Where(type => Reloaded(new Improvement { ImproveType = type, ImprovedName = "a name" }).ImproveType != type));
		}

		[Fact]
		public void EverySourceSurvivesSavingAndLoading()
		{
			Assert.Empty(Enum.GetValues(typeof(Improvement.ImprovementSource)).Cast<Improvement.ImprovementSource>()
				.Where(source => Reloaded(new Improvement { ImproveSource = source }).ImproveSource != source));
		}

		// Older versions saved a concealability bonus as a skill bonus without a skill.
		[Theory]
		[InlineData(Improvement.ImprovementType.Skill, "", Improvement.ImprovementType.Concealability)]
		[InlineData(Improvement.ImprovementType.Skill, "Pistols", Improvement.ImprovementType.Skill)]
		[InlineData(Improvement.ImprovementType.Reach, "", Improvement.ImprovementType.Reach)]
		public void ASkillBonusWithoutASkillIsAConcealabilityBonus(Improvement.ImprovementType saved, string name,
			Improvement.ImprovementType loaded)
		{
			Assert.Equal(loaded, Reloaded(new Improvement { ImproveType = saved, ImprovedName = name }).ImproveType);
		}

		[Fact]
		public void ARepairedBonusIsSavedWithItsRealType()
		{
			Improvement loaded = Reloaded(new Improvement { ImproveType = Improvement.ImprovementType.Skill });

			Assert.Equal("Concealability", Saved(loaded)["improvementttype"].InnerText);
		}

		// A fork or a newer version can save a type this one does not know.
		[Fact]
		public void AnUnknownTypeIsNoConcealabilityBonus()
		{
			Improvement loaded = Reloaded(new Improvement { Value = 3 }, "NotAType");

			Assert.Equal(Improvement.ImprovementType.Skill, loaded.ImproveType);
			Assert.Equal(3, loaded.Value);
		}

		// Saved as Skill, it would load as a concealability bonus the next time.
		[Fact]
		public void AnUnknownTypeIsSavedAsItWas()
		{
			Improvement loaded = Reloaded(new Improvement(), "NotAType");

			Assert.Equal("NotAType", Saved(loaded)["improvementttype"].InnerText);
			Assert.Equal(Improvement.ImprovementType.Skill, Reloaded(loaded).ImproveType);
		}

		private static Improvement Reloaded(Improvement improvement, string savedType = null)
		{
			XmlNode saved = Saved(improvement);
			if (savedType != null)
				saved["improvementttype"].InnerText = savedType;
			Improvement loaded = new Improvement();
			loaded.Load(saved);
			return loaded;
		}

		private static XmlNode Saved(Improvement improvement)
		{
			using (StringWriter text = new StringWriter())
			{
				improvement.Save(new XmlTextWriter(text));
				XmlDocument document = new XmlDocument();
				document.LoadXml(text.ToString());
				return document.DocumentElement;
			}
		}
	}
}
