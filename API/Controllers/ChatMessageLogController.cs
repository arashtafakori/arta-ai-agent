using Microsoft.AspNetCore.Mvc;
using Application.ChatMessageLogs;
using Domain;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;

namespace API.Controllers
{
    [ApiController]
    [Route("api/Chat/logs")]
    [Authorize]
    public class ChatMessageLogController : ControllerBase
    {
        private readonly ChatMessageLogService _service;

        public ChatMessageLogController(ChatMessageLogService service)
        {
            _service = service;
        }

        [HttpGet("session/{sessionId}")]
        public ActionResult<IEnumerable<ChatMessageLog>> GetBySessionId(string sessionId)
        {
            var logs = _service.GetByChatSessionId(sessionId);
            return Ok(logs);
        }

        [HttpGet("{id}")]
        public ActionResult<ChatMessageLog> GetById(string id)
        {
            var log = _service.GetById(id);
            if (log == null) return NotFound();
            return Ok(log);
        }

        [HttpGet("message/{messageId}")]
        public ActionResult<IEnumerable<ChatMessageLog>> GetByMessageId(string messageId)
        {
            var logs = _service.GetByMessageId(messageId);
            return Ok(logs);
        }
    }
}

