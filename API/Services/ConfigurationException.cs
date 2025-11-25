namespace API.Services
{
    public class ConfigurationException : Exception
    {
        public string ErrorCode { get; }

        public ConfigurationException(string errorCode, string message) : base(message)
        {
            ErrorCode = errorCode;
        }
    }
}
