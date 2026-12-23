using Lombiq.ChartJs.Constants;
using Lombiq.ChartJs.Models;
using Lombiq.ChartJs.Samples.Constants;
using Lombiq.ChartJs.Samples.Models;
using Lombiq.ChartJs.Samples.ViewModels.Sample;
using Microsoft.AspNetCore.Mvc;
using OrchardCore;
using OrchardCore.ContentFields.Indexing.SQL;
using OrchardCore.ContentManagement;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using YesSql;
using YesSql.Services;

namespace Lombiq.ChartJs.Samples.Controllers;

public sealed class SampleController : Controller
{
    private readonly IOrchardHelper _orchardHelper;
    private readonly ISession _session;
    private readonly IContentManager _contentManager;

    private sealed record MonthlyTransaction
    {
        public DateTime Date { get; init; }
        public double? Income { get; init; }
        public double? Expense { get; init; }
    }

    public SampleController(
        IOrchardHelper orchardHelper,
        ISession session,
        IContentManager contentManager)
    {
        _orchardHelper = orchardHelper;
        _session = session;
        _contentManager = contentManager;
    }

    // Generates a view(Views/Balance.cshtml) with bar chart using <chart> tag helper with two bars to display the
    // actual balance. It uses data from Income and Expense content types stored in db as dataset to it.
    // /Lombiq.ChartJs.Samples/Sample/Balance
    public async Task<IActionResult> Balance() =>
        View(new BalanceViewModel
        {
            Labels = [Labels.Balance],
            DataSets =
            [
                // You can find more detailed description about dataset here:
                // https://www.chartjs.org/docs/latest/charts/bar.html#dataset-properties
                new ChartJsDataSet
                {
                    Label = Labels.Incomes,
                    BackgroundColor = [ChartColors.IncomesBarChartBackgroundColor],
                    Data =
                    [
                        (await _session.QueryIndex<NumericFieldIndex>(
                            index =>
                                index.Published &&
                                index.Latest &&
                                index.ContentType == ContentTypes.Income &&
                                index.ContentPart == nameof(IncomePart) &&
                                index.ContentField == nameof(IncomePart.Amount) &&
                                index.Numeric != null)
                            .ListAsync(_orchardHelper.HttpContext?.RequestAborted ?? default))
                        .Select(index => decimal.ToDouble(index.Numeric ?? 0m))
                        .Sum(),
                    ],
                },
                new ChartJsDataSet
                {
                    Label = Labels.Expenses,
                    BackgroundColor = [ChartColors.ExpensesBarChartBackgroundColor],
                    Data =
                    [
                        (await _session.QueryIndex<NumericFieldIndex>(
                            index =>
                                index.Published &&
                                index.Latest &&
                                index.ContentType == ContentTypes.Expense &&
                                index.ContentPart == nameof(ExpensePart) &&
                                index.ContentField == nameof(ExpensePart.Amount) &&
                                index.Numeric != null)
                            .ListAsync(_orchardHelper.HttpContext?.RequestAborted ?? default))
                        .Select(index => decimal.ToDouble(index.Numeric ?? 0m))
                        .Sum(),
                    ],
                },
            ],
            Options = new
            {
                // These options below are to simplify UI testing.
                // You can find more detailed description here:
                // https://www.chartjs.org/docs/latest/configuration/
                Animation = new
                {
                    Duration = 0,
                },
                Layout = new
                {
                    Padding = 0,
                },
                // An example of minimal custom configuration, all unspecified properties will be filled in by the JS
                // library. (Back in Chart.js 2.x this setting was the default, so we restore it here for continuity.)
                Scales = new Dictionary<string, object>
                {
                    ["y"] = new
                    {
                        BeginAtZero = false,
                    },
                },
            },
        });
    // NEXT STATION: Go to Views/Balance.cshtml.

    // Generates a view(Views/History.cshtml) with line chart using <chart> tag helper with two lines to display the
    // monthly amount of incomes and expenses.
    // Both of them can be filtered with a tag assigned to it. The tag comes from OC taxonomy.
    // It uses data from Income and Expense content types stored in db as dataset to it.
    // /Lombiq.ChartJs.Samples/Sample/History
    public async Task<IActionResult> History(string? incomeTag = null, string? expenseTag = null)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var transactions = await GetMonthlyTransactionsAsync(incomeTag, expenseTag);

