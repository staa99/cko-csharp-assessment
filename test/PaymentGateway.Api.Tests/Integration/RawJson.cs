using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PaymentGateway.Api.Tests.Integration;

internal static class RawJson
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public static StringContent Content(string json)
    {
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    public static async Task AssertBodyAsync(HttpResponseMessage response, string expected)
    {
        JsonNode? expectedNode = JsonNode.Parse(expected);
        JsonNode? actualNode = JsonNode.Parse(await response.Content.ReadAsStringAsync());
        if (!JsonNode.DeepEquals(expectedNode, actualNode))
        {
            Assert.Fail($"Expected body:\n{expectedNode?.ToJsonString(Indented)}\nActual body:\n{actualNode?.ToJsonString(Indented)}");
        }
    }
}