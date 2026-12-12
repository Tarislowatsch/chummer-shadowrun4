using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the forms list only the traditions and streams of active books
	// - a saved name outside that list, or in no data file at all, must still open
	[Collection(AppHost.Collection)]
	public sealed class TraditionListTests : IDisposable
	{
		private const string Creation = @"examples\Combat Mage.chum";
		private const string Career = @"Horizon Adventures\Fistful of Credsticks\Bandril.chum";
		private const string StreamCreation = @"examples\Technomancer.chum";
		private const string StreamCareer = @"Horizon Adventures\Columbian Subterfuge\Nahimana Three-Fires.chum";
		private const string Tradition = "tradition";
		private const string Stream = "stream";
		private const string AllBooks = null;
		private const string WithoutSM = "|Egyptian|Hermetic|Poisoner|Psionic|Rastafarian|Shamanic";
		private const string AllStreams = "|Cyberadepts|Default|Dronomancers|E-scapists|Info Savants"
			+ "|Networkers|Singularitarians|Sourcerors|Technoshamans";

		private static readonly string SettingsDirectory = Path.Combine(AppHost.AppDirectory, "settings");

		// A killed run skips Dispose and leaves a file behind.
		public TraditionListTests()
		{
			Dispose();
		}

		public void Dispose()
		{
			foreach (string file in Directory.GetFiles(SettingsDirectory, "traditionlist_*.xml"))
				File.Delete(file);
		}

		// - Aztec is from SM, Cyberadepts from UN, Hermetic and Default from SR4
		// - "Foo" stands for a tradition from a custom file that is not installed
		[Theory]
		[InlineData(Creation, Tradition, "Aztec", AllBooks, "Aztec | WIL + CHA | 8 | clean")]
		[InlineData(Creation, Tradition, "Hermetic", "SM", "Hermetic | WIL + LOG | 8 | clean")]
		[InlineData(Creation, Tradition, "Aztec", "SM", "Aztec | WIL + CHA | 8 | clean")]
		[InlineData(Creation, Tradition, "Foo", AllBooks, "Foo |  |  | clean")]
		[InlineData(Career, Tradition, "Aztec", AllBooks, "Aztec | WIL + CHA | 9 | clean")]
		[InlineData(Career, Tradition, "Hermetic", "SM", "Hermetic | WIL + LOG | 8 | clean")]
		[InlineData(Career, Tradition, "Aztec", "SM", "Aztec | WIL + CHA | 9 | clean")]
		[InlineData(Career, Tradition, "Foo", AllBooks, "Foo |  |  | clean")]
		[InlineData(StreamCreation, Stream, "Cyberadepts", AllBooks, "Cyberadepts | WIL + RES | 8 | clean")]
		[InlineData(StreamCreation, Stream, "Default", "UN", "Default | WIL + RES | 8 | clean")]
		[InlineData(StreamCreation, Stream, "Cyberadepts", "UN", "Cyberadepts | WIL + RES | 8 | clean")]
		[InlineData(StreamCreation, Stream, "Foo", AllBooks, "Foo |  |  | clean")]
		[InlineData(StreamCareer, Stream, "Cyberadepts", AllBooks, "Cyberadepts | WIL + RES | 13 | clean")]
		[InlineData(StreamCareer, Stream, "Default", "UN", "Default | WIL + RES | 13 | clean")]
		[InlineData(StreamCareer, Stream, "Cyberadepts", "UN", "Cyberadepts | WIL + RES | 13 | clean")]
		[InlineData(StreamCareer, Stream, "Foo", AllBooks, "Foo |  |  | clean")]
		public void ASavedNameOpens(string fixture, string kind, string name, string inactiveBook, string expected)
		{
			string shown = null;
			FormHost.Result result = Open(fixture, kind, name, inactiveBook, (form, character) =>
			{
				shown = Describe(form, character, kind);
			});

			Assert.Empty(result.DialogTitles);
			Assert.Equal(expected, result.Error == null ? shown : Describe(result.Error));
		}

		// - the data files are sorted already: only an appended saved name shows the sort
		// - without UN only the saved Default is left: the stream cases use all books
		[Theory]
		[InlineData(Creation, Tradition, "Hermetic", "SM", WithoutSM)]
		[InlineData(Creation, Tradition, "Aztec", "SM", "|Aztec" + WithoutSM)]
		[InlineData(Career, Tradition, "Hermetic", "SM", WithoutSM)]
		[InlineData(Career, Tradition, "Aztec", "SM", "|Aztec" + WithoutSM)]
		[InlineData(StreamCreation, Stream, "Default", AllBooks, AllStreams)]
		[InlineData(StreamCreation, Stream, "Cyberadepts", "UN", "|Cyberadepts|Default")]
		[InlineData(StreamCareer, Stream, "Default", AllBooks, AllStreams)]
		[InlineData(StreamCareer, Stream, "Cyberadepts", "UN", "|Cyberadepts|Default")]
		public void TheListShowsTheActiveBooksInOrder(string fixture, string kind, string name,
			string inactiveBook, string expected)
		{
			string shown = null;
			FormHost.Result result = Open(fixture, kind, name, inactiveBook, (form, character) =>
			{
				ComboBox list = FormHost.ControlField<ComboBox>(form,
					kind == Tradition ? "cboTradition" : "cboStream");
				shown = string.Join("|", list.Items.Cast<ListItem>().Select(item => item.Name));
			});

			Assert.Empty(result.DialogTitles);
			Assert.Null(result.Error);
			Assert.Equal(expected, shown);
		}

		private static FormHost.Result Open(string fixture, string kind, string name,
			string inactiveBook, Action<Form, Character> whileOpen)
		{
			return FormHost.Shared.Open(fixture, (form, character) =>
			{
				whileOpen(form, character);
				return null;
			}, loaded: character =>
			{
				if (inactiveBook != null)
					character.Options.Load(WriteSettingsWithout(inactiveBook));
				if (kind == Tradition)
					character.MagicTradition = name;
				else
					character.TechnomancerStream = name;
			});
		}

		// The print evaluates the drain without a try.
		[Theory]
		[InlineData(Creation, Tradition, "Hermetic", "WIL + LOG (8)")]
		[InlineData(Creation, Tradition, "Foo", null)]
		[InlineData(StreamCreation, Stream, "Default", "WIL + RES (8)")]
		[InlineData(StreamCreation, Stream, "Foo", null)]
		public void OnlyAKnownNamePrintsADrain(string fixture, string kind, string name, string drain)
		{
			Character character = Fixtures.Load(fixture, new RecordingMugshotStore());
			if (kind == Tradition)
				character.MagicTradition = name;
			else
				character.TechnomancerStream = name;

			XmlDocument print = new XmlDocument();
			print.LoadXml(Fixtures.PrintLoaded(character));
			Assert.Equal(name, print.SelectSingleNode("/characters/character/" + kind).InnerText);
			Assert.Equal(drain, print.SelectSingleNode("/characters/character/drain")?.InnerText);
		}

		private static string Describe(Form form, Character character, string kind)
		{
			bool tradition = kind == Tradition;
			ComboBox list = FormHost.ControlField<ComboBox>(form, tradition ? "cboTradition" : "cboStream");
			Label drain = FormHost.ControlField<Label>(form, tradition ? "lblDrainAttributes" : "lblFadingAttributes");
			Label value = FormHost.ControlField<Label>(form, tradition ? "lblDrainAttributesValue" : "lblFadingAttributesValue");
			string saved = tradition ? character.MagicTradition : character.TechnomancerStream;
			if (!Equals(list.SelectedValue, saved))
				return "list shows '" + list.SelectedValue + "', the character has '" + saved + "'";
			return list.Text + " | " + drain.Text + " | " + value.Text + " | " + (FormHost.IsDirty(form) ? "dirty" : "clean");
		}

		// The first frame in the app names where the form threw.
		private static string Describe(Exception error)
		{
			foreach (string frame in (error.StackTrace ?? "").Split('\n'))
			{
				string trimmed = frame.Trim();
				if (trimmed.StartsWith("at Chummer.") && !trimmed.StartsWith("at Chummer.GoldenMaster"))
					return error.GetType().Name + " in " + trimmed.Substring(11, trimmed.IndexOf('(') - 11);
			}
			return error.ToString();
		}

		private static string WriteSettingsWithout(string book)
		{
			string name = "traditionlist_no" + book + ".xml";
			XmlDocument settings = new XmlDocument();
			settings.Load(Path.Combine(SettingsDirectory, "default.xml"));
			XmlNode books = settings.SelectSingleNode("/settings/books");
			books.RemoveChild(books.SelectSingleNode("book[. = '" + book + "']"));
			settings.Save(Path.Combine(SettingsDirectory, name));
			return name;
		}
	}
}
