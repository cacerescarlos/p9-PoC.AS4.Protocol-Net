using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Storage
{
    /// <summary>
    /// Implementaci�n Mock del repositorio AS4 usando almacenamiento en memoria
    /// 
    /// NOTA: Esta es una implementaci�n MOCK para desarrollo y testing.
    /// Para producci�n, reemplazar con implementaci�n real usando:
    /// - Base de datos (SQL Server, PostgreSQL)
    /// - Document DB (MongoDB, CosmosDB)
    /// - File system con �ndices
    /// 
    /// CARACTER�STICAS DEL MOCK:
    /// - Thread-safe usando ConcurrentDictionary
    /// - Retenci�n de �ltimos 10,000 mensajes
    /// - B�squedas en memoria con LINQ
    /// - Estad�sticas b�sicas
    /// </summary>
    public class AS4MessageRepository : IAS4MessageRepository
    {
        private readonly ILogger<AS4MessageRepository> _logger;
        private readonly AS4Settings _settings;
        
        // Almacenamiento en memoria (thread-safe)
        private readonly ConcurrentDictionary<string, AS4StoredMessage> _messages;
        private readonly ConcurrentDictionary<string, AS4Receipt> _receipts;
        private readonly int _maxMessages = 10000; // L�mite para evitar memory leaks

        public AS4MessageRepository(
            ILogger<AS4MessageRepository> logger,
            IOptions<AS4Settings> settings)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
            
            _messages = new ConcurrentDictionary<string, AS4StoredMessage>();
            _receipts = new ConcurrentDictionary<string, AS4Receipt>();
            
            _logger.LogInformation("AS4MessageRepository initialized (IN-MEMORY MOCK)");
        }

        public Task<string> SaveMessageAsync(
            AS4Message message,
            MessageStatus status = MessageStatus.Draft,
            CancellationToken cancellationToken = default)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            try
            {
                // Limpiar mensajes antiguos si se alcanza el l�mite
                if (_messages.Count >= _maxMessages)
                {
                    CleanupOldestMessages();
                }

                var storedMessage = new AS4StoredMessage
                {
                    MessageId = message.MessageId,
                    Message = message,
                    Status = status,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    RetryCount = 0
                };

                if (_messages.TryAdd(message.MessageId, storedMessage))
                {
                    _logger.LogInformation(
                        "Message saved - MessageId: {MessageId}, Status: {Status}, Type: {Type}",
                        message.MessageId, status, message.MessageType);
                    
                    return Task.FromResult(message.MessageId);
                }

                _logger.LogWarning("Message already exists - MessageId: {MessageId}", message.MessageId);
                return Task.FromResult(message.MessageId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving message - MessageId: {MessageId}", message.MessageId);
                throw;
            }
        }

        public Task<AS4StoredMessage?> GetMessageAsync(
            string messageId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(messageId))
                throw new ArgumentException("MessageId cannot be null or empty", nameof(messageId));

            _messages.TryGetValue(messageId, out var message);
            
            if (message != null)
            {
                _logger.LogDebug("Message retrieved - MessageId: {MessageId}, Status: {Status}",
                    messageId, message.Status);
            }
            else
            {
                _logger.LogDebug("Message not found - MessageId: {MessageId}", messageId);
            }

            return Task.FromResult(message);
        }

        public Task<bool> UpdateMessageStatusAsync(
            string messageId,
            MessageStatus status,
            string? errorMessage = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(messageId))
                throw new ArgumentException("MessageId cannot be null or empty", nameof(messageId));

            try
            {
                if (_messages.TryGetValue(messageId, out var storedMessage))
                {
                    var oldStatus = storedMessage.Status;
                    storedMessage.Status = status;
                    storedMessage.UpdatedAt = DateTime.UtcNow;
                    storedMessage.ErrorMessage = errorMessage;

                    if (status == MessageStatus.Sent)
                        storedMessage.SentAt = DateTime.UtcNow;
                    
                    if (status == MessageStatus.Acknowledged)
                        storedMessage.AcknowledgedAt = DateTime.UtcNow;

                    if (status == MessageStatus.Failed || status == MessageStatus.Retrying)
                        storedMessage.RetryCount++;

                    _logger.LogInformation(
                        "Message status updated - MessageId: {MessageId}, {OldStatus} ? {NewStatus}",
                        messageId, oldStatus, status);

                    return Task.FromResult(true);
                }

                _logger.LogWarning("Cannot update status, message not found - MessageId: {MessageId}", messageId);
                return Task.FromResult(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating message status - MessageId: {MessageId}", messageId);
                throw;
            }
        }

        public Task<string> SaveReceiptAsync(
            AS4Receipt receipt,
            CancellationToken cancellationToken = default)
        {
            if (receipt == null)
                throw new ArgumentNullException(nameof(receipt));

            try
            {
                if (_receipts.TryAdd(receipt.RefToMessageId, receipt))
                {
                    // Actualizar el mensaje original con el receipt
                    if (_messages.TryGetValue(receipt.RefToMessageId, out var message))
                    {
                        message.ReceiptMessageId = receipt.MessageId;
                        message.Status = MessageStatus.Acknowledged;
                        message.AcknowledgedAt = DateTime.UtcNow;
                    }

                    _logger.LogInformation(
                        "Receipt saved - MessageId: {ReceiptId}, RefToMessageId: {RefToMessageId}",
                        receipt.MessageId, receipt.RefToMessageId);

                    return Task.FromResult(receipt.MessageId);
                }

                _logger.LogWarning("Receipt already exists - RefToMessageId: {RefToMessageId}",
                    receipt.RefToMessageId);
                return Task.FromResult(receipt.MessageId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving receipt - RefToMessageId: {RefToMessageId}",
                    receipt.RefToMessageId);
                throw;
            }
        }

        public Task<AS4Receipt?> GetReceiptAsync(
            string refToMessageId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(refToMessageId))
                throw new ArgumentException("RefToMessageId cannot be null or empty", nameof(refToMessageId));

            _receipts.TryGetValue(refToMessageId, out var receipt);
            return Task.FromResult(receipt);
        }

        public Task<List<AS4MessageInfo>> SearchMessagesAsync(
            MessageSearchCriteria criteria,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var query = _messages.Values.AsEnumerable();

                // Aplicar filtros
                if (!string.IsNullOrWhiteSpace(criteria.PartyId))
                {
                    query = query.Where(m =>
                        m.Message.From?.PartyId == criteria.PartyId ||
                        m.Message.To?.PartyId == criteria.PartyId);
                }

                if (criteria.FromDate.HasValue)
                    query = query.Where(m => m.CreatedAt >= criteria.FromDate.Value);

                if (criteria.ToDate.HasValue)
                    query = query.Where(m => m.CreatedAt <= criteria.ToDate.Value);

                if (criteria.Status.HasValue)
                    query = query.Where(m => m.Status == criteria.Status.Value);

                if (criteria.MessageType.HasValue)
                    query = query.Where(m => m.Message.MessageType == criteria.MessageType.Value);

                if (!string.IsNullOrWhiteSpace(criteria.Service))
                    query = query.Where(m => m.Message.CollaborationInfo?.Service == criteria.Service);

                // Ordenar por fecha descendente
                query = query.OrderByDescending(m => m.CreatedAt);

                // Paginaci�n
                if (criteria.Skip > 0)
                    query = query.Skip(criteria.Skip.GetValueOrDefault());

                var results = query
                    .Take(criteria.MaxResults.GetValueOrDefault())
                    .Select(m => new AS4MessageInfo
                    {
                        MessageId = m.MessageId,
                        RefToMessageId = m.Message.RefToMessageId,
                        MessageType = m.Message.MessageType,
                        Status = m.Status,
                        Timestamp = m.CreatedAt,
                        FromPartyId = m.Message.From?.PartyId,
                        ToPartyId = m.Message.To?.PartyId,
                        Service = m.Message.CollaborationInfo?.Service,
                        Action = m.Message.CollaborationInfo?.Action,
                        ErrorMessage = m.ErrorMessage,
                        PayloadCount = m.Message.Payloads?.Count ?? 0,
                        TotalSizeBytes = m.Message.RawContent?.Length ?? 0
                    })
                    .ToList();

                _logger.LogDebug("Search completed - Found {Count} messages", results.Count);
                return Task.FromResult(results);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching messages");
                throw;
            }
        }

        public Task<bool> MessageExistsAsync(
            string messageId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(messageId))
                throw new ArgumentException("MessageId cannot be null or empty", nameof(messageId));

            return Task.FromResult(_messages.ContainsKey(messageId));
        }

        public Task<AS4MessageStats> GetStatsAsync(
            DateTime fromDate,
            DateTime toDate,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var messages = _messages.Values
                    .Where(m => m.CreatedAt >= fromDate && m.CreatedAt <= toDate)
                    .ToList();

                var stats = new AS4MessageStats
                {
                    TotalMessages = messages.Count,
                    SuccessfulMessages = messages.Count(m =>
                        m.Status == MessageStatus.Acknowledged ||
                        m.Status == MessageStatus.Processed),
                    FailedMessages = messages.Count(m => m.Status == MessageStatus.Failed),
                    PendingMessages = messages.Count(m =>
                        m.Status == MessageStatus.Draft ||
                        m.Status == MessageStatus.Sending ||
                        m.Status == MessageStatus.Retrying),
                    MessagesByType = messages
                        .GroupBy(m => m.Message.MessageType)
                        .ToDictionary(g => g.Key, g => g.Count()),
                    MessagesByStatus = messages
                        .GroupBy(m => m.Status)
                        .ToDictionary(g => g.Key, g => g.Count()),
                    PeriodStart = fromDate,
                    PeriodEnd = toDate
                };

                // Calcular tiempo promedio de procesamiento (de Received a Processed)
                var processedMessages = messages
                    .Where(m => m.Status == MessageStatus.Processed && ((DateTime?)m.UpdatedAt).HasValue)
                    .ToList();

                if (processedMessages.Any())
                {
                    stats.AverageProcessingTimeMs = processedMessages
                        .Average(m => (m.UpdatedAt - m.CreatedAt).TotalMilliseconds);
                }

                _logger.LogInformation(
                    "Stats calculated - Period: {From} to {To}, Total: {Total}, Success: {Success}, Failed: {Failed}",
                    fromDate, toDate, stats.TotalMessages, stats.SuccessfulMessages, stats.FailedMessages);

                return Task.FromResult(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating stats");
                throw;
            }
        }

        public Task<int> CleanupOldMessagesAsync(
            TimeSpan retentionPeriod,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var cutoffDate = DateTime.UtcNow - retentionPeriod;
                var oldMessages = _messages.Where(kvp => kvp.Value.CreatedAt < cutoffDate).ToList();

                int removed = 0;
                foreach (var kvp in oldMessages)
                {
                    if (_messages.TryRemove(kvp.Key, out _))
                    {
                        removed++;
                        // Tambi�n remover el receipt asociado si existe
                        _receipts.TryRemove(kvp.Key, out _);
                    }
                }

                if (removed > 0)
                {
                    _logger.LogInformation(
                        "Cleanup completed - Removed {Count} messages older than {Cutoff}",
                        removed, cutoffDate);
                }

                return Task.FromResult(removed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during cleanup");
                throw;
            }
        }

        /// <summary>
        /// Limpia los mensajes m�s antiguos cuando se alcanza el l�mite
        /// </summary>
        private void CleanupOldestMessages()
        {
            try
            {
                var toRemove = _messages.Values
                    .OrderBy(m => m.CreatedAt)
                    .Take(_messages.Count - (_maxMessages - 1000)) // Remover para dejar espacio
                    .Select(m => m.MessageId)
                    .ToList();

                foreach (var messageId in toRemove)
                {
                    _messages.TryRemove(messageId, out _);
                    _receipts.TryRemove(messageId, out _);
                }

                _logger.LogWarning(
                    "Memory limit reached - Removed {Count} oldest messages", toRemove.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up oldest messages");
            }
        }
    }
}
