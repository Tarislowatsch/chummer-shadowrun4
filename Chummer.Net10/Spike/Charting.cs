// Spike: stand-in for System.Windows.Forms.DataVisualization, which has no net10 or Majorsilence port.
// - covers exactly what frmCareer uses for the two expense charts; draws nothing
// - the real replacement is a self-drawn chart (P8-01)
using System.Collections.Generic;
using System.ComponentModel;
using Majorsilence.Forms;

namespace Majorsilence.Forms.DataVisualization.Charting
{
	public enum SeriesChartType { Area }

	public class Chart : Control, ISupportInitialize
	{
		public List<ChartArea> ChartAreas { get; } = new List<ChartArea>();
		public List<Series> Series { get; } = new List<Series>();
		public void BeginInit() { }
		public void EndInit() { }
	}

	public class ChartArea
	{
		public string Name { get; set; }
		public Axis AxisX { get; } = new Axis();
		public Axis AxisY { get; } = new Axis();
	}

	public class Axis
	{
		public string Title { get; set; }
		public double Minimum { get; set; }
		public double Maximum { get; set; }
		public LabelStyle LabelStyle { get; } = new LabelStyle();
	}

	public class LabelStyle
	{
		public bool Enabled { get; set; }
	}

	public class Series
	{
		public string Name { get; set; }
		public string ChartArea { get; set; }
		public bool IsVisibleInLegend { get; set; }
		public SeriesChartType ChartType { get; set; }
		public bool IsXValueIndexed { get; set; }
		public System.Drawing.Color Color { get; set; }
		public DataPoints Points { get; } = new DataPoints();
	}

	public class DataPoints
	{
		public void AddXY(double x, double y) { }
	}
}
