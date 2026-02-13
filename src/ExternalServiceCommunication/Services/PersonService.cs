using ExternalServiceCommunication.Constants;
using ExternalServiceCommunication.Interfaces;
using ExternalServiceCommunication.Models;
using ExternalServiceCommunication.Models.Persons;
using ExternalServiceCommunication.Routes;
using ExternalServiceCommunication.Utilities;

namespace ExternalServiceCommunication.Services
{
    public class PersonService(IHttpClientFactory httpClientFactory) : IPersonService
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;

        public async Task<ExternalResponse<GetPersonResponse>> Get(string name)
        {
            try
            {
                using var response = await _httpClientFactory.CreateClient(HttpConstants.ClientName).GetAsync(PersonRoutes.Get(name));
                if (response.IsSuccessStatusCode)
                {
                    return ExternalResponse<GetPersonResponse>.SuccessResponse(await ResultService.ToResult<GetPersonResponse>(response));

                }
                else
                {
                    return ExternalResponse<GetPersonResponse>.ErrorResponse();
                }

            }
            catch (TaskCanceledException)
            {
                return ExternalResponse<GetPersonResponse>.Timeout();
            }
            catch (Exception)
            {
                return ExternalResponse<GetPersonResponse>.ExceptionError();
            }
        }

    }
}
