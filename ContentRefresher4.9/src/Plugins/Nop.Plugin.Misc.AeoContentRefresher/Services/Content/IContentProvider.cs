using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

public interface IContentProvider
{
    ContentType ContentType { get; }

    Task<IList<ContentCandidateDto>> FindCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings);

    Task<ContentSnapshot> GetSnapshotAsync(ContentCandidateDto candidate);

    Task PublishAsync(ContentCandidateDto candidate, string finalBody, PublishOptions options);
}
