using FluentValidation;
using Nop.Plugin.Misc.AeoContentRefresher.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

namespace Nop.Plugin.Misc.AeoContentRefresher.Validators;

public class ConfigurationValidator : BaseNopValidator<ConfigurationModel>
{
    public ConfigurationValidator(ILocalizationService localizationService)
    {
        RuleFor(model => model.Provider)
            .NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Fields.Provider.Required"));

        RuleFor(model => model.LlmModel)
            .NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Fields.Model.Required"));
    }
}
