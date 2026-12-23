using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace FamkesMakeupCollection.Presentation.Server.Api;

/// <summary>
/// Reads a parameter from the JSON in one part of a multipart/form-data request, so files can be sent along in others.
/// It is read the same way as a JSON body.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class FromJsonPartAttribute : ModelBinderAttribute<JsonPartModelBinder>
{
    /// <param name="name">The name of the part.</param>
    public FromJsonPartAttribute(string name)
    {
        Name = name;
        BindingSource = BindingSource.Form;
    }
}

/// <summary>Does the reading for <see cref="FromJsonPartAttribute"/>.</summary>
public sealed class JsonPartModelBinder : IModelBinder
{
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonPartModelBinder(IOptions<JsonOptions> options)
    {
        _jsonOptions = options.Value.JsonSerializerOptions;
    }

    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var name = bindingContext.FieldName;
        try
        {
            var json = await ReadAsync(bindingContext.HttpContext.Request, name, bindingContext.HttpContext.RequestAborted);
            var model = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize(json, bindingContext.ModelType, _jsonOptions);
            if (model is null)
                bindingContext.ModelState.TryAddModelError(name, $"The '{name}' part is missing.");
            else
                bindingContext.Result = ModelBindingResult.Success(model);
        }
        catch (JsonException ex)
        {
            bindingContext.ModelState.TryAddModelError(name, ex.Message);
        }
    }

    private static async Task<string?> ReadAsync(HttpRequest request, string name, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
            return null;

        var form = await request.ReadFormAsync(cancellationToken);
        if (form.Files.GetFile(name) is not { } file)
            return form[name];

        // Browsers can only tell that a part is JSON by sending it as a file, which is what e.g. Swagger UI does.
        using var reader = new StreamReader(file.OpenReadStream());
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
