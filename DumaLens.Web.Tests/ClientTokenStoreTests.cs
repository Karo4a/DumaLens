using DumaLens.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using System.Security.Cryptography;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Тесты хранилища токенов браузера: нечитаемый payload (сменился ключ DataProtection)
/// равносилен отсутствию токена и сбрасывает обе записи, а не роняет цепь
/// </summary>
public class ClientTokenStoreTests
{
    /// <summary>
    /// CryptographicException при расшифровке: null и обе записи удалены
    /// </summary>
    [Fact]
    public async Task GetAccessToken_InvalidPayload_ReturnsNullAndClearsBothKeys()
    {
        var js = new FakeJsRuntime("CfDJ8garbage-invalid-payload");
        var storage = new ProtectedLocalStorage(js, new ThrowingDataProtectionProvider());
        var store = new ClientTokenStore(storage);

        var token = await store.GetAccessTokenAsync();

        token.Should().BeNull();
        js.DeletedKeys.Should().BeEquivalentTo("dl_access_token", "dl_refresh_token");
    }

    /// <summary>
    /// Пустое значение браузера тоже нечитаемо: токена нет, записи сбрасываются
    /// </summary>
    [Fact]
    public async Task GetAccessToken_EmptyValue_ReturnsNull()
    {
        var js = new FakeJsRuntime(returnValue: string.Empty);
        var storage = new ProtectedLocalStorage(js, new ThrowingDataProtectionProvider());
        var store = new ClientTokenStore(storage);

        var token = await store.GetAccessTokenAsync();

        token.Should().BeNull();
        js.DeletedKeys.Should().Contain("dl_access_token");
    }

    private sealed class FakeJsRuntime : IJSRuntime
    {
        private readonly object? returnValue;

        public FakeJsRuntime(object? returnValue = null)
        {
            this.returnValue = returnValue;
        }

        public List<string> DeletedKeys { get; } = [];

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if ((identifier.Contains("removeItem", StringComparison.Ordinal) || identifier.Contains("delete", StringComparison.Ordinal))
                && args is { Length: > 0 })
            {
                DeletedKeys.Add((string)args[^1]!);
            }

            if (typeof(TValue) == typeof(IJSVoidResult))
            {
                return ValueTask.FromResult(default(TValue)!);
            }

            return ValueTask.FromResult((TValue)returnValue!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => InvokeAsync<TValue>(identifier, args);
    }

    private sealed class ThrowingDataProtectionProvider : IDataProtectionProvider
    {
        public IDataProtector CreateProtector(string purpose) => new ThrowingDataProtector();
    }

    private sealed class ThrowingDataProtector : IDataProtector
    {
        public IDataProtector CreateProtector(string purpose) => this;

        public byte[] Protect(byte[] plaintext) => plaintext;

        public byte[] Unprotect(byte[] protectedData)
            => throw new CryptographicException("The payload was invalid.");
    }
}