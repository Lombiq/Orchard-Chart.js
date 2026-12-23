using Lombiq.ChartJs.Samples.Controllers;
using Lombiq.HelpfulLibraries.OrchardCore.Navigation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace Lombiq.ChartJs.Samples.Navigation;

public class ChartJsSamplesNavigationProvider : MainMenuNavigationProviderBase
{
    public ChartJsSamplesNavigationProvider(
        IHttpContextAccessor hca,
        IStringLocalizer<ChartJsSamplesNavigationProvider> stringLocalizer)
        : base(hca, stringLocalizer)
    {
    }

    protected override void Build(NavigationBuilder builder)
    {
        if (_hca.HttpContext is not { } context) return;

        builder
            .Add(T["ChartJs Samples"], builder => builder
                .Add(T["Balance"], itemBuilder => itemBuilder
                    .ActionTask<SampleController>(context, controller => controller.Balance()))
                .Add(T["History"], itemBuilder => itemBuilder
                    .ActionTask<SampleController>(context, controller => controller
                        .History(incomeTag: null, expenseTag: null))));
    }
}
