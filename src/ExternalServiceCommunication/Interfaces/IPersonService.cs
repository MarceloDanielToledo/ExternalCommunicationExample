using ExternalServiceCommunication.Models;
using ExternalServiceCommunication.Models.Persons;

namespace ExternalServiceCommunication.Interfaces
{
    public interface IPersonService
    {
        Task<ExternalResponse<GetPersonResponse>> Get(string name);
    }
}
