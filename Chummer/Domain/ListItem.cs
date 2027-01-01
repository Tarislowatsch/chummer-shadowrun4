using System.Xml;

namespace Chummer
{
	/// <summary>
	/// ListItem class to make populating a DropDownList from a DataSource easier.
	/// </summary>
	public class ListItem
	{
		private string _strValue = "";
		private string _strName = "";

		/// <summary>
		/// Value.
		/// </summary>
		public string Value
		{
			get
			{
				return _strValue;
			}
			set
			{
				_strValue = value;
			}
		}

		/// <summary>
		/// Name.
		/// </summary>
		public string Name
		{
			get
			{
				return _strName;
			}
			set
			{
				_strName = value;
			}
		}

		/// <summary>
		/// An entry of a data file under its translated name.
		/// </summary>
		public static ListItem Of(XmlNode objXmlEntry)
		{
			string strValue = objXmlEntry["name"].InnerText;
			return new ListItem { Value = strValue, Name = objXmlEntry["translate"]?.InnerText ?? strValue };
		}

		/// <summary>
		/// A category or a Skill Group: the translation is an attribute of it.
		/// </summary>
		public static ListItem OfCategory(XmlNode objXmlCategory)
		{
			return new ListItem { Value = objXmlCategory.InnerText, Name = objXmlCategory.Attributes["translate"]?.InnerText ?? objXmlCategory.InnerText };
		}
	}
}