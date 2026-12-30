using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Equipment whose cost the Black Market Pipeline Quality can lower.
	/// </summary>
	public abstract class DiscountableEntity : CatalogEntity
	{
		protected bool _blnDiscountCost = false;

		protected DiscountableEntity(Character objCharacter) : base(objCharacter)
		{
		}

		/// <summary>
		/// Whether or not the cost should be discounted by 10% through the Black Market Pipeline Quality.
		/// </summary>
		public bool DiscountCost
		{
			get
			{
				return !_objCharacter.Created && _blnDiscountCost;
			}
			set
			{
				_blnDiscountCost = value;
			}
		}

		/// <summary>
		/// Reads the notes and the discount, both of which a save may lack.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		protected void LoadNotesAndDiscount(XmlNode objNode)
		{
			OptionalField.Read(objNode, "notes", ref _strNotes);
			OptionalField.Read(objNode, "discountedcost", ref _blnDiscountCost);
		}
	}
}
