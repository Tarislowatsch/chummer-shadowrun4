using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	public partial class frmTest : Form
	{
		public frmTest()
		{
			InitializeComponent();
		}

		private void cmdTest_Click(object sender, EventArgs e)
		{
			txtOutput.Text = "";
			switch (cboTest.Text)
			{
				case "armor.xml":
					TestArmor();
					break;
				case "bioware.xml":
				case "cyberware.xml":
					TestCyberware(cboTest.Text);
					break;
				case "critters.xml":
					TestMetatype("critters.xml");
					break;
				case "gear.xml":
					TestGear();
					break;
				case "metatypes.xml":
					TestMetatype("metatypes.xml");
					break;
				case "qualities.xml":
					TestQuality();
					break;
				case "vehicles.xml":
					TestVehicles();
					break;
				case "weapons.xml":
					TestWeapons();
					break;
			}
			txtOutput.Text += "Done validation";
		}

		private void TestVehicles()
		{
			Character objCharacter = new Character();
			XmlDocument objXmlDocument = XmlManager.Instance.Load("vehicles.xml");
			pgbProgress.Minimum = 0;
			pgbProgress.Value = 0;
			pgbProgress.Maximum = objXmlDocument.SelectNodes("/chummer/vehicles/vehicle").Count;
			pgbProgress.Maximum += objXmlDocument.SelectNodes("/chummer/mods/mod").Count;

			// Vehicles.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/vehicles/vehicle"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					Vehicle objTemp = new Vehicle(objCharacter);
					objTemp.Create(objXmlGear);
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalCost\n";
					}
					try
					{
						string objValue = objTemp.TotalAccel;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAccel\n";
					}
					try
					{
						int objValue = objTemp.TotalArmor;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalArmor\n";
					}
					try
					{
						int objValue = objTemp.TotalBody;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalBody\n";
					}
					try
					{
						int objValue = objTemp.TotalHandling;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalHandling\n";
					}
					try
					{
						int objValue = objTemp.TotalSpeed;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalSpeed\n";
					}
					try
					{
						string objValue = objTemp.CalculatedAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedAvail\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}

			// Vehicle Mods.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/mods/mod"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					VehicleMod objTemp = new VehicleMod(objCharacter);
					objTemp.Create(objXmlGear, 1);
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalCost\n";
					}
					try
					{
						string objValue = objTemp.TotalAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
					try
					{
						int objValue = objTemp.CalculatedSlots;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedSlots\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}
		}

		private void TestWeapons()
		{
			Character objCharacter = new Character();
			XmlDocument objXmlDocument = XmlManager.Instance.Load("weapons.xml");
			pgbProgress.Minimum = 0;
			pgbProgress.Value = 0;
			pgbProgress.Maximum = objXmlDocument.SelectNodes("/chummer/weapons/weapon").Count;
			pgbProgress.Maximum += objXmlDocument.SelectNodes("/chummer/accessories/accessory").Count;
			pgbProgress.Maximum += objXmlDocument.SelectNodes("/chummer/mods/mod").Count;

			// Weapons.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/weapons/weapon"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					Weapon objTemp = new Weapon(objCharacter);
					objTemp.Create(objXmlGear);
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalCost\n";
					}
					try
					{
						string objValue = objTemp.TotalAP;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAP\n";
					}
					try
					{
						string objValue = objTemp.TotalAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
					try
					{
						string objValue = objTemp.TotalRC;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalRC\n";
					}
					try
					{
						int objValue = objTemp.TotalReach;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalReach\n";
					}
					try
					{
						string objValue = objTemp.CalculatedAmmo();
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedAmmo\n";
					}
					try
					{
						string objValue = objTemp.CalculatedConcealability();
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedConcealability\n";
					}
					try
					{
						string objValue = objTemp.CalculatedDamage();
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedDamage\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}

			// Weapon Accessories.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/accessories/accessory"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					WeaponAccessory objTemp = new WeaponAccessory(objCharacter);
					objTemp.Create(objXmlGear, "");
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedCost\n";
					}
					try
					{
						string objValue = objTemp.TotalAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}

			// Weapon Mods.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/mods/mod"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					WeaponMod objTemp = new WeaponMod(objCharacter);
					objTemp.Create(objXmlGear);
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedCost\n";
					}
					try
					{
						string objValue = objTemp.TotalAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}
		}

		private void TestArmor()
		{
			Character objCharacter = new Character();
			XmlDocument objXmlDocument = XmlManager.Instance.Load("armor.xml");
			pgbProgress.Minimum = 0;
			pgbProgress.Value = 0;
			pgbProgress.Maximum = objXmlDocument.SelectNodes("/chummer/armors/armor").Count;
			pgbProgress.Maximum += objXmlDocument.SelectNodes("/chummer/mods/mod").Count;

			// Armor.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/armors/armor"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					Armor objTemp = new Armor(objCharacter);
					objTemp.Create(objXmlGear);
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalCost\n";
					}
					try
					{
						int objValue = objTemp.TotalBallistic;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalBallistic\n";
					}
					try
					{
						int objValue = objTemp.TotalImpact;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalImpact\n";
					}
					try
					{
						string objValue = objTemp.TotalAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
					try
					{
						string objValue = objTemp.CalculatedCapacity;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedCapacity\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}

			// Armor Mods.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/mods/mod"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					ArmorMod objTemp = new ArmorMod(objCharacter);
					List<Weapon> lstWeaopns = new List<Weapon>();
					objTemp.Create(objXmlGear, 1, lstWeaopns);
					try
					{
						string objValue = objTemp.TotalAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
					try
					{
						string objValue = objTemp.CalculatedCapacity;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedCapacity\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}
		}

		private void TestGear()
		{
			Character objCharacter = new Character();
			XmlDocument objXmlDocument = XmlManager.Instance.Load("gear.xml");
			pgbProgress.Minimum = 0;
			pgbProgress.Value = 0;
			pgbProgress.Maximum = objXmlDocument.SelectNodes("/chummer/gears/gear").Count;

			// Gear.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/gears/gear"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					Gear objTemp = new Gear(objCharacter);
					List<Weapon> lstWeapons = new List<Weapon>();
					objTemp.Create(objXmlGear, objCharacter, 1, lstWeapons, "Blades");
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						if (objXmlGear["category"].InnerText != "Mook")
							txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalCost\n";
					}
					try
					{
						string objValue = objTemp.TotalAvail();
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
					try
					{
						string objValue = objTemp.CalculatedArmorCapacity;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedArmorCapacity\n";
					}
					try
					{
						string objValue = objTemp.CalculatedCapacity;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedCapacity\n";
					}
					try
					{
						int objValue = objTemp.CalculatedCost;
					}
					catch
					{
						if (objXmlGear["category"].InnerText != "Mook")
							txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedCost\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}
		}

		private void TestCyberware(string strFile)
		{
			string strPrefix = "";
			Improvement.ImprovementSource objSource = new Improvement.ImprovementSource();
			if (strFile == "bioware.xml")
			{
				strPrefix = "bioware";
				objSource = Improvement.ImprovementSource.Bioware;
			}
			else
			{
				strPrefix = "cyberware";
				objSource = Improvement.ImprovementSource.Cyberware;
			}

			Character objCharacter = new Character();
			XmlDocument objXmlDocument = XmlManager.Instance.Load(strFile);
			pgbProgress.Minimum = 0;
			pgbProgress.Value = 0;
			pgbProgress.Maximum = objXmlDocument.SelectNodes("/chummer/" + strPrefix + "s/" + strPrefix).Count;

			// Gear.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/" + strPrefix + "s/" + strPrefix))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					Cyberware objTemp = new Cyberware(objCharacter);
					objTemp.Create(objXmlGear, objCharacter, GlobalOptions.CyberwareGrades.GetGrade("Standard"), objSource, 1, new List<Weapon>());
					try
					{
						int objValue = objTemp.TotalCost;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalCost\n";
					}
					try
					{
						string objValue = objTemp.TotalAvail;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAvail\n";
					}
					try
					{
						int objValue = objTemp.TotalAgility;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalAgility\n";
					}
					try
					{
						int objValue = objTemp.TotalBody;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalBody\n";
					}
					try
					{
						int objValue = objTemp.TotalStrength;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed TotalStrength\n";
					}
					try
					{
						string objValue = objTemp.CalculatedCapacity;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedCapacity\n";
					}
					try
					{
						decimal objValue = objTemp.CalculatedESS;
					}
					catch
					{
						txtOutput.Text += objXmlGear["name"].InnerText + " failed CalculatedESS\n";
					}
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}
		}

		private void TestQuality()
		{
			Character objCharacter = new Character();
			XmlDocument objXmlDocument = XmlManager.Instance.Load("qualities.xml");
			pgbProgress.Minimum = 0;
			pgbProgress.Value = 0;
			pgbProgress.Maximum = objXmlDocument.SelectNodes("/chummer/qualities/quality").Count;

			// Qualities.
			foreach (XmlNode objXmlGear in objXmlDocument.SelectNodes("/chummer/qualities/quality"))
			{
				pgbProgress.Value++;
				Application.DoEvents();
				try
				{
					List<Weapon> objWeapons = new List<Weapon>();
					Quality objTemp = new Quality(objCharacter);
					objTemp.Create(objXmlGear, objCharacter, QualitySource.Selected, objWeapons);
				}
				catch
				{
					txtOutput.Text += objXmlGear["name"].InnerText + " general failure\n";
				}
			}
		}

		void TestMetatype(string strFile)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load(strFile);

			pgbProgress.Minimum = 0;
			pgbProgress.Value = 0;
			pgbProgress.Maximum = objXmlDocument.SelectNodes("/chummer/metatypes/metatype").Count;

			foreach (XmlNode objXmlMetatype in objXmlDocument.SelectNodes("/chummer/metatypes/metatype"))
			{
				pgbProgress.Value++;
				Application.DoEvents();

				Character _objCharacter = new Character();

				try
				{
					int intForce = 0;
					if (objXmlMetatype["forcecreature"] != null)
						intForce = 1;

					new MetatypeEditor(_objCharacter).Assign(new MetatypeChoice(strFile, objXmlMetatype["name"].InnerText) { Force = intForce });
				}
				catch
				{
					txtOutput.Text += _objCharacter.Metatype + " general failure\n";
				}
			}
		}
	}
}