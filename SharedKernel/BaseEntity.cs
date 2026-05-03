using System;
using System.Collections.Generic;

namespace SharedKernel
{
    /// <summary>
    /// Base class for all Domain Entities. Contains common properties like Id and Domain Events.
    /// [SOLID] Single Responsibility: Only manages the identity and events of an entity.
    /// </summary>
    public abstract class BaseEntity<TId>
    {
        public TId Id { get; set; } = default!;
        
        // Audit properties
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public bool IsDeleted { get; set; } = false;
        
        // Domain Events for Event-Driven Architecture
        private readonly List<object> _domainEvents = new();
        public IReadOnlyCollection<object> DomainEvents => _domainEvents.AsReadOnly();

        public void AddDomainEvent(object domainEvent)
        {
            _domainEvents.Add(domainEvent);
        }

        public void ClearDomainEvents()
        {
            _domainEvents.Clear();
        }
    }
}
