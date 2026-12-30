using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What the menu of the fire button does to the rounds in a weapon.
	[Collection(AppHost.Collection)]
	public class WeaponFiringTests
	{
		private static readonly int[] Rounds = { 0, 1, 2, 3, 4, 5, 6, 7, 9, 10, 11, 19, 20, 21 };

		// - rounds before-after
		// - yes and no answer the question whether to fire what is left
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"FullBurst | no",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-1, 2-2, 3-3, 4-4, 5-5, 6-6, 7-7, "
				+ "9-9, 10-0, 11-1, 19-9, 20-10, 21-11 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"FullBurst | no, messages",
				"18x Out of Ammunition!, 32x Not enough Ammunition. Cannot fire Full Burst."
			},
			{
				"FullBurst | yes",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-1, 2-2, 3-3, 4-4, 5-5, 6-6, 7-7, "
				+ "9-9, 10-0, 11-1, 19-9, 20-10, 21-11 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"FullBurst | yes, messages",
				"18x Out of Ammunition!, 32x Not enough Ammunition. Cannot fire Full Burst."
			},
			{
				"ShortBurst | no",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-1, 2-2, 3-0, 4-1, 5-2, 6-3, 7-4, "
				+ "9-6, 10-7, 11-8, 19-16, 20-17, 21-18 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"ShortBurst | no, messages",
				"18x Out of Ammunition!, 4x Only one bullet remaining. Treat as Single Shot?, 4x Not enough "
				+ "Ammunition. Treat as shortened Short Burst?"
			},
			{
				"ShortBurst | yes",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-0, 2-0, 3-0, 4-1, 5-2, 6-3, 7-4, "
				+ "9-6, 10-7, 11-8, 19-16, 20-17, 21-18 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"ShortBurst | yes, messages",
				"18x Out of Ammunition!, 4x Only one bullet remaining. Treat as Single Shot?, 4x Not enough "
				+ "Ammunition. Treat as shortened Short Burst?"
			},
			{
				"SingleShot | no",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-0, 2-1, 3-2, 4-3, 5-4, 6-5, 7-6, "
				+ "9-8, 10-9, 11-10, 19-18, 20-19, 21-20 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{ "SingleShot | no, messages", "18x Out of Ammunition!" },
			{
				"SingleShot | yes",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-0, 2-1, 3-2, 4-3, 5-4, 6-5, 7-6, "
				+ "9-8, 10-9, 11-10, 19-18, 20-19, 21-20 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{ "SingleShot | yes, messages", "18x Out of Ammunition!" },
			{
				"SuppressiveFire | no",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-1, 2-2, 3-3, 4-4, 5-5, 6-6, 7-7, "
				+ "9-9, 10-10, 11-11, 19-19, 20-0, 21-1 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"SuppressiveFire | no, messages",
				"18x Out of Ammunition!, 44x Not enough Ammunition. Cannot fire Suppressive Fire."
			},
			{
				"SuppressiveFire | yes",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-1, 2-2, 3-3, 4-4, 5-5, 6-6, 7-7, "
				+ "9-9, 10-10, 11-11, 19-19, 20-0, 21-1 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"SuppressiveFire | yes, messages",
				"18x Out of Ammunition!, 44x Not enough Ammunition. Cannot fire Suppressive Fire."
			},
			{
				"LongBurst | no",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-1, 2-2, 3-3, 4-4, 5-5, 6-0, 7-1, "
				+ "9-3, 10-4, 11-5, 19-13, 20-14, 21-15 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"LongBurst | no, messages",
				"18x Out of Ammunition!, 4x Only one bullet remaining. Treat as Single Shot?, 4x Not enough "
				+ "Ammunition. Treat as shortened Short Burst?, 4x Not enough Ammunition. Treat as Short Burst?, 8x "
				+ "Not enough Ammunition. Treat as shortened Long Burst?"
			},
			{
				"LongBurst | yes",
				"carried, underbarrel, mounted, mounted underbarrel: 0-0 clean, 1-0, 2-0, 3-0, 4-0, 5-0, 6-0, 7-1, "
				+ "9-3, 10-4, 11-5, 19-13, 20-14, 21-15 / built in: 0-0 clean, 1-1 clean, 2-2 clean, 3-3 clean, 4-4 "
				+ "clean, 5-5 clean, 6-6 clean, 7-7 clean, 9-9 clean, 10-10 clean, 11-11 clean, 19-19 clean, 20-20 "
				+ "clean, 21-21 clean"
			},
			{
				"LongBurst | yes, messages",
				"18x Out of Ammunition!, 4x Only one bullet remaining. Treat as Single Shot?, 4x Not enough "
				+ "Ammunition. Treat as shortened Short Burst?, 4x Not enough Ammunition. Treat as Short Burst?, 8x "
				+ "Not enough Ammunition. Treat as shortened Long Burst?"
			},
		};

		[Theory]
		[InlineData("SingleShot")]
		[InlineData("ShortBurst")]
		[InlineData("LongBurst")]
		[InlineData("FullBurst")]
		[InlineData("SuppressiveFire")]
		public void AShotUsesUpRounds(string mode)
		{
			Dictionary<string, string> actual = new Dictionary<string, string>();
			Fire(mode, "yes", FormHost.IDYES, actual);
			Fire(mode, "no", FormHost.IDNO, actual);

			PinnedLines.AssertEqual("rounds", mode + " | ", Pinned, actual);
		}

		private static void Fire(string mode, string answer, int button, Dictionary<string, string> actual)
		{
			Dictionary<string, Weapon> weapons = null;
			string outcome = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				outcome = WeaponRack.PerPlace(WeaponRack.Places, place => string.Join(", ", Rounds.Select(rounds =>
				{
					WeaponRack.Select(form, place, weapons[place]);
					weapons[place].AmmoRemaining = rounds;
					FormHost.Click(form, WeaponRack.For(place, "cmsAmmo" + mode + "_Click"));
					int left = weapons[place].AmmoRemaining;
					bool wrong = left != rounds && WeaponRack.Shown(form, place) != left.ToString();
					return rounds + "-" + left + (FormHost.IsDirty(form) ? "" : " clean") + (wrong ? " not shown" : "");
				})));
			}, dialog => false, character =>
			{
				WeaponRack rack = new WeaponRack(character);
				weapons = WeaponRack.Places.ToDictionary(place => place, place => rack.Add(place, "gun at " + place, "30(c)", "SS/BF/FA"));
			}, new[] { button, FormHost.IDOK });
			actual.Add(mode + " | " + answer, outcome);
			actual.Add(mode + " | " + answer + ", messages", WeaponRack.Messages(result));
		}
	}
}
