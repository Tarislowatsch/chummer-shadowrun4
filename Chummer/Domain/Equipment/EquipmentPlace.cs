using System;

namespace Chummer
{
	/// <summary>
	/// An item of a character and what it is built into.
	/// </summary>
	public sealed class EquipmentPlace
	{
		private readonly Func<string> _funcName;
		private readonly Func<string> _funcAvail;

		// Both are calculated on demand: not every reader needs them.
		internal EquipmentPlace(CatalogEntity objItem, EquipmentPlace objHolder, Func<string> funcName, Func<string> funcAvail, bool blnBuiltIn = false)
		{
			Item = objItem;
			Holder = objHolder;
			_funcName = funcName;
			_funcAvail = funcAvail;
			BuiltIn = blnBuiltIn;
		}

		public CatalogEntity Item { get; }

		/// <summary>
		/// What the item is built into, null if the character carries it directly.
		/// </summary>
		public EquipmentPlace Holder { get; }

		/// <summary>
		/// Whether the item came with its holder.
		/// </summary>
		public bool BuiltIn { get; }

		/// <summary>
		/// Name in the user's language.
		/// </summary>
		public string Name
		{
			get { return _funcName(); }
		}

		/// <summary>
		/// Availability in the user's language, including what is built into the item.
		/// </summary>
		public string Avail
		{
			get { return _funcAvail(); }
		}

		/// <summary>
		/// The item the character carries directly.
		/// </summary>
		public EquipmentPlace Root
		{
			get { return Holder == null ? this : Holder.Root; }
		}
	}
}
