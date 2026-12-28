using Lombiq.ChartJs.Models;
using System.Collections.Generic;

namespace Lombiq.ChartJs.Samples.ViewModels.Sample;

// Here you can see the data structure passed to the view
public class HistoryViewModel
{
    public required IEnumerable<string> Labels { get; set; }
    public required IEnumerable<ChartJsDataSet> DataSets { get; set; }
    public required object Options { get; set; }
    // We need IncomeTerms and ExpenseTerms to transfer data from controller to view, so setter is required.
#pragma warning disable CA2227 // Collection properties should be read only
    public required IDictionary<string, string> IncomeTerms { get; set; }
    public required IDictionary<string, string> ExpenseTerms { get; set; }
#pragma warning restore CA2227 // Collection properties should be read only
    public required string IncomeTag { get; set; }
    public required string ExpenseTag { get; set; }
}

// NEXT STATION: Go to Controllers/SampleController.cs.
