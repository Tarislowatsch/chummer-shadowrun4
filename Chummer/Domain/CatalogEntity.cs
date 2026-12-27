using System;
using System.Windows.Forms;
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
		/// Key of the object's entry in the data files, empty if it has none.
		/// </summary>
		protected abstract string SourceId { get; }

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
		/// Gives the object a new id if its Create was cancelled, for a caller that keeps it.
		/// </summary>
		public void KeepWithoutChoice()
		{
			if (_guiID == Guid.Empty)
				_guiID = Guid.NewGuid();
		}

		/// <inheritdoc cref="KeepWithoutChoice()"/>
		/// <param name="objNode">TreeNode that Create was given.</param>
		public void KeepWithoutChoice(TreeNode objNode)
		{
			if (_guiID != Guid.Empty)
				return;

			KeepWithoutChoice();
			objNode.Tag = InternalId;
		}

		/// <summary>
		/// Reads the id from a save, a new one if the save has the empty id.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		protected static Guid LoadGuid(XmlNode objNode)
		{
			// Older versions saved it after a cancelled choice.
			Guid guiSaved = Guid.Parse(objNode["guid"].InnerText);
			return guiSaved == Guid.Empty ? Guid.NewGuid() : guiSaved;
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
		/// Writes the head of the print: the ids, the key of the data entry and the name element.
		/// </summary>
		/// <param name="strDisplayName">The class's own display name, translated.</param>
		/// <param name="strParentGuid">InternalId of the object it is in, empty for none.</param>
		protected void PrintHeader(XmlTextWriter objWriter, string strDisplayName, string strParentGuid)
		{
			objWriter.WriteElementString("guid", InternalId);
			objWriter.WriteElementString("parentguid", strParentGuid);
			objWriter.WriteElementString("sourceid", SourceId);
			objWriter.WriteTranslated("name", strDisplayName, _strName);
		}

		/// <summary>
		/// Writes the choice that belongs to the object, such as the Skill of a Quality.
		/// </summary>
		/// <param name="strExtra">The choice as it is saved.</param>
		protected static void PrintExtra(XmlTextWriter objWriter, string strExtra)
		{
			objWriter.WriteTranslated("extra", LanguageManager.Instance.TranslateExtra(strExtra), strExtra);
		}

		/// <summary>
		/// Writes a block of the data entry unchanged, such as its bonus. An empty one is left out.
		/// </summary>
		/// <param name="objBlock">The block as the object keeps it, null for none.</param>
		protected static void PrintBlock(XmlTextWriter objWriter, XmlNode objBlock)
		{
			if (objBlock != null && objBlock.HasChildNodes)
				objBlock.WriteTo(objWriter);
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
			objWriter.WriteTranslated("source", _objCharacter.Options.LanguageBookShort(_strSource), _strSource);
			objWriter.WriteTranslated("page", Page, _strPage);
		}
	}
}
