namespace Chummer
{
	/// <summary>
	/// What keeps a value of a character from getting any higher or lower.
	/// </summary>
	public enum CreationLimit
	{
		None,
		AttributeLocked,
		AttributeBounds,
		OneAttributeAtMaximum,
		AttributePoints,
		PositiveQualities,
		MartialArtAdvantages,
		MartialArtManeuvers,
		NoComplexFormOptions,
		ComplexFormCapacity,
	}
}