        return View(new HistoryViewModel
        {
            Labels = transactions.Keys
                .Order()
                .Select(item => item.ToString("MMMM yyyy", CultureInfo.InvariantCulture)),
            // You can find more detailed description about dataset here:
            // https://www.chartjs.org/docs/latest/charts/line.html#dataset-properties
            DataSets =
            [
                new ChartJsDataSet
                {
                    Label = Labels.Incomes,
                    BackgroundColor = [ChartColors.Transparent],
                    BorderColor = [ChartColors.IncomesLineChartBorderColor],
                    Data = transactions
                        .OrderBy(item => item.Key)
                        .Select(item => item.Value.Income),
                },
                new ChartJsDataSet
                {
                    Label = Labels.Expenses,
                    BackgroundColor = [ChartColors.Transparent],
                    BorderColor = [ChartColors.ExpensesLineChartBorderColor],
                    Data = transactions
                        .OrderBy(item => item.Key)
                        .Select(item => item.Value.Expense),
                },
            ],
            Options = new
            {
                // These options below are to simplify UI testing.
                // You can find more detailed description here:
                // https://www.chartjs.org/docs/latest/configuration/
                Animation = new
                {
                    Duration = 0,
                },
                Layout = new
                {
                    Padding = 0,
                },
            },
            IncomeTerms = await _contentManager.GetTaxonomyTermsDisplayTextsAsync(ContentItemIds.IncomeTagsTaxonomy),
            ExpenseTerms = await _contentManager.GetTaxonomyTermsDisplayTextsAsync(ContentItemIds.ExpenseTagsTaxonomy),
            IncomeTag = incomeTag ?? "*",
            ExpenseTag = expenseTag ?? "*",
        });
        // NEXT STATION: Go to Views/History.cshtml.
    }

    private async Task<IDictionary<DateTime, MonthlyTransaction>> GetMonthlyTransactionsAsync(string? incomeTag, string? expenseTag)
    {
        var incomeTagsFilter = (await GetItemIdsByTermIdAsync(ContentItemIds.IncomeTagsTaxonomy, incomeTag)).AsList();
        var expenseTagsFilter = (await GetItemIdsByTermIdAsync(ContentItemIds.ExpenseTagsTaxonomy, expenseTag)).AsList();

        return (await FindNumericFieldIndexesByTagsFilterAsync(incomeTag, incomeTagsFilter, expenseTag, expenseTagsFilter))
            .Join(
                await FindDateFieldIndexesByTagsFilterAsync(incomeTag, incomeTagsFilter, expenseTag, expenseTagsFilter),
                index => index.ContentItemId,
                index => index.ContentItemId,
                (numericIndex, dateIndex) =>
                    new
                    {
                        numericIndex.ContentItemId,
                        numericIndex.ContentType,
                        Date = dateIndex.Date!.Value,
                        Amount = numericIndex.Numeric ?? 0,
                    })
            .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1, 0, 0, 0, DateTimeKind.Utc))
            .OrderBy(monthly => monthly.Key)
            .Select(monthly =>
                new MonthlyTransaction
                {
                    Date = monthly.Key,
                    Income = monthly
                        .Where(transaction => transaction.ContentType == ContentTypes.Income)
                        .Sum(transaction => decimal.ToDouble(transaction.Amount)),
                    Expense = monthly
                        .Where(transaction => transaction.ContentType == ContentTypes.Expense)
                        .Sum(transaction => decimal.ToDouble(transaction.Amount)),
                }
            )
            .ToDictionary(monthly => monthly.Date);
    }

    private async Task<IEnumerable<string>> GetItemIdsByTermIdAsync(string taxonomyId, string? termId) =>
        string.IsNullOrEmpty(termId)
            ? []
            : (await _orchardHelper.QueryCategorizedContentItemsAsync(query => query
                .Where(taxIndex => taxIndex.TaxonomyContentItemId == taxonomyId)
                .Where(taxIndex => taxIndex.TermContentItemId == termId)))
                .Select(taxIndex => taxIndex.ContentItemId);

    private Task<IReadOnlyList<NumericFieldIndex>> FindNumericFieldIndexesByTagsFilterAsync(
        string? incomeTag,
        IEnumerable<string> incomeTagsFilter,
        string? expenseTag,
        IEnumerable<string> expenseTagsFilter) => _session
        .QueryIndex<NumericFieldIndex>(
            index =>
                index.Published &&
                index.Latest &&
                (index.ContentType == ContentTypes.Income || index.ContentType == ContentTypes.Expense) &&
                (index.ContentPart == nameof(IncomePart) || index.ContentPart == nameof(ExpensePart)) &&
                index.ContentField == nameof(TransactionPart.Amount) &&
                index.Numeric != null &&
                (
                    (index.ContentType == ContentTypes.Income &&
                        (string.IsNullOrEmpty(incomeTag) || index.ContentItemId.IsIn(incomeTagsFilter))) ||
                    (index.ContentType == ContentTypes.Expense &&
                        (string.IsNullOrEmpty(expenseTag) || index.ContentItemId.IsIn(expenseTagsFilter)))))
            .ListReadOnlyAsync(_orchardHelper.HttpContext?.RequestAborted ?? default);

    private Task<IReadOnlyList<DateFieldIndex>> FindDateFieldIndexesByTagsFilterAsync(
        string? incomeTag,
        IEnumerable<string> incomeTagsFilter,
        string? expenseTag,
        IEnumerable<string> expenseTagsFilter) => _session
        .QueryIndex<DateFieldIndex>(
            index =>
                index.Published &&
                index.Latest &&
                (index.ContentType == ContentTypes.Income || index.ContentType == ContentTypes.Expense) &&
                (index.ContentPart == nameof(IncomePart) || index.ContentPart == nameof(ExpensePart)) &&
                index.ContentField == nameof(TransactionPart.Date) &&
                index.Date != null &&
                (
                    (index.ContentType == ContentTypes.Income &&
                        (string.IsNullOrEmpty(incomeTag) || index.ContentItemId.IsIn(incomeTagsFilter))) ||
                    (index.ContentType == ContentTypes.Expense &&
                        (string.IsNullOrEmpty(expenseTag) || index.ContentItemId.IsIn(expenseTagsFilter)))))
            .ListReadOnlyAsync(_orchardHelper.HttpContext?.RequestAborted ?? default);
}
