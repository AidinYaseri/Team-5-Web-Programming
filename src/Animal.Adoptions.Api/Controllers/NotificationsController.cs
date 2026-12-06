using Animal.Adoptions.Api.Services;
using Animal.Contracts;
using Animal.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Animal.Adoptions.Api.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    public sealed class NotificationsController(INotificationService notifications, ICurrentUser currentUser) : ControllerBase
    {
        [HttpGet]
        [Authorize(Policy = AuthorizationPolicies.NotificationsRead)]
        [ProducesResponseType<IReadOnlyList<NotificationResponse>>(StatusCodes.Status200OK)]
        public Task<IReadOnlyList<NotificationResponse>> Get([FromQuery] bool unreadOnly = false, CancellationToken cancellationToken = default) =>
            notifications.GetForUserAsync(currentUser.UserId, unreadOnly, cancellationToken);

        [HttpPost("{id:int}/read")]
        [Authorize(Policy = AuthorizationPolicies.NotificationsRead)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
        {
            var found = await notifications.MarkAsReadAsync(currentUser.UserId, id, cancellationToken);
            return found ? NoContent() : NotFound();
        }
    }
}
