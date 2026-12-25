namespace Chummer
{
	/// <summary>
	/// The letter behind an availability, such as 8R or +4F.
	/// </summary>
	internal static class AvailText
	{
		/// <summary>
		/// Put the letter for Restricted or Forbidden into the program's language.
		/// </summary>
		public static string Translate(string strAvail)
		{
			if (strAvail.EndsWith("R"))
				return strAvail.TrimEnd('R') + LanguageManager.Instance.GetString("String_AvailRestricted");
			if (strAvail.EndsWith("F"))
				return strAvail.TrimEnd('F') + LanguageManager.Instance.GetString("String_AvailForbidden");
			return strAvail;
		}
	}
}
