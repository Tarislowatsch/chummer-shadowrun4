using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class SpiritControlTests
	{
		private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

		// - "" is a spirit just added in the form
		// - Blood Spirit has no entry in critters.xml
		// - the Greater Form has one
		[Theory]
		[InlineData("")]
		[InlineData("Spirit of Air")]
		[InlineData("Blood Spirit")]
		[InlineData("Spirit of Air, Greater Form")]
		public void RebuildKeepsTheNameAndAddsOnlyAnUnlistedKind(string name)
		{
			string[] listed = Listed("traditions.xml", "Hermetic");
			bool unlisted = name != "" && !listed.Contains(name);
			string[] expected = unlisted ? listed.Concat(new[] { name }).ToArray() : listed;

			string kept;
			string[] offered = Rebuild(
				new Character(), SpiritType.Spirit, name, out kept, "Hermetic");

			Assert.Equal(expected, offered);
			Assert.Equal(name, kept);
		}

		// - the form rebuilds the list on every character update, not only on load
		// - Aztec does not list Spirit of Air
		[Theory]
		[InlineData("Blood Spirit", "Hermetic")]
		[InlineData("Spirit of Air", "Aztec")]
		public void LaterRebuildKeepsAnUnlistedKind(string name, string tradition)
		{
			string kept;
			string[] offered = Rebuild(
				new Character(), SpiritType.Spirit, name, out kept, "Hermetic", tradition);

			Assert.Equal(Listed("traditions.xml", tradition).Concat(new[] { name }), offered);
			Assert.Equal(name, kept);
		}

		// Sprite Link adds its sprite after the stream's list: it must not appear twice.
		[Fact]
		public void SpriteFromSpriteLinkIsOfferedOnce()
		{
			AssertSpriteLink("Probe Sprite");
		}

		[Fact]
		public void SpriteFromSpriteLinkIsOfferedForAnother()
		{
			AssertSpriteLink(Listed("streams.xml", "Default").First());
		}

		private static void AssertSpriteLink(string current)
		{
			const string sprite = "Probe Sprite";
			Character character = new Character();
			character.RESEnabled = true;
			character.Improvements.Add(new Improvement
			{
				ImproveType = Improvement.ImprovementType.AddSprite,
				ImprovedName = sprite,
			});

			string kept;
			string[] offered = Rebuild(character, SpiritType.Sprite, current, out kept, "Default");

			Assert.Equal(Listed("streams.xml", "Default").Concat(new[] { sprite }), offered);
			Assert.Equal(current, kept);
		}

		// A language switch would leave translated documents in the shared XmlManager cache.
		[Fact]
		public void TranslatedKindKeepsItsNameAsValue()
		{
			XmlDocument critters = new XmlDocument();
			critters.LoadXml("<chummer><metatypes><metatype><name>Spirit of Air</name>"
				+ "<translate>Luftgeist</translate></metatype></metatypes></chummer>");
			MethodInfo method = typeof(SpiritOffer).GetMethod(
				"Kind", BindingFlags.NonPublic | BindingFlags.Static);

			object[] arguments = { "Spirit of Air", critters };
			ListItem item = (ListItem)method.Invoke(null, arguments);

			Assert.Equal("Spirit of Air", item.Value);
			Assert.Equal("Luftgeist", item.Name);
		}

		// - a selection overwrites the text with its value: only typed text needs the mapping
		// - free text that names no listed kind stays as typed
		[Fact]
		public void TypedDisplayNameIsStoredAsItsKind()
		{
			string water = DisplayName("de", "Spirit of Water");
			string[] typed = { water, "Wasser" };

			string[] names = TranslatedLoad.InLanguage<TypingProbe>(
				"de", probe => probe.NamesAfterTyping(typed));

			Assert.Equal(new[] { "Spirit of Water", "Wasser" }, names);
		}

		// Without a translation the display name is the value itself.
		[Fact]
		public void TypedNameIsStoredInEnglish()
		{
			string[] typed = { "Spirit of Water", "Wassergeist" };

			string[] names = TranslatedLoad.InLanguage<TypingProbe>(
				"en-us", probe => probe.NamesAfterTyping(typed));

			Assert.Equal(typed, names);
		}

		// - the forms set their dirty flag only when the control reports a change
		// - the last report must carry the finished name
		[Fact]
		public void TypingReportsTheFinishedName()
		{
			string[] reported = TranslatedLoad.InLanguage<TypingProbe>(
				"en-us", probe => probe.NamesReportedWhileTyping("Wasser"));

			Assert.Equal("Wasser", reported.LastOrDefault());
		}

		// - typed text leaves no selection behind: the button must not read it
		// - "Wasser" names no critter
		[Theory]
		[InlineData("", "Message_SelectCritterType")]
		[InlineData("Wasser", "Message_UnknownCritterType")]
		[InlineData("Foo\"", "Message_UnknownCritterType")]
		public void CreateCritterAfterTyping(string typed, string expected)
		{
			string[] outcome = TranslatedLoad.InLanguage<TypingProbe>(
				"en-us", probe => probe.CreateCritterAfterTyping(typed));

			KeyValuePair<string, string>[] ui = UiTexts();
			Assert.Equal(expected, string.Join(", ", outcome.Select(line => Classify(line, ui, typed))));
		}

		// - no worker domain: unloading one after the shell's save dialog crashed the test host
		// - this domain must run en-us, like the worker above
		[Fact]
		public void CreateCritterAfterTypingAKnownKindAsksForTheFile()
		{
			Assert.Equal("en-us", GlobalOptions.Instance.Language);

			string[] outcome = new TypingProbe().CreateCritterAfterTyping("Spirit of Water");

			KeyValuePair<string, string>[] ui = UiTexts();
			Assert.Equal("file", string.Join(", ", outcome.Select(line => Classify(line, ui, "Spirit of Water"))));
		}

		// - a Chummer message is named by its key, with {0} as the typed text
		// - only a dialog under no Chummer message title counts as the save dialog
		private static string Classify(string line, KeyValuePair<string, string>[] ui, string typed)
		{
			string[] parts = line.Split('\t');
			if (parts.Length == 1)
				return line;
			if (!ui.Any(text => text.Key.StartsWith("MessageTitle_") && text.Value == parts[0]))
				return "file";
			string key = ui
				.Where(text => text.Key.StartsWith("Message_"))
				.Where(text => parts[1].Contains(AsDescribed(text.Value.Replace("{0}", typed))))
				.OrderByDescending(text => text.Value.Length)
				.Select(text => text.Key)
				.FirstOrDefault();
			return key ?? "message titled " + parts[0];
		}

		public sealed class TypingProbe : LanguageWorker
		{
			private const int WM_CHAR = 0x0102;
			private const char Backspace = '\b';

			// GetWindow: the edit box is the combo box's first child.
			private const uint GW_CHILD = 5;

			[DllImport("user32.dll", CharSet = CharSet.Unicode)]
			private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

			[DllImport("user32.dll")]
			private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

			public string[] NamesAfterTyping(string[] typed)
			{
				FormHost.Result result;
				return typed.Select(text => Type(text, control => { }, control => { }, out result)).ToArray();
			}

			// - the spirit's name at each ForceChanged from the first typed key on
			// - the rebuild raises it as well: it must not count
			public string[] NamesReportedWhileTyping(string text)
			{
				List<string> reported = new List<string>();
				FormHost.Result result;
				Type(text,
					control => control.ForceChanged += sender => reported.Add(control.SpiritObject.Name),
					control => { }, out result);
				return reported.ToArray();
			}

			// - the form host answers every dialog with Cancel or OK
			// - returns the exception type, or one "title<TAB>text" per dialog closed
			public string[] CreateCritterAfterTyping(string text)
			{
				string outcome = null;
				MethodInfo click = typeof(SpiritControl).GetMethod(
					"tsCreateCharacter_Click", BindingFlags.NonPublic | BindingFlags.Instance);
				FormHost.Result result;
				Type(text, control => { }, control =>
				{
					try
					{
						click.Invoke(control, new object[] { null, EventArgs.Empty });
					}
					catch (TargetInvocationException e)
					{
						outcome = e.InnerException.GetType().Name;
					}
				}, out result);
				if (outcome != null)
					return new[] { outcome };
				return result.DialogTitles.Zip(result.DialogTexts, (title, said) => title + "\t" + said)
					.ToArray();
			}

			// Returns the spirit's name.
			private static string Type(string text, Action<SpiritControl> before, Action<SpiritControl> after,
				out FormHost.Result result)
			{
				Spirit spirit = new Spirit(new Character());
				spirit.EntityType = SpiritType.Spirit;
				spirit.Name = "Spirit of Air";
				result = new FormHost(Timeout).Run("typed " + text, run =>
				{
					using (Form form = new FormHost.QuietForm())
					using (SpiritControl control = new SpiritControl())
					{
						control.SpiritObject = spirit;
						control.ForceChanged += sender => { };
						form.Controls.Add(control);
						FormHost.ShowQuietly(form, run);
						control.RebuildSpiritList("Hermetic");
						before(control);
						ComboBox box = NameBox(control);
						box.SelectAll();
						IntPtr edit = GetWindow(box.Handle, GW_CHILD);
						SendMessage(edit, WM_CHAR, (IntPtr)Backspace, IntPtr.Zero);
						foreach (char c in text)
							SendMessage(edit, WM_CHAR, (IntPtr)c, IntPtr.Zero);
						after(control);
					}
					return null;
				}).Checked();
				return spirit.Name;
			}
		}

		// A limit of 0 lowers the field's value, which writes the spirit's Force.
		[Fact]
		public void LoadForceReportsTheSavedForceLoweredToALimitOfZero()
		{
			Spirit spirit = new Spirit(new Character());
			spirit.Force = 3;
			bool lowered;
			using (SpiritControl control = new SpiritControl())
			{
				control.SpiritObject = spirit;
				control.ForceChanged += sender => { };
				lowered = control.LoadForce(spirit.Force, 0);
			}

			Assert.True(lowered);
			Assert.Equal(0, spirit.Force);
		}

		// - the control binds its list only on a shown form
		// - returns the list offered after the last tradition
		private static string[] Rebuild(Character character, SpiritType type, string name,
			out string kept, params string[] traditions)
		{
			Spirit spirit = new Spirit(character);
			spirit.EntityType = type;
			spirit.Name = name;
			string[] offered = null;
			new FormHost(Timeout).Run("spirit list " + name, run =>
			{
				using (Form form = new FormHost.QuietForm())
				using (SpiritControl control = new SpiritControl())
				{
					control.SpiritObject = spirit;
					control.ForceChanged += sender => { };
					form.Controls.Add(control);
					FormHost.ShowQuietly(form, run);
					foreach (string tradition in traditions)
						control.RebuildSpiritList(tradition);
					offered = FormHost.ListItems(NameBox(control)).Select(item => item.Value).ToArray();
				}
				return null;
			}).Checked();

			kept = spirit.Name;
			return offered;
		}

		private static ComboBox NameBox(SpiritControl control)
		{
			return FormHost.ControlField<ComboBox>(control, "cboSpiritName");
		}

		// Read from the data file: the oracle must not share the control's lookup.
		private static string[] Listed(string file, string tradition)
		{
			XmlDocument data = new XmlDocument();
			data.Load(Path.Combine(AppHost.AppDirectory, "data", file));
			string path = "/chummer/traditions/tradition[name = '" + tradition + "']/spirits/*";
			return data.SelectNodes(path).Cast<XmlNode>().Select(node => node.InnerText).ToArray();
		}

		// Texts as LanguageManager.GetString returns them.
		internal static KeyValuePair<string, string>[] UiTexts()
		{
			XmlDocument strings = new XmlDocument();
			strings.Load(Path.Combine(AppHost.AppDirectory, "lang", "en-us.xml"));
			return strings.SelectNodes("/chummer/strings/string").Cast<XmlNode>()
				.Select(node => new KeyValuePair<string, string>(
					node["key"].InnerText, node["text"].InnerText.Replace("\\n", "\n")))
				.ToArray();
		}

		// A message text as FormHost reports it: line breaks become spaces.
		private static string AsDescribed(string text)
		{
			return text.Replace("\r", "").Replace("\n", " ");
		}

		private static string DisplayName(string language, string critter)
		{
			XmlDocument data = new XmlDocument();
			data.Load(Path.Combine(AppHost.AppDirectory, "lang", language + "_data.xml"));
			string path = "/chummer/chummer[@file = 'critters.xml']/metatypes/metatype[name = '"
				+ critter + "']/translate";
			return data.SelectSingleNode(path).InnerText;
		}
	}
}
