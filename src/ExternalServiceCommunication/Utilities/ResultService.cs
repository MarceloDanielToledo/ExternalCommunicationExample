using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExternalServiceCommunication.Utilities
{
    public static class ResultService
    {
        public static async Task<T> ToResult<T>(HttpResponseMessage response)
        {
            var responseAsString = await response.Content.ReadAsStringAsync();
            var responseObject = JsonSerializer.Deserialize<T>(responseAsString, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReferenceHandler = ReferenceHandler.Preserve
            });
            return responseObject ?? throw new NullReferenceException();
        }
    }
}
