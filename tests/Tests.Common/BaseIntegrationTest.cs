using System.Net.Http.Headers;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Tests.Common;

public abstract class BaseIntegrationTest : IClassFixture<IntegrationTestWebFactory>, IDisposable
{
    private readonly IServiceScope _scope;

    protected readonly ApplicationDbContext Context;
    protected readonly HttpClient Client;
    protected readonly TestNotificationService NotificationService;
    protected readonly TestFileStorage FileStorage;

    protected BaseIntegrationTest(IntegrationTestWebFactory factory)
    {
        _scope = factory.Services.CreateScope();
        Context = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        NotificationService = factory.NotificationService;
        FileStorage = factory.FileStorage;

        Client = factory.WithWebHostBuilderMock()
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
    }

    public void Dispose()
    {
        _scope.Dispose();
    }
}
