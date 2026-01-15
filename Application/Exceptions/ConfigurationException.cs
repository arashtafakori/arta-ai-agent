using System;

namespace Application.Exceptions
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


