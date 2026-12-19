using System;
using System.Xml;

namespace Chummer
{
	// - the identity every catalog entity shares: one place for the print fields to grow
	// - Page and the translated names stay in the classes: they translate in two different ways
	public abstract class CatalogEntity
	{
		protected Guid _guiID;
		protected string _strName = "";
		protected string _strSource = "";
		protected string _strPage = "";
		protected string _strNotes = "";
		protected readonly Character _objCharacter;

		protected CatalogEntity(Character objCharacter)
		{
			_guiID = Guid.NewGuid();
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Internal identifier which will be used to identify this object in the Improvement system.
		/// </summary>
		public string InternalId
		{
			get
			{
				return _guiID.ToString();
			}
		}

		/// <summary>
		/// Name of the object, the English one from the data files.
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
		/// Sourcebook.
		/// </summary>
		public string Source
		{
			get
			{
				return _strSource;
			}
			set
			{
				_strSource = value;
			}
		}

		/// <summary>
		/// Sourcebook Page Number.
		/// </summary>
		public abstract string Page { get; set; }

		/// <summary>
		/// Notes.
		/// </summary>
		public string Notes
		{
			get
			{
				return _strNotes;
			}
			set
			{
				_strNotes = value;
			}
		}

		/// <summary>
		/// Set the InternalId, for an object that stands in for another one.
		/// </summary>
		/// <param name="strInternalId">InternalId to set.</param>
		public void SetInternalId(string strInternalId)
		{
			_guiID = Guid.Parse(strInternalId);
		}

		/// <summary>
		/// Writes the head of the print for an object that is never inside another one.
		/// </summary>
		/// <param name="strDisplayName">The class's own display name, translated.</param>
		protected void PrintHeader(XmlTextWriter objWriter, string strDisplayName)
		{
			PrintHeader(objWriter, strDisplayName, "");
		}

		/// <summary>
		/// Writes the head of the print: the ids and the name element.
		/// </summary>
		/// <param name="strDisplayName">The class's own display name, translated.</param>
		/// <param name="strParentGuid">InternalId of the object it is in, empty for none.</param>
		protected void PrintHeader(XmlTextWriter objWriter, string strDisplayName, string strParentGuid)
		{
			objWriter.WriteElementString("guid", InternalId);
			objWriter.WriteElementString("parentguid", strParentGuid);
			objWriter.WriteElementString("name", strDisplayName);
		}

		/// <summary>
		/// Writes the notes element at the end of the print, if the options ask for it.
		/// </summary>
		protected void PrintNotes(XmlTextWriter objWriter)
		{
			if (_objCharacter.Options.PrintNotes)
				objWriter.WriteElementString("notes", _strNotes);
		}

		/// <summary>
		/// Writes the sourcebook and page elements of the print.
		/// </summary>
		protected void PrintSource(XmlTextWriter objWriter)
		{
			objWriter.WriteElementString("source", _objCharacter.Options.LanguageBookShort(_strSource));
			objWriter.WriteElementString("page", Page);
		}
	}
}
