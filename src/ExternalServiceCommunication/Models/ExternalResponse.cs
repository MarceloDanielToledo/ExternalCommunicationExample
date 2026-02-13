namespace ExternalServiceCommunication.Models
{
    public class ExternalResponse<T> where T : class
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T? Data { get; set; }

        public ExternalResponse() { }
        public ExternalResponse(bool success, T data)
        {
            Success = success;
            Message = "Success response.";
            Data = data;
        }
        public ExternalResponse(bool success, string message)
        {
            Success = success;
            Message = message;
        }
        public static ExternalResponse<T> SuccessResponse(T data)
        {
            return new ExternalResponse<T>(true, data);
        }

        public static ExternalResponse<T> ErrorResponse()
        {
            return new ExternalResponse<T>(false, "Bad Response.");
        }
        public static ExternalResponse<T> ExceptionError()
        {
            return new ExternalResponse<T>(false, "An exception has ocurred.");
        }
        public static ExternalResponse<T> Timeout()
        {
            return new ExternalResponse<T>(false, "Connection timeout");
        }
    }
}
