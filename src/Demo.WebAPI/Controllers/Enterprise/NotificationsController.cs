using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise")]
public sealed class NotificationsController(IEnterpriseStore store, IConfiguration configuration, IHostEnvironment environment)
    : EnterpriseControllerBase(store, configuration, environment)
{
    [HttpGet("notifications")]
    public Task<IActionResult> Notifications(CancellationToken token, Guid after = default) =>
        Run(EnterpriseAction.Notifications, token, ("after", after));
    [HttpPost("notifications")]
    public Task<IActionResult> Send(NotificationInput input, CancellationToken token) =>
        Run(EnterpriseAction.SendNotification, token, ("id", Guid.NewGuid()),
            ("recipient", Text(input.Recipient, 200)), ("message", Text(input.Message, 1000)));
    [HttpPost("notifications/{id:guid}/read")]
    public Task<IActionResult> Read(Guid id, CancellationToken token) =>
        Run(EnterpriseAction.ReadNotification, token, ("id", id));
    public sealed record NotificationInput(string Recipient, string Message);
}
