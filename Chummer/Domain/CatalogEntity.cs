using System;
using System.Xml;

namespace Chummer
{
	// - the identity every catalog entity shares: one place for the print fields to grow
	// - Page and the translated names stay in the classes: they translate in two different ways
	public abstract class CatalogEntity
	{
		protected Guid _guiID = new Guid();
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
		/// Writes the sourcebook and page elements of the print.
		/// </summary>
		protected void PrintSource(XmlTextWriter objWriter)
		{
			objWriter.WriteElementString("source", _objCharacter.Options.LanguageBookShort(_strSource));
			objWriter.WriteElementString("page", Page);
		}
	}
}
