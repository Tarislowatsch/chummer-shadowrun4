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

		private static Improvement Reloaded(Improvement improvement)
		{
			using (StringWriter text = new StringWriter())
			{
				improvement.Save(new XmlTextWriter(text));
				XmlDocument document = new XmlDocument();
				document.LoadXml(text.ToString());
				Improvement loaded = new Improvement();
				loaded.Load(document.DocumentElement);
				return loaded;
			}
		}
	}
}
