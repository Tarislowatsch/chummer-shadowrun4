using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - CalculateBP keeps its result only in these labels: no print shows them
	// - hand-kept: a label CalculateBP starts writing needs an entry here
	[Collection(AppHost.Collection)]
	[Trait(FormPrintTests.TraitName, FormPrintTests.TraitValue)]
	public class FormBuildPointTests
	{
		// In the order CalculateBP writes them.
		private static readonly string[] Labels =
		{
			"lblContactsBP", "lblEnemiesBP", "lblPositiveQualitiesBP", "lblNegativeQualitiesBP",
			"lblAttributesBP", "lblSpecialAttributesBP", "lblSkillGroupsBP", "lblActiveSkillsBP",
			"lblKnowledgeSkillsBP", "lblNuyenBP", "lblSpellsBP", "lblFociBP", "lblSpiritsBP",
			"lblSpritesBP", "lblComplexFormsBP", "lblManeuversBP", "lblInitiationBP",
		};

		// tssBPRemain holds what CalculateBP returns.
		private static readonly string[] StatusLabels = { "tssBP", "tssBPRemain" };

		public static IEnumerable<object[]> Cases()
		{
			return FormPrintTests.InShard(CreationFixtures(),
					Environment.GetEnvironmentVariable(FormPrintTests.ShardVariable))
				.Select(path => new object[] { path });
		}

		// A fixture that fails to open has no labels to read.
		internal static IEnumerable<string> CreationFixtures()
		{
			return FormPrintTests.OpenableFixtures()
				.Where(path => !FormPrintTests.KnownOpenFailures.ContainsKey(path))
				.Where(path => !Fixtures.IsCreated(path));
		}

		[Theory]
		[MemberData(nameof(Cases))]
		public void TheBuildPointLabelsMatchTheirBaseline(string relativePath)
		{
			FormHost.Result result = FormHost.Shared.Open(relativePath,
				(form, character) => Read(form));
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			Baselines.AssertMatches(
				Baselines.PathFor(Baselines.BuildPointRoot, relativePath, Fixtures.Baseline),
				result.Output);
		}

		private static string Read(Form form)
		{
			StringBuilder xml = new StringBuilder();
			XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true };
			using (XmlWriter writer = XmlWriter.Create(xml, settings))
			{
				writer.WriteStartElement("buildpoints");
				foreach (string label in Labels)
					writer.WriteElementString(label, FormHost.ControlField<Label>(form, label).Text);
				foreach (string label in StatusLabels)
					writer.WriteElementString(label,
						FormHost.ControlField<ToolStripStatusLabel>(form, label).Text);
				writer.WriteEndElement();
			}
			return xml.ToString();
		}
	}
}
