namespace Domain
{
    public static class DomainConstraints
    {
        public const int IdMaxLength = 24;
        public const int VersionIdMaxLength = 48;

        // ================================================================
        // Standard Text Length Palette
        // ================================================================
        // Shared text-length constraints to keep the domain consistent.

        // ----------------------------------------------------------------
        // Tiny Lengths (for codes, identifiers, and flags)
        // ----------------------------------------------------------------
        public const int Length10 = 10;     // e.g., postal codes, abbreviations
        public const int Length25 = 25;     // e.g., short codes, status flags
        public const int Length50 = 50;     // e.g., names, tags, GUID strings

        // ----------------------------------------------------------------
        // Short Lengths (for names, titles, and subjects)
        // ----------------------------------------------------------------
        public const int Length100 = 100;   // e.g., titles, subject lines
        public const int Length250 = 250;   // e.g., URLs, file paths, short descriptions

        // ----------------------------------------------------------------
        // Medium Lengths (for summaries and comments)
        // ----------------------------------------------------------------
        public const int Length500 = 500;   // e.g., summaries, paragraphs
        public const int Length1000 = 1000; // e.g., user comments, notes

        // ----------------------------------------------------------------
        // Long Lengths (for detailed descriptions and excerpts)
        // ----------------------------------------------------------------
        public const int Length2000 = 2000; // e.g., excerpts, long descriptions
        public const int Length5000 = 5000; // e.g., detailed descriptions, short articles

        // ----------------------------------------------------------------
        // Very Long Lengths (for full articles and content blocks)
        // ----------------------------------------------------------------
        public const int Length10000 = 10000; // e.g., small documents, article bodies
        public const int Length20000 = 20000; // e.g., large content, serialized blobs

        // ================================================================
        // Entity-specific constraints
        // ================================================================
        
        public static class ChatSessionEntity
        {
            // Title uses Length250 from standard palette
            // LastSummary uses Length5000 from standard palette
        }

        public static class ChatMessageEntity
        {
            // Content uses Length5000 from standard palette
            // ErrorDetails uses Length1000 from standard palette
        }

        public static class ApiServiceEntity
        {
            public const int NameMaxLength = Length50;
            public const int BaseUrlMaxLength = Length250;
            public const int DescriptionMaxLength = Length5000;
        }

        public static class ApiEndpointEntity
        {
            public const int NameMaxLength = Length50;
            public const int DescriptionMaxLength = Length5000;
        }
    }
}


