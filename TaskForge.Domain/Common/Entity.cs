namespace TaskForge.Domain.Common;

/// <summary>
/// Base class for all aggregate entities. Holds the identity and the
/// domain-event collection that is drained by the persistence layer.
/// </summary>
public abstract class Entity
{
    public int Id { get; private set; }

    private readonly List<DomainEvent> _domainEvents = new();

    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(DomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
