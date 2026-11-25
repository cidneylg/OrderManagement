using System.ComponentModel;
using OrderManagement.Application.Common;

namespace OrderManagement.UnitTest.Mocks;

public class MockUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }

    public CancellationToken LastCancellationToken { get; private set; }
    public Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        LastCancellationToken = cancellationToken;

        SaveChangesCallCount++;

        return Task.CompletedTask;
    }
}
