using System.Text.Json;
using Library.Domain;
using Microsoft.JSInterop;

namespace Library.Web;

public sealed class LibraryApp
{
    public const string StorageKey = "ar-library-demo-v5";

    private readonly IJSRuntime _js;
    private bool _initialized;

    public LibraryApp(IJSRuntime js) => _js = js;

    public LibraryStore Store { get; private set; } = new();
    public bool Ready { get; private set; }
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        _initialized = true;
        try
        {
            var json = await _js.InvokeAsync<string?>("arLibrary.load", StorageKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var stored = JsonSerializer.Deserialize(json, LibraryJsonContext.Default.LibraryStore);
                if (stored is not null)
                {
                    Normalize(stored);
                    Store = stored;
                    Ready = true;
                    return;
                }
            }
        }
        catch (Exception)
        {
            // Missing, blocked, or unreadable browser storage falls back to the sample library.
        }

        await ResetAsync();
    }

    public async Task ResetAsync()
    {
        Store = DemoSeed.Create(Today);
        Ready = true;
        await SaveAsync();
    }

    public async Task SaveAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(Store, LibraryJsonContext.Default.LibraryStore);
            await _js.InvokeVoidAsync("arLibrary.save", StorageKey, json);
        }
        catch (JSException)
        {
        }
    }

    private static void Normalize(LibraryStore store)
    {
        store.Policy ??= new CirculationPolicy();
        store.Titles ??= [];
        store.Copies ??= [];
        store.Vendors ??= [];
        store.PurchaseOrders ??= [];
        store.Ledger ??= [];
        store.Members ??= [];
        store.Loans ??= [];
        store.Charges ??= [];
        store.Payments ??= [];
        store.Reviews ??= [];
        store.Repairs ??= [];
        foreach (var repair in store.Repairs)
            repair.Events ??= [];
        foreach (var order in store.PurchaseOrders)
            order.Lines ??= [];
    }
}
