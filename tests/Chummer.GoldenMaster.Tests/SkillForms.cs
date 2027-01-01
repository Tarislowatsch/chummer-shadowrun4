using System.Linq;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// Skills and skill groups, on the character and in the career form.
	internal static class SkillForms
	{
		internal static Skill Skill(Character character, string name)
		{
			return character.Skills.Single(skill => skill.Name == name);
		}

		internal static SkillGroup Group(Character character, string name)
		{
			return character.SkillGroups.Single(group => group.Name == name);
		}

		internal static SkillControl Active(Form form, string name)
		{
			return Controls<SkillControl>(form, "panActiveSkills").Single(skill => skill.SkillName == name);
		}

		internal static SkillControl Knowledge(Form form, string name)
		{
			return Controls<SkillControl>(form, "panKnowledgeSkills")
				.Single(skill => skill.SkillName == name);
		}

		internal static SkillGroupControl GroupControl(Form form, string name)
		{
			return Controls<SkillGroupControl>(form, "panSkillGroups")
				.Single(group => group.GroupName == name);
		}

		// The control asks for karma only when its combo box loses focus.
		internal static void Specialize(SkillControl skill, string specialization)
		{
			FormHost.Click(skill, "cmdChangeSpec_Click");
			FormHost.ControlField<ComboBox>(skill, "cboSpec").Text = specialization;
			FormHost.Click(skill, "cboSpec_Leave");
		}

		internal static T[] Controls<T>(Form form, string panel)
		{
			return FormHost.ControlField<Panel>(form, panel).Controls.OfType<T>().ToArray();
		}
	}
}
