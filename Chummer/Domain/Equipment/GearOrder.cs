namespace Chummer
{
	/// <summary>
	/// What the user picked in the dialog for Gear.
	/// </summary>
	public sealed class GearOrder
	{
		public string Name { get; set; }

		/// <summary>
		/// Some names stand for several entries that differ in their category.
		/// </summary>
		public string Category { get; set; }

		public int Rating { get; set; }

		public int Quantity { get; set; } = 1;

		/// <summary>
		/// Markup in percent.
		/// </summary>
		public int Markup { get; set; }

		/// <summary>
		/// Whether the character gets it without paying.
		/// </summary>
		public bool Free { get; set; }

		public bool DoItYourself { get; set; }

		public bool Hacked { get; set; }

		/// <summary>
		/// Whether it is an Inherent Program, for a character that can have one.
		/// </summary>
		public bool Inherent { get; set; }

		public bool Aerodynamic { get; set; }

		/// <summary>
		/// Whether it joins carried Gear of the same kind.
		/// </summary>
		public bool Stack { get; set; }

		/// <summary>
		/// The stack it joins rather than another one of the same kind, null for the first.
		/// </summary>
		public Gear MoreOf { get; set; }

		/// <summary>
		/// Answer to the question for a choice, empty to ask the user.
		/// </summary>
		public string ForcedValue { get; set; } = "";
	}
}
