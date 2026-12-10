using Lombiq.ChartJs.Models;
using System.Collections.Generic;

namespace Lombiq.ChartJs.Samples.ViewModels.Sample;

// Here you can see the data structure passed to the view
public class BalanceViewModel
{
    public required IEnumerable<string> Labels { get; set; }
    public required IEnumerable<ChartJsDataSet> DataSets { get; set; }
    public required object Options { get; set; }
}

// NEXT STATION: Go to Controllers/SampleController.cs.
