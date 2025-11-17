using Microsoft.Extensions.Logging;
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
    /// Implementación Mock del gestor de estados AS4 usando almacenamiento en memoria
    /// 
    /// NOTA: Esta es una implementación MOCK para desarrollo y testing.
    /// 
    /// TRANSICIONES VÁLIDAS SEGÚN AS4 Profile:
    /// - Draft → Sending → Sent → Acknowledged (flujo exitoso)
    /// - Draft → Sending → Failed (error de envío)
    /// - Failed → Retrying → Sending (retry)
    /// - Received → Processed (mensajes entrantes)
    /// </summary>
    public class AS4StateManager : IAS4StateManager
    {
        private readonly ILogger<AS4StateManager> _logger;
        private readonly IAS4MessageRepository _repository;
        
        // Historial de transiciones en memoria
        private readonly ConcurrentDictionary<string, List<AS4StateTransition>> _stateHistory;
        
        // Matriz de transiciones válidas
        private static readonly Dictionary<MessageStatus, HashSet<MessageStatus>> ValidTransitions = new()
        {
            {
                MessageStatus.Draft,
                new HashSet<MessageStatus> { MessageStatus.Sending, MessageStatus.Failed }
            },
            {
                MessageStatus.Sending,
                new HashSet<MessageStatus> { MessageStatus.Sent, MessageStatus.Failed, MessageStatus.Retrying }
            },
            {
                MessageStatus.Sent,
                new HashSet<MessageStatus> { MessageStatus.Acknowledged, MessageStatus.Failed }
            },
            {
                MessageStatus.Failed,
                new HashSet<MessageStatus> { MessageStatus.Retrying, MessageStatus.Draft }
            },
            {
                MessageStatus.Retrying,
                new HashSet<MessageStatus> { MessageStatus.Sending, MessageStatus.Failed }
            },
            {
                MessageStatus.Received,
                new HashSet<MessageStatus> { MessageStatus.Processed, MessageStatus.Failed }
            },
            {
                MessageStatus.Acknowledged,
                new HashSet<MessageStatus>() // Estado final
            },
            {
                MessageStatus.Processed,
                new HashSet<MessageStatus>() // Estado final
            }
        };

        public AS4StateManager(
            ILogger<AS4StateManager> logger,
            IAS4MessageRepository repository)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            
            _stateHistory = new ConcurrentDictionary<string, List<AS4StateTransition>>();
            
            _logger.LogInformation("AS4StateManager initialized (IN-MEMORY MOCK)");
        }

        public bool IsValidTransition(MessageStatus fromStatus, MessageStatus toStatus)
        {
            if (!ValidTransitions.TryGetValue(fromStatus, out var allowedTransitions))
            {
                _logger.LogWarning("Unknown status in transition matrix: {FromStatus}", fromStatus);
                return false;
            }

            var isValid = allowedTransitions.Contains(toStatus);

            if (!isValid)
            {
                _logger.LogDebug(
                    "Invalid transition attempt: {FromStatus} → {ToStatus}",
                    fromStatus, toStatus);
            }

            return isValid;
        }

        public async Task<AS4StateTransitionResult> TransitionAsync(
            string messageId,
            MessageStatus toStatus,
            string? reason = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(messageId))
                throw new ArgumentException("MessageId cannot be null or empty", nameof(messageId));

            try
            {
                // Obtener estado actual del mensaje
                var currentStatus = await GetCurrentStatusAsync(messageId, cancellationToken);
                
                if (!currentStatus.HasValue)
                {
                    _logger.LogWarning("Cannot transition, message not found - MessageId: {MessageId}", messageId);
                    return AS4StateTransitionResult.Failure(
                        messageId,
                        MessageStatus.Draft,
                        toStatus,
                        "Message not found in repository");
                }

                var fromStatus = currentStatus.Value;

                // Validar transición
                if (!IsValidTransition(fromStatus, toStatus))
                {
                    var errorMsg = $"Invalid state transition: {fromStatus} → {toStatus}";
                    _logger.LogWarning("{ErrorMsg} - MessageId: {MessageId}", errorMsg, messageId);
                    
                    return AS4StateTransitionResult.Failure(
                        messageId,
                        fromStatus,
                        toStatus,
                        errorMsg);
                }

                // Realizar la transición en el repository
                var updated = await _repository.UpdateMessageStatusAsync(
                    messageId,
                    toStatus,
                    reason,
                    cancellationToken);

                if (!updated)
                {
                    return AS4StateTransitionResult.Failure(
                        messageId,
                        fromStatus,
                        toStatus,
                        "Failed to update status in repository");
                }

                // Registrar transición en el historial
                var transition = new AS4StateTransition
                {
                    MessageId = messageId,
                    FromStatus = fromStatus,
                    ToStatus = toStatus,
                    Timestamp = DateTime.UtcNow,
                    Reason = reason
                };

                _stateHistory.AddOrUpdate(
                    messageId,
                    new List<AS4StateTransition> { transition },
                    (key, existing) =>
                    {
                        existing.Add(transition);
                        return existing;
                    });

                _logger.LogInformation(
                    "State transition completed - MessageId: {MessageId}, {FromStatus} → {ToStatus}, Reason: {Reason}",
                    messageId, fromStatus, toStatus, reason ?? "N/A");

                return new AS4StateTransitionResult { Success = true, OldStatus = fromStatus, NewStatus = toStatus };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during state transition - MessageId: {MessageId}", messageId);
                throw;
            }
        }

        public async Task<MessageStatus?> GetCurrentStatusAsync(
            string messageId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(messageId))
                throw new ArgumentException("MessageId cannot be null or empty", nameof(messageId));

            var message = await _repository.GetMessageAsync(messageId, cancellationToken);
            return message?.Status;
        }

        public Task<List<AS4StateTransition>> GetStateHistoryAsync(
            string messageId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(messageId))
                throw new ArgumentException("MessageId cannot be null or empty", nameof(messageId));

            if (_stateHistory.TryGetValue(messageId, out var history))
            {
                // Retornar copia ordenada por tiempo
                var orderedHistory = history.OrderBy(h => h.Timestamp).ToList();
                _logger.LogDebug(
                    "Retrieved state history - MessageId: {MessageId}, Transitions: {Count}",
                    messageId, orderedHistory.Count);
                return Task.FromResult(orderedHistory);
            }

            _logger.LogDebug("No state history found - MessageId: {MessageId}", messageId);
            return Task.FromResult(new List<AS4StateTransition>());
        }

        public async Task<bool> ShouldRetryAsync(
            string messageId,
            int maxRetries = 3,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(messageId))
                throw new ArgumentException("MessageId cannot be null or empty", nameof(messageId));

            try
            {
                var message = await _repository.GetMessageAsync(messageId, cancellationToken);
                
                if (message == null)
                {
                    _logger.LogWarning("Cannot determine retry, message not found - MessageId: {MessageId}", messageId);
                    return false;
                }

                // Solo hacer retry si está en Failed o Retrying y no ha superado el límite
                var shouldRetry = (message.Status == MessageStatus.Failed || 
                                  message.Status == MessageStatus.Retrying) &&
                                 message.RetryCount < maxRetries;

                if (shouldRetry)
                {
                    _logger.LogInformation(
                        "Message eligible for retry - MessageId: {MessageId}, RetryCount: {RetryCount}/{MaxRetries}",
                        messageId, message.RetryCount, maxRetries);
                }
                else
                {
                    _logger.LogDebug(
                        "Message not eligible for retry - MessageId: {MessageId}, Status: {Status}, RetryCount: {RetryCount}",
                        messageId, message.Status, message.RetryCount);
                }

                return shouldRetry;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking retry eligibility - MessageId: {MessageId}", messageId);
                return false;
            }
        }

        public async Task<List<string>> GetMessageIdsByStatusAsync(
            MessageStatus status,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var criteria = new MessageSearchCriteria
                {
                    Status = status,
                    MaxResults = 1000 // Límite razonable
                };

                var messages = await _repository.SearchMessagesAsync(criteria, cancellationToken);
                var messageIds = messages.Select(m => m.MessageId).ToList();

                _logger.LogDebug(
                    "Retrieved messages by status - Status: {Status}, Count: {Count}",
                    status, messageIds.Count);

                return messageIds;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving messages by status - Status: {Status}", status);
                throw;
            }
        }
    }
}
