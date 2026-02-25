using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Domain;
using ChatEntity = Domain.Chat;

namespace Application.Chat
{
    public class ChatService
    {
        private readonly IChatRepository _chatRepository;
        private readonly IChatOptionRepository _chatOptionRepository;
        private readonly IConversationProfileRepository _conversationProfileRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly ChatOptionService _chatOptionService;
        private readonly ConversationProfileService _conversationProfileService;

        public ChatService(
            IChatRepository chatRepository,
            IChatOptionRepository chatOptionRepository,
            IConversationProfileRepository conversationProfileRepository,
            ICurrentUserService currentUserService,
            ChatOptionService chatOptionService,
            ConversationProfileService conversationProfileService)
        {
            _chatRepository = chatRepository;
            _chatOptionRepository = chatOptionRepository;
            _conversationProfileRepository = conversationProfileRepository;
            _currentUserService = currentUserService;
            _chatOptionService = chatOptionService;
            _conversationProfileService = conversationProfileService;
        }

        public async Task<ChatEntity> GetOrCreateChatAsync(string? chatMode, string? providerId)
        {
            var userId = _currentUserService.UserId;
            ChatEntity? chat = null;

            if (chatMode == "general")
            {
                chat = await _chatRepository.GetGeneralChatByUserIdAsync(userId);
            }
            else if (chatMode == "specific" && !string.IsNullOrEmpty(providerId))
            {
                chat = await _chatRepository.GetSpecificChatByUserIdAndProviderIdAsync(userId, providerId);
            }

            if (chat == null)
            {
                chat = ChatEntity.Create(userId, chatMode: chatMode, providerId: providerId);
                await _chatRepository.AddAsync(chat);
            }

            return chat;
        }

        public async Task<ChatEntity?> GetByIdAsync(string id)
        {
            return await _chatRepository.GetByIdAsync(id);
        }

        public async Task UpdateChatAsync(string id, string? chatOptionId, string? conversationProfileId, string? providerId, string? modelId)
        {
            var chat = await _chatRepository.GetByIdAsync(id);
            if (chat == null) throw new Exception("Chat not found");

            var cachedPreferences = await BuildCachedPreferencesAsync(chatOptionId, conversationProfileId);
            chat.Update(chatOptionId, conversationProfileId, providerId, modelId, cachedPreferences);
            await _chatRepository.UpdateAsync(chat);
        }

        public async Task<string> BuildCachedPreferencesAsync(string? chatOptionId, string? conversationProfileId)
        {
            var prefs = new CachedPreferencesDto();

            if (!string.IsNullOrEmpty(chatOptionId))
            {
                var option = await _chatOptionRepository.GetByIdAsync(chatOptionId);
                if (option != null)
                {
                    prefs.ChatOption = new ChatOptionPreferenceDto
                    {
                        Name = option.Name,
                        PreviewContent = _chatOptionService.GetPreviewData(option),
                        PayloadJson = option.PayloadJson
                    };
                }
            }

            if (!string.IsNullOrEmpty(conversationProfileId))
            {
                var profile = await _conversationProfileRepository.GetByIdAsync(conversationProfileId);
                if (profile != null)
                {
                    prefs.ConversationProfile = new ConversationProfilePreferenceDto
                    {
                        Name = profile.Name,
                        PreviewContent = _conversationProfileService.GetPreviewData(profile)
                    };
                }
            }

            return JsonSerializer.Serialize(prefs);
        }

        public async Task UpdateAllRelatedChatsCachedPreferencesAsync(string? chatOptionId, string? conversationProfileId)
        {
            IEnumerable<ChatEntity> chats = new List<ChatEntity>();
            if (!string.IsNullOrEmpty(chatOptionId))
            {
                chats = await _chatRepository.GetByChatOptionIdAsync(chatOptionId);
            }
            else if (!string.IsNullOrEmpty(conversationProfileId))
            {
                chats = await _chatRepository.GetByConversationProfileIdAsync(conversationProfileId);
            }

            foreach (var chat in chats)
            {
                var cachedPreferences = await BuildCachedPreferencesAsync(chat.ChatOptionId, chat.ConversationProfileId);
                chat.UpdateCachedPreferences(cachedPreferences);
                await _chatRepository.UpdateAsync(chat);
            }
        }
    }

    public class CachedPreferencesDto
    {
        public ChatOptionPreferenceDto? ChatOption { get; set; }
        public ConversationProfilePreferenceDto? ConversationProfile { get; set; }
    }

    public class ChatOptionPreferenceDto
    {
        public string? Name { get; set; }
        public string? PreviewContent { get; set; }
        public string? PayloadJson { get; set; }
    }

    public class ConversationProfilePreferenceDto
    {
        public string? Name { get; set; }
        public string? PreviewContent { get; set; }
    }
}

