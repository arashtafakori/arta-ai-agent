namespace API.MediaClientService
{
    // Shared mapper to parse media references JSON and resolve via IMediaClient
    public static class MediaReferenceMapper
    {
        public static List<MediaClientService.MediaReferenceDto> MapMediaReferencesIndividually(string? json, IMediaClient mediaClient, bool includeDeleted = false)
        {
            var list = new List<MediaClientService.MediaReferenceDto>();
            if (string.IsNullOrWhiteSpace(json)) return list;
            try
            {
                var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var trimmed = json.TrimStart();
                var addedPairs = new HashSet<string>(StringComparer.Ordinal); // key: tagName|mediaId

                void TryAddFromDict(Dictionary<string, string>? d)
                {
                    if (d == null) return;
                    foreach (var kv in d)
                    {
                        var tagName = kv.Key;
                        var mediaId = kv.Value;
                        if (string.IsNullOrWhiteSpace(tagName) || string.IsNullOrWhiteSpace(mediaId)) continue;
                        var unique = tagName + "|" + mediaId;
                        if (!addedPairs.Add(unique)) continue; // avoid duplicates per tag+id
                        var media = mediaClient.GetByIdAsync(mediaId, includeDeleted).GetAwaiter().GetResult();
                        if (media != null)
                        {
                            list.Add(new MediaReferenceDto
                            {
                                TagName = tagName,
                                Media = new MediaDtoLite
                                {
                                    Id = media.Id,
                                    Title = media.Title,
                                    MediaFiles = (media.MediaFiles ?? new List<MediaFileDto>())
                                        .Select(f => new MediaFileDto { TagName = f.TagName, Url = f.Url })
                                        .ToList(),
                                    MediaReferences = (media.MediaReferences ?? new List<MediaReferenceDto>())
                                        .Select(r => new MediaReferenceDto
                                        {
                                            TagName = r.TagName,
                                            Media = new MediaDtoLite
                                            {
                                                Id = r.Media.Id,
                                                Title = r.Media.Title,
                                                MediaFiles = (r.Media.MediaFiles ?? new List<MediaFileDto>())
                                                    .Select(f => new MediaFileDto { TagName = f.TagName, Url = f.Url })
                                                    .ToList()
                                            }
                                        })
                                        .ToList()
                                }
                            });
                        }
                    }
                }

                if (trimmed.StartsWith("["))
                {
                    var arr = System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json, options);
                    if (arr != null)
                    {
                        foreach (var d in arr) TryAddFromDict(d);
                    }
                }
                else
                {
                    var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json, options);
                    TryAddFromDict(dict);
                }
            }
            catch { }
            return list;
        }

        public static List<MediaClientService.MediaReferenceDto> MapMediaReferencesInBatches(IEnumerable<string?> mediaReferencesJsonList, IMediaClient mediaClient, bool includeDeleted = false)
        {
            var results = new List<MediaClientService.MediaReferenceDto>();
            if (mediaReferencesJsonList == null) return results;

            var allIds = new HashSet<string>(StringComparer.Ordinal);
            var tagById = new Dictionary<string, string>(StringComparer.Ordinal);

            var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            foreach (var json in mediaReferencesJsonList)
            {
                if (string.IsNullOrWhiteSpace(json)) continue;
                try
                {
                    var trimmed = json.TrimStart();
                    void CollectFromDict(Dictionary<string, string>? d)
                    {
                        if (d == null) return;
                        foreach (var kv in d)
                        {
                            var tagName = kv.Key;
                            var mediaId = kv.Value;
                            if (string.IsNullOrWhiteSpace(tagName) || string.IsNullOrWhiteSpace(mediaId)) continue;
                            if (allIds.Add(mediaId))
                            {
                                tagById[mediaId] = tagName;
                            }
                            else if (!tagById.ContainsKey(mediaId))
                            {
                                tagById[mediaId] = tagName;
                            }
                        }
                    }

                    if (trimmed.StartsWith("["))
                    {
                        var arr = System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json, options);
                        if (arr != null)
                        {
                            foreach (var d in arr) CollectFromDict(d);
                        }
                    }
                    else
                    {
                        var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json, options);
                        CollectFromDict(dict);
                    }
                }
                catch { }
            }

            if (allIds.Count == 0) return results;

            var resolved = mediaClient.GetByListOfIdsAsync(allIds.ToList(), includeDeleted).GetAwaiter().GetResult();
            foreach (var m in resolved)
            {
                if (m?.Id == null) continue;
                var tag = tagById.TryGetValue(m.Id, out var t) ? t : MediaReferenceTypes.ImageCover;
                results.Add(new MediaReferenceDto
                {
                    TagName = tag,
                    Media = new MediaDtoLite
                    {
                        Id = m.Id,
                        Title = m.Title,
                        MediaFiles = (m.MediaFiles ?? new List<MediaFileDto>())
                            .Select(f => new MediaFileDto { TagName = f.TagName, Url = f.Url })
                            .ToList(),
                        MediaReferences = (m.MediaReferences ?? new List<MediaReferenceDto>())
                            .Select(r => new MediaReferenceDto
                            {
                                TagName = r.TagName,
                                Media = new MediaDtoLite
                                {
                                    Id = r.Media.Id,
                                    Title = r.Media.Title,
                                    MediaFiles = (r.Media.MediaFiles ?? new List<MediaFileDto>())
                                        .Select(f => new MediaFileDto { TagName = f.TagName, Url = f.Url })
                                        .ToList()
                                }
                            })
                            .ToList()
                    }
                });
            }

            return results;
        }

        public static List<string> ExtractMediaIdsFromJson(string? json)
        {
            var ids = new List<string>();
            if (string.IsNullOrWhiteSpace(json)) return ids;
            try
            {
                var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var trimmed = json.TrimStart();
                void TryAddFromDict(Dictionary<string, string>? d)
                {
                    if (d == null) return;
                    foreach (var kv in d)
                    {
                        var mediaId = kv.Value;
                        if (string.IsNullOrWhiteSpace(mediaId)) continue;
                        ids.Add(mediaId);
                    }
                }

                if (trimmed.StartsWith("["))
                {
                    var arr = System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json, options);
                    if (arr != null)
                    {
                        foreach (var d in arr) TryAddFromDict(d);
                    }
                }
                else
                {
                    var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json, options);
                    TryAddFromDict(dict);
                }
            }
            catch { }
            return ids;
        }
    }
}
