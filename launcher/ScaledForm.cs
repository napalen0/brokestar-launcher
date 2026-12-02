using System;
using System.Windows.Forms;

namespace Foxhound
{
	internal class ScaledForm : Form
	{
		private bool fitted;

		protected override void OnLoad(EventArgs e)
		{
			if (!fitted)
			{
				fitted = true;
				Scaling.Fit(this);
			}
			base.OnLoad(e);
		}
	}
}
