using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BaseCore.APIService.Controllers.Admin;

namespace BaseCore.APIService.Middleware
{
    public class PublicImageUrlMiddleware
    {
        private readonly RequestDelegate _next;

        public PublicImageUrlMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var originalBody = context.Response.Body;
            await using var buffer = new MemoryStream();
            context.Response.Body = buffer;

            await _next(context);

            context.Response.Body = originalBody;
            buffer.Position = 0;

            if (!ShouldRewrite(context.Response))
            {
                await buffer.CopyToAsync(originalBody);
                return;
            }

            using var reader = new StreamReader(buffer, Encoding.UTF8);
            var json = await reader.ReadToEndAsync();
            if (string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            JsonNode? root;
            try
            {
                root = JsonNode.Parse(json);
            }
            catch (JsonException)
            {
                await WriteStringAsync(originalBody, json);
                return;
            }

            RewriteNode(context.Request, root);
            var output = root?.ToJsonString(new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? json;
            context.Response.ContentLength = Encoding.UTF8.GetByteCount(output);
            await WriteStringAsync(originalBody, output);
        }

        private static bool ShouldRewrite(HttpResponse response)
        {
            return response.StatusCode >= 200 &&
                   response.StatusCode < 300 &&
                   response.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true;
        }

        private static void RewriteNode(HttpRequest request, JsonNode? node)
        {
            switch (node)
            {
                case JsonObject jsonObject:
                    RewriteObject(request, jsonObject);
                    break;
                case JsonArray jsonArray:
                    foreach (var item in jsonArray)
                    {
                        RewriteNode(request, item);
                    }

                    break;
            }
        }

        private static void RewriteObject(HttpRequest request, JsonObject jsonObject)
        {
            foreach (var property in jsonObject.ToList())
            {
                if (property.Key.Equals("imageUrl", StringComparison.OrdinalIgnoreCase) &&
                    property.Value is JsonValue jsonValue &&
                    jsonValue.TryGetValue<string>(out var imageUrl))
                {
                    jsonObject[property.Key] = ImageStorageHelper.ToPublicUrl(request, imageUrl);
                    continue;
                }

                RewriteNode(request, property.Value);
            }
        }

        private static Task WriteStringAsync(Stream stream, string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            return stream.WriteAsync(bytes, 0, bytes.Length);
        }
    }
}
