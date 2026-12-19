using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The expense lists of frmCareer: they fill again with every change to the character.
	[Collection(AppHost.Collection)]
	public class ExpenseListTests
	{
		internal const string Career = @"10 Mercs\New Assets\Quicksilver.chum";

		// - a sort per item made every click slower with each session played
		// - comparisons, not time: one sort of 200 items needs at most 1600
		[Fact]
		public void FillingTheListSortsItOnce()
		{
			CountingSorter sorter = new CountingSorter();
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				ListView list = VisibleList(form, "lstKarma");
				sorter.Inner = list.ListViewItemSorter;
				list.ListViewItemSorter = sorter;
				sorter.Comparisons = 0;

				((frmCareer)form).PopulateExpenseList();

				Assert.Equal(200, list.Items.Count);
				Assert.Same(sorter, list.ListViewItemSorter);
				Assert.InRange(sorter.Comparisons, 1, 1600);
			}, loaded: character => AddExpenses(character, 200));
		}

		// Entries of the same minute keep the order they were made in.
		[Fact]
		public void TheNewestEntryComesFirst()
		{
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				ListView karma = VisibleList(form, "lstKarma");
				ListView nuyen = VisibleList(form, "lstNuyen");
				((frmCareer)form).PopulateExpenseList();

				Assert.Equal(new[] { "late 1", "late 2", "early 1", "early 2" }, Column(karma, 2));
				Assert.Equal(new[] { "nuyen" }, Column(nuyen, 2));

				character.ExpenseEntries.RemoveAt(0);
				((frmCareer)form).PopulateExpenseList();
				Assert.Equal(new[] { "late 1", "late 2", "early 2" }, Column(karma, 2));
			}, loaded: character =>
			{
				character.ExpenseEntries.Clear();
				Add(character, 1, "early 1", ExpenseType.Karma, 1);
				Add(character, 2, "late 1", ExpenseType.Karma, 2);
				Add(character, 3, "early 2", ExpenseType.Karma, 1);
				Add(character, 4, "late 2", ExpenseType.Karma, 2);
				Add(character, 5, "nuyen", ExpenseType.Nuyen, 1);
			});
		}

		// The amounts carry the group separator of the Windows culture.
		[Theory]
		[InlineData("en-US")]
		[InlineData("de-DE")]
		[InlineData("fr-FR")]
		public void TheAmountsSortAsNumbers(string culture)
		{
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
				foreach (string name in new[] { "lstKarma", "lstNuyen" })
				{
					ListView list = VisibleList(form, name);
					FormHost.Click(form, name + "_ColumnClick", new ColumnClickEventArgs(1));
					Assert.Equal(new[] { "spent", "earned", "found" }, Column(list, 2));

					FormHost.Click(form, name + "_ColumnClick", new ColumnClickEventArgs(1));
					((frmCareer)form).PopulateExpenseList();
					Assert.Equal(new[] { "found", "earned", "spent" }, Column(list, 2));
				}
			}, loaded: character =>
			{
				character.ExpenseEntries.Clear();
				foreach (ExpenseType type in new[] { ExpenseType.Karma, ExpenseType.Nuyen })
				{
					Add(character, 5000, "earned", type, 1);
					Add(character, -20, "spent", type, 2);
					Add(character, 1234567, "found", type, 3);
				}
			});
		}

		// - Karma entries an hour apart, not in the order of their dates
		// - 7 shares no factor with the counts used here: every date occurs once
		internal static void AddExpenses(Character character, int count)
		{
			character.ExpenseEntries.Clear();
			for (int i = 0; i < count; i++)
				Add(character, i % 3 == 0 ? 5 : -2, "entry " + i, ExpenseType.Karma, i * 7 % count);
		}

		private static void Add(Character character, int amount, string reason, ExpenseType type, int hour)
		{
			ExpenseLogEntry entry = new ExpenseLogEntry();
			entry.Create(amount, reason, type, new DateTime(2026, 1, 1).AddHours(hour));
			character.ExpenseEntries.Add(entry);
		}

		// A list on a tab nobody opened has no window, and neither sorts nor costs anything.
		internal static ListView VisibleList(Form form, string name)
		{
			ListView list = FormHost.ControlField<ListView>(form, name);
			Assert.NotEqual(IntPtr.Zero, list.Handle);
			return list;
		}

		private static string[] Column(ListView list, int column)
		{
			return list.Items.Cast<ListViewItem>().Select(item => item.SubItems[column].Text).ToArray();
		}

		private sealed class CountingSorter : IComparer
		{
			public IComparer Inner;
			public int Comparisons;

			public int Compare(object x, object y)
			{
				Comparisons++;
				return Inner.Compare(x, y);
			}
		}
	}
}
