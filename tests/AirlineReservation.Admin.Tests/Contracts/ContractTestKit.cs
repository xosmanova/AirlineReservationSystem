using System.Collections;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Admin.Services;

namespace AirlineReservation.Admin.Tests.Contracts;

/// <summary>
/// API DTO ↔ Admin ViewModel müqavilə yoxlaması üçün köməkçilər.
/// DTO hər sahəsi dolu nümunə ilə yaradılır, API-nin JSON parametrləri ilə serializasiya olunur,
/// real Admin <see cref="ApiClient"/> ilə ViewModel-ə oxunur və boş qalan sahələr axtarılır.
/// </summary>
internal static class ContractTestKit
{
    /// <summary>API-nin (AddControllers + JsonStringEnumConverter) istifadə etdiyi parametrlər.</summary>
    private static readonly JsonSerializerOptions ApiJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly DateTime SampleDateUtc = new(2026, 3, 15, 10, 30, 0, DateTimeKind.Utc);

    public static T CreateSample<T>() => (T)CreateSample(typeof(T), "root", 0)!;

    /// <summary>DTO-nu API-nin göndərdiyi kimi ApiResponse zərfinə qoyub Admin ApiClient ilə oxuyur.</summary>
    public static async Task<TViewModel> RoundTripAsync<TViewModel>(object apiPayload)
    {
        var envelope = new { success = true, message = "OK", data = apiPayload, statusCode = 200 };
        var json = JsonSerializer.Serialize(envelope, ApiJsonOptions);

        var client = new ApiClient(new HttpClient(new StaticJsonHandler(json))
        {
            BaseAddress = new Uri("http://localhost")
        });

        // ApiClient tip uyğunsuzluğunda sakitcə boş obyekt qaytara bilir (fallback) — ona görə əvvəlcə
        // eyni parametrlərlə ciddi deserializasiya: uyğunsuz tip burada JsonException atır.
        JsonSerializer.Deserialize<Admin.Models.Common.ApiResponse<TViewModel>>(json, ApiClient.JsonOptions);

        var response = await client.GetAsync<TViewModel>("/contract");
        Assert.NotNull(response);
        Assert.True(response!.Data is not null,
            $"{typeof(TViewModel).Name} deserializasiya olunmadı (tip uyğunsuzluğu?). Cavab: {response.Message}");
        return response.Data!;
    }

    /// <summary>ViewModel-də setter-i olan, amma API-dən dəyər almayan sahələrin yollarını qaytarır.</summary>
    public static List<string> FindEmptyMembers(object? value, ISet<string>? ignoredPaths = null)
    {
        var empty = new List<string>();
        Walk(value, "", empty, ignoredPaths ?? new HashSet<string>(), 0);
        return empty;
    }

    public static void AssertFullyPopulated(object? value, params string[] ignoredPaths)
    {
        var empty = FindEmptyMembers(value, new HashSet<string>(ignoredPaths));
        Assert.True(empty.Count == 0,
            $"{value?.GetType().Name}: API-dən dəyər almayan sahələr:{Environment.NewLine}  " +
            string.Join(Environment.NewLine + "  ", empty));
    }

