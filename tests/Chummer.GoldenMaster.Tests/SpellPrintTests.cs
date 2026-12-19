using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class SpellPrintTests
	{
		// A new form of the drain value in the data must not print as an empty field.
		[Fact]
		public void EveryDrainValueOfTheDataSplitsIntoBaseAndOffset()
		{
			string[] values = XmlManager.Instance.Load("spells.xml").SelectNodes("/chummer/spells/spell/dv").Cast<XmlNode>()
				.Select(node => node.InnerText).Distinct().ToArray();

			Assert.NotEmpty(values);
			Assert.Equal(values, values.Select(value => Joined(Print(new Spell(new Character()) { DV = value }))));
		}

		[Theory]
		[InlineData("(F/2)", false, "F/2", "0")]
		[InlineData("(F/2)+3", false, "F/2", "3")]
		[InlineData("(F/2)-1", true, "F/2", "1")]
		[InlineData("(F/2)-2", true, "F/2", "0")]
		[InlineData("(Toxin DV)-4", true, "Toxin DV", "-2")]
		[InlineData("see description", false, "", "")]
		public void TheOffsetIncludesTheExtendedArea(string value, bool extended, string drainBase, string offset)
		{
			XmlNode print = Print(new Spell(new Character()) { DV = value, Extended = extended });

			Assert.Equal(new[] { drainBase, offset, extended.ToString() },
				new[] { "drainbase", "drainoffset", "extended" }.Select(field => print[field].InnerText));
		}

		[Theory]
		[InlineData("Active, Area", false, "Active, Area")]
		[InlineData("Active, Area, Psychic", true, "Active, Extended Area, Psychic")]
		[InlineData("Active, Extended Area", true, "Active, Extended Area")]
		[InlineData("Active, Psychic", true, "Active, Psychic, Extended Area")]
		[InlineData("", true, "Extended Area")]
		[InlineData("", false, "")]
		public void AnExtendedSpellHasOneExtendedArea(string saved, bool extended, string printed)
		{
			XmlNode print = Print(new Spell(new Character()) { Descriptors = saved, Extended = extended });

			Assert.Equal(printed, print["descriptors"].InnerText);
			Assert.Equal(printed, print["descriptors_english"].InnerText);
		}

		[Theory]
		[InlineData("LOS (A)", "LOS", "True")]
		[InlineData("T", "T", "False")]
		public void TheRangeIsACodeAndAnArea(string range, string code, string area)
		{
			XmlNode print = Print(new Spell(new Character()) { Range = range, Limited = true });

			Assert.Equal(new[] { range, code, area, "True" },
				new[] { "range_english", "rangecode", "area", "limited" }.Select(field => print[field].InnerText));
		}

		// The form saves the drain value: a translated one would never be English again.
		[Fact]
		public void AHealthSpellOfTheUserSavesItsDrainInEnglish()
		{
			Assert.Equal(new[] { "(Damage Value)-1", "(Schadenswert)-1" },
				TranslatedLoad.InLanguage<Worker>("de", worker => worker.HealthSpell()));
		}

		// Only Japanese has words for the type: the German comparison cannot see a translated twin.
		[Fact]
		public void TheTypeStaysACodeInJapanese()
		{
			Assert.Equal(new[] { "物理", "P", "マナ", "M" },
				TranslatedLoad.InLanguage<Worker>("jp", worker => worker.Types()));
		}

		private static string Joined(XmlNode print)
		{
			int offset = int.Parse(print["drainoffset"].InnerText);
			return "(" + print["drainbase"].InnerText + ")" + (offset == 0 ? "" : offset.ToString("+0;-0"));
		}

		private static XmlNode Print(Spell spell)
		{
			using (StringWriter text = new StringWriter())
			{
				spell.Print(new XmlTextWriter(text));
				XmlDocument document = new XmlDocument();
				document.LoadXml(text.ToString());
				return document.DocumentElement;
			}
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] Types()
			{
				return new[] { "P", "M" }.Select(type => Print(new Spell(new Character()) { Type = type }))
					.SelectMany(print => new[] { print["type"].InnerText, print["type_english"].InnerText }).ToArray();
			}

			public string[] HealthSpell()
			{
				using (frmCreateSpell form = new frmCreateSpell(new Character()))
				{
					form.ShowInTaskbar = false;
					form.Opacity = 0;
					form.Show();
					Control<ComboBox>(form, "cboCategory").SelectedValue = "Health";
					Control<CheckBox>(form, "chkModifier1").Checked = true;
					Control<TextBox>(form, "txtName").Text = "Own Spell";
					typeof(frmCreateSpell).GetMethod("AcceptForm", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(form, null);
					return new[] { form.SelectedSpell.DV, form.SelectedSpell.DisplayDV };
				}
			}

			private static TControl Control<TControl>(Form form, string name) where TControl : Control
			{
				return (TControl)form.Controls.Find(name, true).Single();
			}
		}
	}
}
