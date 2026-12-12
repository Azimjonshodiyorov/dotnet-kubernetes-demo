using System.Text.Json;

namespace Demo.Application.Features.Enterprise;

public enum EnterpriseAction
{
    Identity,
    Members,
    SaveMember,
    Permissions,
    Organizations,
    CreateOrganization,
    Audit,
    Settings,
    SaveSetting,
    Quota,
    SaveQuota,
    Documents,
    CreateDocument,
    SubmitDocument,
    DecideDocument,
    Notifications,
    SendNotification,
    ReadNotification,
    Reports,
    Search,
    Localization,
    ImportOrganizations,
    ExportOrganizations,
    Dashboard,
    IntegrationEvents,
    ReceiveEvent,
    Jobs,
    EnqueueJob,
    Files,
    UploadFile,
    DownloadFile,
    DocumentHistory,
    DeleteFile,
    SaveFileQuota,
    RenameOrganization,
    ArchiveFileRequested
}

public interface IEnterpriseStore
{
    Task<JsonElement> ExecuteAsync(EnterpriseScope scope, EnterpriseAction action,
        IReadOnlyDictionary<string, object> parameters, CancellationToken cancellationToken);
}
