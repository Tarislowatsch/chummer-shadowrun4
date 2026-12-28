using System;

namespace Chummer
{
	/// <summary>
	/// Who answers what the rules ask.
	/// </summary>
	public static class SelectionPrompt
	{
		private static ISelectionPrompt _objDefault;

		/// <summary>
		/// Answers wherever no other prompt is given. The user interface sets it when it starts.
		/// </summary>
		public static ISelectionPrompt Default
		{
			get
			{
				return _objDefault ?? throw new InvalidOperationException("The rules ask for a selection, but SelectionPrompt.Default is not set.");
			}
			set
			{
				_objDefault = value;
			}
		}
	}
}
