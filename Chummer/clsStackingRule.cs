using System.Collections.Generic;

namespace Chummer
{
	// - one pass over the improvements of one target: value and tooltip entries come from one walk
	// - the modes keep the differences the old copies had: unifying them would change rules
	public sealed class StackingRule
	{
		public enum Mode
		{
			// The highest entry of each group adds to the ungrouped sum.
			Groups,
			// ImprovementManager.ValueOf
			GroupsThenPrecedence,
			// Attributes
			PrecedenceOrGroups,
			// Skills: whether precedence may replace without comparing is an open book question.
			PrecedenceReplaces,
			// The custom pass of skills: no group counts.
			GroupsDropped,
		}

		public sealed class Entry
		{
			public readonly Improvement Improvement;
			public readonly int Value;

			public Entry(Improvement objImprovement, int intValue)
			{
				Improvement = objImprovement;
				Value = intValue;
			}
		}

		private readonly List<Entry> _lstUngrouped = new List<Entry>();
		private readonly List<KeyValuePair<string, Entry>> _lstGrouped = new List<KeyValuePair<string, Entry>>();
		private readonly List<string> _lstGroups = new List<string>();
		private readonly List<Entry> _lstKept = new List<Entry>();
		private int _intValue;
		private List<Entry> _lstListed = new List<Entry>();

		public void Add(Improvement objImprovement, int intValue, string strGroup)
		{
			Entry objEntry = new Entry(objImprovement, intValue);
			if (strGroup == "")
			{
				_lstUngrouped.Add(objEntry);
				return;
			}
			if (!_lstGroups.Contains(strGroup))
				_lstGroups.Add(strGroup);
			_lstGrouped.Add(new KeyValuePair<string, Entry>(strGroup, objEntry));
		}

		// The armor penalty is a penalty, not an augmentation: no precedence group may drop it.
		public void Keep(Improvement objImprovement, int intValue)
		{
			_lstKept.Add(new Entry(objImprovement, intValue));
		}

		public int Value
		{
			get
			{
				return _intValue;
			}
		}

		// The entries that make up Value, in the order a tooltip lists them.
		public List<Entry> Listed
		{
			get
			{
				return _lstListed;
			}
		}

		public StackingRule Apply(Mode eMode, CharacterOptions objOptions)
		{
			_intValue = Sum(_lstUngrouped);
			_lstListed = new List<Entry>(_lstUngrouped);
			switch (eMode)
			{
				case Mode.Groups:
					AddHighestOfEachGroup(false);
					break;
				case Mode.GroupsThenPrecedence:
					AddHighestOfEachGroup(false);
					if (_lstGroups.Contains("precedence1"))
						Decide(objOptions, Members("precedence1"));
					if (_lstGroups.Contains("precedence0"))
						Decide(objOptions, Highest("precedence0"));
					break;
				case Mode.PrecedenceOrGroups:
					if (_lstGroups.Contains("precedence0"))
						Decide(objOptions, Highest("precedence0"));
					else if (_lstGroups.Contains("precedence1"))
						Decide(objOptions, Members("precedence1"));
					else
						AddHighestOfEachGroup(false);
					break;
				case Mode.PrecedenceReplaces:
					AddHighestOfEachGroup(true);
					if (_lstGroups.Contains("precedence2"))
						AddAll(Highest("precedence2"));
					if (_lstGroups.Contains("precedence1"))
						Replace(Members("precedence1"));
					if (_lstGroups.Contains("precedence0"))
						Replace(Highest("precedence0"));
					break;
			}
			_intValue += Sum(_lstKept);
			_lstListed.AddRange(_lstKept);
			return this;
		}

		private void AddHighestOfEachGroup(bool blnSkipPrecedence)
		{
			foreach (string strGroup in _lstGroups)
			{
				if (blnSkipPrecedence && strGroup.StartsWith("precedence"))
					continue;
				AddAll(Highest(strGroup));
			}
		}

		// - the higher of the ungrouped sum and the precedence result counts
		// - the house rule lets precedence always win
		private void Decide(CharacterOptions objOptions, Picked objPrecedence)
		{
			if (!objOptions.PrecedenceReplacesUngrouped && Sum(_lstUngrouped) > objPrecedence.Value)
			{
				_intValue = Sum(_lstUngrouped);
				_lstListed = new List<Entry>(_lstUngrouped);
			}
			else
				Replace(objPrecedence);
		}

		private void Replace(Picked objPicked)
		{
			_intValue = objPicked.Value;
			_lstListed = objPicked.Entries;
		}

		private void AddAll(Picked objPicked)
		{
			_intValue += objPicked.Value;
			_lstListed.AddRange(objPicked.Entries);
		}

		private sealed class Picked
		{
			internal int Value;
			internal List<Entry> Entries = new List<Entry>();
		}

		private Picked Members(string strGroup)
		{
			Picked objPicked = new Picked();
			foreach (KeyValuePair<string, Entry> objPair in _lstGrouped)
			{
				if (objPair.Key == strGroup)
				{
					objPicked.Value += objPair.Value.Value;
					objPicked.Entries.Add(objPair.Value);
				}
			}
			return objPicked;
		}

		// The first of equal highest entries is the one listed.
		private Picked Highest(string strGroup)
		{
			Entry objHighest = null;
			foreach (KeyValuePair<string, Entry> objPair in _lstGrouped)
			{
				if (objPair.Key == strGroup && (objHighest == null || objPair.Value.Value > objHighest.Value))
					objHighest = objPair.Value;
			}
			Picked objPicked = new Picked();
			objPicked.Value = objHighest.Value;
			objPicked.Entries.Add(objHighest);
			return objPicked;
		}

		private static int Sum(List<Entry> lstEntries)
		{
			int intSum = 0;
			foreach (Entry objEntry in lstEntries)
				intSum += objEntry.Value;
			return intSum;
		}
	}
}
