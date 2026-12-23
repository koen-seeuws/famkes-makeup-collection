using System.Reflection;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;

namespace FamkesMakeupCollection.Presentation.Server.Api;

/// <summary>
/// Describes the requests that hold an item and its pictures the way they are sent (see <see cref="ItemUpload"/>), so
/// they can be tried out. Without this, every property of the item is taken for a form field of its own.
/// </summary>
internal sealed class JsonPartOperationTransformer : IOpenApiOperationTransformer
{
    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var item = context.Description.ActionDescriptor.Parameters.OfType<ControllerParameterDescriptor>()
            .FirstOrDefault(p => p.ParameterInfo.IsDefined(typeof(FromJsonPartAttribute)));
        if (item is null)
            return;

        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["multipart/form-data"] = new()
                {
                    Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> { ItemUpload.ItemPart },
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            [ItemUpload.ItemPart] = await context.GetOrCreateSchemaAsync(item.ParameterType, cancellationToken: cancellationToken),
                            [ItemUpload.PicturesPart] = new OpenApiSchema
                            {
                                Type = JsonSchemaType.Array,
                                Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                            }
                        }
                    },
                    Encoding = new Dictionary<string, OpenApiEncoding>
                    {
                        [ItemUpload.ItemPart] = new() { ContentType = "application/json" }
                    }
                }
            }
        };
    }
}
