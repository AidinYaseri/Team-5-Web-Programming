using Animal.Contracts;
using Animal.Adoptions.Data.Repositories;
using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Exceptions;
using Animal.Adoptions.Domain.Services;
using Animal.Adoptions.Api.Mapping;

namespace Animal.Adoptions.Api.Services
{
    public sealed class NotificationService(
        INotificationRepository notifications,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : INotificationService
    {
        public async Task<IReadOnlyList<NotificationResponse>> GetForUserAsync(int userId, bool unreadOnly, CancellationToken cancellationToken = default)
        {
            var results = await notifications.GetForUserAsync(userId, unreadOnly, cancellationToken);
            return results.Select(notification => notification.ToResponse()).ToList();
        }

        public Task CreateAsync(int userId, string message, CancellationToken cancellationToken = default)
        {
            if (userId <= 0)
            {
                throw new DomainValidationException("A valid user is required to create a notification.");
            }

            notifications.Add(new Notification
            {
                UserId = userId,
                Message = NotificationRules.ValidateMessage(message),
                Date = timeProvider.GetUtcNow().UtcDateTime,
                IsRead = false
            });

            // The operation that owns the broader transaction saves after all related changes are staged.
            return Task.CompletedTask;
        }

        public async Task<bool> MarkAsReadAsync(int userId, int notificationId, CancellationToken cancellationToken = default)
        {
            var notification = await notifications.GetForUserAsync(userId, notificationId, cancellationToken);
            if (notification is null)
            {
                return false;
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return true;
        }
    }
}
