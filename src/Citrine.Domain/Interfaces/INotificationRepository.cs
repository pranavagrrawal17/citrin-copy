using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Domain.Entities;

namespace Citrine.Domain.Interfaces;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(int id);
    Task<IEnumerable<Notification>> GetAllAsync();
    Task<Notification> AddAsync(Notification entity);
    Task UpdateAsync(Notification entity);
    Task DeleteAsync(Notification entity);
}
