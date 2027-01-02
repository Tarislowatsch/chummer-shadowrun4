using System;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The save file linked to a spirit or a sprite.
	[Collection(AppHost.Collection)]
	public class SpiritLinkTests
	{
		[Theory]
		[InlineData(Fixtures.MagicianInCreation, false)]
		[InlineData(Fixtures.Magician, false)]
		[InlineData(Fixtures.TechnomancerInCreation, true)]
		[InlineData(Fixtures.Technomancer, true)]
		public void RemovingTheLinkCrashes(string fixture, bool sprite)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				SpiritControl control = sprite ? SpiritForms.AddSprite(form) : SpiritForms.Add(form);
				control.SpiritObject.FileName = @"C:\critter.chum";
				control.SpiritObject.RelativeFileName = "../critter.chum";
				FormHost.SetClean(form);

				TargetInvocationException thrown = Assert.Throws<TargetInvocationException>(
					() => FormHost.Click(control, "tsRemoveCharacter_Click"));

				Assert.IsType<UriFormatException>(thrown.InnerException);
				Assert.Equal("", control.SpiritObject.FileName);
				Assert.False(FormHost.IsDirty(form));
			}, dialog => false, buttons: new[] { FormHost.IDYES });
		}
	}
}
