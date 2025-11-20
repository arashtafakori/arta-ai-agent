namespace Domain
{
    public static class DomainConstraints
    {
        public const int IdMaxLength = 24;
        public const int VersionIdMaxLength = 48;

        public static class AiAgentEntity
        {
            public const int NameMaxLength = 100;
            public const int ApiKeyMaxLength = 256;
        }
    }
}