    private static void Walk(object? value, string path, List<string> empty, ISet<string> ignored, int depth)
    {
        if (value is null || depth > 6) return;
        var type = value.GetType();
        if (IsLeaf(type)) return;

        if (value is IEnumerable enumerable and not string)
        {
            var first = enumerable.Cast<object?>().FirstOrDefault();
            Walk(first, path + "[0]", empty, ignored, depth + 1);
            return;
        }

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            // Yalnız JSON-dan doldurula bilən sahələr: hesablanan (get-only) sahələr yoxlanmır.
            if (prop.GetIndexParameters().Length > 0 || prop.SetMethod is not { IsPublic: true }) continue;

            var propPath = path.Length == 0 ? prop.Name : $"{path}.{prop.Name}";
            if (ignored.Contains(propPath) || ignored.Contains(NormalizeIndexes(propPath))) continue;

            var propValue = prop.GetValue(value);
            if (IsEmpty(propValue, prop.PropertyType))
            {
                empty.Add(propPath);
                continue;
            }

            Walk(propValue, propPath, empty, ignored, depth + 1);
        }
    }

    private static string NormalizeIndexes(string path) => path.Replace("[0]", "[]");

    private static bool IsEmpty(object? value, Type declaredType)
    {
        if (value is null) return true;
        if (value is string s) return string.IsNullOrWhiteSpace(s);
        if (value is IEnumerable e) return !e.Cast<object?>().Any();

        var type = Nullable.GetUnderlyingType(declaredType) ?? declaredType;
        if (type.IsValueType && !type.IsEnum && type != typeof(bool))
        {
            return value.Equals(Activator.CreateInstance(type));
        }

        if (type == typeof(bool)) return !(bool)value;
        if (type.IsEnum) return Convert.ToInt64(value) == Convert.ToInt64(Activator.CreateInstance(type));
        return false;
    }

    private static bool IsLeaf(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal)
               || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly)
               || type == typeof(TimeOnly) || type == typeof(TimeSpan) || type == typeof(Guid);
    }

    private static object? CreateSample(Type type, string name, int depth)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying is not null) return CreateSample(underlying, name, depth);

        var seed = Math.Abs(StringComparer.Ordinal.GetHashCode(name)) % 900 + 7;

        if (type == typeof(string)) return $"{name}-{seed}";
        if (type == typeof(bool)) return true;
        if (type == typeof(int)) return seed;
        if (type == typeof(long)) return (long)seed;
        if (type == typeof(short)) return (short)seed;
        if (type == typeof(byte)) return (byte)(seed % 200 + 1);
        if (type == typeof(decimal)) return seed + 0.25m;
        if (type == typeof(double)) return seed + 0.25d;
        if (type == typeof(float)) return seed + 0.25f;
        if (type == typeof(DateTime)) return SampleDateUtc.AddMinutes(seed);
        if (type == typeof(DateTimeOffset)) return new DateTimeOffset(SampleDateUtc.AddMinutes(seed));
        if (type == typeof(DateOnly)) return DateOnly.FromDateTime(SampleDateUtc.AddDays(seed % 20));
        if (type == typeof(TimeOnly)) return TimeOnly.FromDateTime(SampleDateUtc.AddMinutes(seed));
        if (type == typeof(TimeSpan)) return TimeSpan.FromMinutes(seed);
        if (type == typeof(Guid)) return Guid.NewGuid();
        if (type.IsEnum)
        {
            // Default olmayan dəyər: 0-dan fərqli ilk üzv.
            var values = Enum.GetValues(type).Cast<object>().ToList();
            return values.FirstOrDefault(v => Convert.ToInt64(v) != 0) ?? values[0];
        }

        if (depth > 5) return null;

        if (type.IsArray)
        {
            var element = type.GetElementType()!;
            var array = Array.CreateInstance(element, 1);
            array.SetValue(CreateSample(element, name, depth + 1), 0);
            return array;
        }

        if (type.IsGenericType)
        {
            var args = type.GetGenericArguments();
            var def = type.GetGenericTypeDefinition();
            if (args.Length == 2 && typeof(IEnumerable).IsAssignableFrom(type))
            {
                var dict = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(args))!;
                dict.Add(CreateSample(args[0], name + "Key", depth + 1)!, CreateSample(args[1], name, depth + 1));
                return dict;
            }

            if (args.Length == 1 && typeof(IEnumerable).IsAssignableFrom(type) && def != typeof(Nullable<>))
            {
                var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(args[0]))!;
                list.Add(CreateSample(args[0], name, depth + 1));
                return list;
            }
        }

        return CreateObject(type, depth);
    }

    private static object CreateObject(Type type, int depth)
    {
        var ctor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        var parameters = ctor.GetParameters();
        var instance = parameters.Length == 0
            ? Activator.CreateInstance(type)!
            : ctor.Invoke(parameters.Select(p => CreateSample(p.ParameterType, p.Name!, depth + 1)).ToArray());

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.SetMethod is not { IsPublic: true } || prop.GetIndexParameters().Length > 0) continue;
            if (!IsEmpty(prop.GetValue(instance), prop.PropertyType)) continue;
            prop.SetValue(instance, CreateSample(prop.PropertyType, prop.Name, depth + 1));
        }

        return instance;
    }

    private sealed class StaticJsonHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
    }
}
