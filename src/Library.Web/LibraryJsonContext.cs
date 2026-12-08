using System.Text.Json.Serialization;
using Library.Domain;

namespace Library.Web;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(LibraryStore))]
public sealed partial class LibraryJsonContext : JsonSerializerContext;
