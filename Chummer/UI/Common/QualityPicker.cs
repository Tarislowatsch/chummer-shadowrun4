using System;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// Lets the user pick and give up Qualities, and shows what came and went with them.
	/// </summary>
	public sealed class QualityPicker
	{
		private readonly IWin32Window _frmOwner;
		private readonly Character _objCharacter;
		private readonly FormFunctions _objFunctions;
		private readonly QualityEditor _objEditor;
		private readonly TreeView _treQualities;
		private readonly ContextMenuStrip _cmsQuality;
		private readonly TreeView _treCritterPowers;
		private readonly ContextMenuStrip _cmsCritterPowers;
		private readonly FormWeaponTree _objWeaponTree;
		private readonly Action _actChanged;

		/// <param name="frmOwner">Form that owns the dialogs.</param>
		/// <param name="objWeaponTree">Weapon list to append the Nodes of new Weapons to.</param>
		/// <param name="actChanged">Updates the form after each change.</param>
		public QualityPicker(IWin32Window frmOwner, Character objCharacter, FormFunctions objFunctions, QualityEditor objEditor, TreeView treQualities, ContextMenuStrip cmsQuality, TreeView treCritterPowers, ContextMenuStrip cmsCritterPowers, FormWeaponTree objWeaponTree, Action actChanged)
		{
			_frmOwner = frmOwner;
			_objCharacter = objCharacter;
			_objFunctions = objFunctions;
			_objEditor = objEditor;
			_treQualities = treQualities;
			_cmsQuality = cmsQuality;
			_treCritterPowers = treCritterPowers;
			_cmsCritterPowers = cmsCritterPowers;
			_objWeaponTree = objWeaponTree;
			_actChanged = actChanged;
		}

		/// <summary>
		/// The selected Quality, null if there is none.
		/// </summary>
		public Quality Selected
		{
			get
			{
				TreeNode objNode = _treQualities.SelectedNode;
				return objNode == null ? null : _objFunctions.FindQuality(objNode.Tag.ToString(), _objCharacter.Qualities);
			}
		}

		/// <summary>
		/// Pick Qualities for the character.
		/// </summary>
		/// <param name="funcAccept">Whether the character gets the Quality, told whether it is free.</param>
		public void Pick(Func<Quality, bool, bool> funcAccept)
		{
			frmSelectQuality frmPickQuality;
			do
			{
				frmPickQuality = new frmSelectQuality(_objCharacter);
				if (!Pick(frmPickQuality, funcAccept, _objEditor.Add))
					return;
			}
			while (frmPickQuality.AddAgain);
		}

		/// <summary>
		/// Pick a Quality that replaces another one.
		/// </summary>
		/// <param name="funcAccept">Whether the character gets the Quality.</param>
		public void PickReplacement(Quality objOld, Func<Quality, bool> funcAccept)
		{
			frmSelectQuality frmPickQuality = new frmSelectQuality(_objCharacter) { ForceCategory = objOld.Type.ToString(), IgnoreQuality = objOld.Name };
			Pick(frmPickQuality, (objNew, blnFree) => funcAccept(objNew), objNew => _objEditor.Swap(objOld, objNew));
		}

		// False if the user cancelled.
		private bool Pick(frmSelectQuality frmPickQuality, Func<Quality, bool, bool> funcAccept, Func<QualityCandidate, QualityChange> funcAdd)
		{
			if (frmPickQuality.ShowDialog(_frmOwner) == DialogResult.Cancel)
				return false;

			QualityCandidate objNew = _objEditor.Prepare(frmPickQuality.SelectedQuality, frmPickQuality.FreeCost);
			if (objNew == null)
				return false;

			if (funcAccept(objNew.Quality, frmPickQuality.FreeCost))
				Show(funcAdd(objNew));
			else
			{
				_objEditor.Discard(objNew);
				_actChanged();
			}
			return true;
		}

		/// <summary>
		/// Whether a Quality may go. The user is told if not, and asked if so.
		/// </summary>
		/// <param name="strQuestion">Question for a Quality the user chose, null to ask nothing.</param>
		public bool ConfirmRemoval(Quality objQuality, string strQuestion)
		{
			switch (objQuality.OriginSource)
			{
				case QualitySource.Metatype:
					FormFunctions.ShowRefusal(LanguageManager.Instance.GetString("Message_MetavariantQuality"), LanguageManager.Instance.GetString("MessageTitle_MetavariantQuality"));
					return false;
				case QualitySource.MetatypeRemovable:
					return _objFunctions.ConfirmDelete(LanguageManager.Instance.GetString("Message_DeleteMetatypeQuality").Replace("{0}", BuyOffPrice(objQuality)));
				default:
					return strQuestion == null || _objFunctions.ConfirmDelete(strQuestion);
			}
		}

		private string BuyOffPrice(Quality objQuality)
		{
			return _objCharacter.Created || _objCharacter.BuildMethod == CharacterBuildMethod.Karma
				? KarmaCost.Quality(_objCharacter.Options, -objQuality.BP) + " " + LanguageManager.Instance.GetString("String_Karma")
				: -objQuality.BP + " " + LanguageManager.Instance.GetString("String_BP");
		}

		/// <summary>
		/// Bring the lists to what came and went with a Quality, then update the form.
		/// </summary>
		public void Show(QualityChange objChange)
		{
			foreach (TreeView treTree in new[] { _treQualities, _treCritterPowers, _objWeaponTree.Root.TreeView })
				_objFunctions.RemoveNodes(objChange.RemovedIds, treTree);

			foreach (Quality objQuality in objChange.Qualities)
				_objFunctions.CreateQualityTreeNode(objQuality, _treQualities, _cmsQuality);
			if (objChange.Qualities.Count > 0)
				_objFunctions.SortTree(_treQualities);
			foreach (CritterPower objPower in objChange.CritterPowers)
				_objFunctions.CreateCritterPowerTreeNode(objPower, _treCritterPowers, _cmsCritterPowers);
			if (objChange.CritterPowers.Count > 0)
				_objFunctions.SortTree(_treCritterPowers);
			_objFunctions.ShowWeapons(objChange.Weapons, _objWeaponTree);

			_actChanged();
		}
	}
}
