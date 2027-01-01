using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Chummer
{
	// Shows why a selection window refuses an entry.
	internal static class RequirementMessage
	{
		internal static void Show(string strIntro, string strTitle, string strReasons)
		{
			MessageBox.Show(strIntro + strReasons, strTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
		}

		// Every group below its heading.
		internal static string Groups(RequirementCheck objCheck)
		{
			return string.Concat(objCheck.Missing.Select(objGroup => "\n"
				+ (objGroup.AnyOf ? LanguageManager.Instance.GetString("Message_SelectQuality_OneOf") : LanguageManager.Instance.GetString("Message_SelectQuality_AllOf"))
				+ Lines(objGroup)));
		}

		internal static string Lines(RequirementGroup objGroup)
		{
			return Lines(objGroup.Missing.Select(ReasonOf).Where(strReason => strReason != ""));
		}

		internal static string Lines(IEnumerable<string> lstReasons)
		{
			return string.Concat(lstReasons.Select(strReason => "\n\t" + strReason));
		}

		private static string ReasonOf(Requirement objRequirement)
		{
			switch (objRequirement.Kind)
			{
				case "inherited":
					return LanguageManager.Instance.GetString("Message_SelectQuality_Inherit");
				case "careerkarma":
					return LanguageManager.Instance.GetString("Message_SelectQuality_RequireKarma").Replace("{0}", objRequirement.Name);
				default:
					return objRequirement.Name;
			}
		}
	}
}
