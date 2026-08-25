using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Raven.Client.Documents;
using Raven.Client.Documents.Indexes;

namespace Raven.DependencyInjection;

/// <summary>
/// Short-lived service that create indices in RavenDB database.
/// </summary>
/// <example>
/// Add this to your Program.cs:
/// <![CDATA[
/// builder.Services.AddHostedService<RavenDbIndexCreationService<Program>>();
/// ]]>
/// </example>
/// <param name="documentStore">RavenDB document store</param>
/// <typeparam name="T">Type of the assembly where indices will be scanned and installed into the database</typeparam>
public class RavenDbIndexCreationService<T>(IDocumentStore documentStore) : IHostedService
{
    private readonly Assembly _indexAssembly = typeof(T).Assembly;

    /// <summary>
    /// Performs index creation
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await IndexCreation.CreateIndexesAsync(_indexAssembly, documentStore, token: cancellationToken);
    }

    /// <summary>
    /// Does nothing, supports the framework.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Completed task</returns>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}