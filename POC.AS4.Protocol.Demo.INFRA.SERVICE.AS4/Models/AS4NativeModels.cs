using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Models
{
    public class AS4Message
    {
        public string MessageId { get; set; } = string.Empty;
        public string RefToMessageId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public AS4MessageType MessageType { get; set; }

        public AS4PartyInfo? From { get; set; }
        public AS4PartyInfo? To { get; set; }
        public AS4CollaborationInfo? CollaborationInfo { get; set; }

        public List<AS4PayloadInfo> Payloads { get; set; } = new();
        public Dictionary<string, string> Properties { get; set; } = new();

        public byte[] RawContent { get; set; } = Array.Empty<byte>();
        public string? ContentType { get; set; }

        public AS4SecurityInfo? SecurityInfo { get; set; }
    }

    public class AS4PartyInfo
    {
        public string PartyId { get; set; } = string.Empty;
        public string PartyIdType { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class AS4CollaborationInfo
    {
        public string Service { get; set; } = string.Empty;
        public string ServiceType { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string ConversationId { get; set; } = string.Empty;
    }

    public class AS4PayloadInfo
    {
        public string PartId { get; set; } = string.Empty;
        public string ContentId { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public Dictionary<string, string> Properties { get; set; } = new();
    }

    public class AS4SecurityInfo
    {
        public bool IsSigned { get; set; }
        public bool IsEncrypted { get; set; }
        public string? SignatureAlgorithm { get; set; }
        public string? EncryptionAlgorithm { get; set; }
        public DateTime? TimestampCreated { get; set; }
        public DateTime? TimestampExpires { get; set; }
        public string? CertificateThumbprint { get; set; }
    }

    public enum AS4MessageType
    {
        UserMessage,
        Receipt,
        Error,
        PullRequest
    }

    public class AS4ProcessingResult
    {
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public AS4Message? ProcessedMessage { get; set; }
        public AS4Receipt? GeneratedReceipt { get; set; }
        public List<string> ValidationErrors { get; set; } = new();
    }

    public class AS4Receipt
    {
        public string MessageId { get; set; } = string.Empty;
        public string RefToMessageId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public byte[] ReceiptContent { get; set; } = Array.Empty<byte>();
        public bool IsNonRepudiation { get; set; }
    }

    public enum SignatureAlgorithm
    {
        RsaSha256,
        RsaSha384,
        RsaSha512,
        EcdsaSha256,
        EcdsaSha384,
        EcdsaSha512
    }

    public enum EncryptionAlgorithm
    {
        Aes128Gcm,
        Aes256Gcm,
        Aes128Cbc,
        Aes256Cbc,
        TripleDes
    }

    public enum KeyWrapAlgorithm
    {
        RsaOaep,
        RsaOaepSha256,
        RsaOaepSha384,
        RsaOaepSha512,
        RsaV15,
        Aes128KeyWrap,
        Aes256KeyWrap
    }

    public class SignatureAlgorithmInfo
    {
        public SignatureAlgorithm Algorithm { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Uri { get; set; } = string.Empty;
        public string DigestUri { get; set; } = string.Empty;
        public int MinimumKeySize { get; set; }
        public bool IsRecommended { get; set; }
    }

    public class EncryptionAlgorithmInfo
    {
        public EncryptionAlgorithm Algorithm { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Uri { get; set; } = string.Empty;
        public int KeySize { get; set; }
        public string Mode { get; set; } = string.Empty;
        public bool IsRecommended { get; set; }
    }

    public class KeyWrapAlgorithmInfo
    {
        public KeyWrapAlgorithm Algorithm { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Uri { get; set; } = string.Empty;
        public int MinimumKeySize { get; set; }
        public bool IsRecommended { get; set; }
    }

    public class AS4ValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public string? ProfileName { get; set; }
        
        public static AS4ValidationResult Success() => new() { IsValid = true };
        public static AS4ValidationResult Success(string profileName) => new() { IsValid = true, ProfileName = profileName };
        public void AddError(string error) => Errors.Add(error);
        public void AddWarning(string warning) => Warnings.Add(warning);
    }

    public class AS4SecurityConfig
    {
        public bool SignatureRequired { get; set; }
        public bool EncryptionRequired { get; set; }
        public bool RequireSignature { get; set; }
        public bool RequireEncryption { get; set; }
        public string? SignatureAlgorithm { get; set; }
        public string? DigestAlgorithm { get; set; }
        public string? EncryptionAlgorithm { get; set; }
        public bool RequireTimestamp { get; set; }
        public TimeSpan TimestampTolerance { get; set; }
        public List<SignatureAlgorithm> AllowedSignatureAlgorithms { get; set; } = new();
        public List<EncryptionAlgorithm> AllowedEncryptionAlgorithms { get; set; } = new();
        public bool TimestampRequired { get; set; }
        public TimeSpan? MaxTimestampAge { get; set; }
    }

    public class AS4StoredMessage
    {
        public string MessageId { get; set; } = string.Empty;
        public string? ConversationId { get; set; }
        public AS4Message Message { get; set; } = new();
        public MessageStatus Status { get; set; }
        public DateTime ReceivedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public DateTime? SentAt { get; set; }
        public DateTime? AcknowledgedAt { get; set; }
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public string? ContentType { get; set; }
        public string? ErrorMessage { get; set; }
        public int RetryCount { get; set; }
        public string? ReceiptMessageId { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new();
    }

    public enum MessageStatus
    {
        Draft,
        Received,
        Sending,
        Sent,
        Processing,
        Processed,
        Error,
        Failed,
        Retrying,
        Acknowledged
    }

    public class MessageState
    {
        public string MessageId { get; set; } = string.Empty;
        public MessageStatus Status { get; set; }
        public DateTime Timestamp { get; set; }
        public string? Reason { get; set; }
    }

    public class MessageSearchCriteria
    {
        public string? MessageId { get; set; }
        public string? ConversationId { get; set; }
        public string? PartyId { get; set; }
        public AS4MessageType? MessageType { get; set; }
        public string? Service { get; set; }
        public MessageStatus? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? Skip { get; set; }
        public int? MaxResults { get; set; }
    }

    public class CertificateValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public bool IsExpired { get; set; }
        public bool IsRevoked { get; set; }
        public System.Security.Cryptography.X509Certificates.X509ChainStatusFlags StatusFlags { get; set; }
        public string? RevocationReason { get; set; }
    }

    public enum CertificateRevocationStatus
    {
        Good,
        Revoked,
        Unknown
    }

    public class CertificateInfo
    {
        public string Subject { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Thumbprint { get; set; } = string.Empty;
        public DateTime NotBefore { get; set; }
        public DateTime NotAfter { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public int DaysUntilExpiration { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public bool HasPrivateKey { get; set; }
        public string? SignatureAlgorithm { get; set; }
        public int KeySize { get; set; }
        public List<string> KeyUsages { get; set; } = new();
        public List<string> EnhancedKeyUsages { get; set; } = new();
    }

    public class SignatureInfo
    {
        public bool IsValid { get; set; }
        public string? Algorithm { get; set; }
        public string? CertificateThumbprint { get; set; }
        public DateTime? SigningTime { get; set; }
    }

    public class EncryptionInfo
    {
        public bool IsEncrypted { get; set; }
        public string? Algorithm { get; set; }
        public string? KeyWrapAlgorithm { get; set; }
        public List<string> Recipients { get; set; } = new();
        public string? EncryptionAlgorithm { get; set; }
        public List<string> RecipientIdentifiers { get; set; } = new();
    }

    public class AS4MessageInfo
    {
        public string MessageId { get; set; } = string.Empty;
        public string? RefToMessageId { get; set; }
        public AS4MessageType MessageType { get; set; }
        public DateTime Timestamp { get; set; }
        public MessageStatus Status { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
        public string? FromPartyId { get; set; }
        public string? ToPartyId { get; set; }
        public string? Service { get; set; }
        public string? Action { get; set; }
        public string? ErrorMessage { get; set; }
        public int PayloadCount { get; set; }
        public long TotalSizeBytes { get; set; }
    }

    public class AS4MessageStats
    {
        public int TotalMessages { get; set; }
        public int SuccessfulMessages { get; set; }
        public int FailedMessages { get; set; }
        public int PendingMessages { get; set; }
        public Dictionary<AS4MessageType, int> MessagesByType { get; set; } = new();
        public Dictionary<MessageStatus, int> MessagesByStatus { get; set; } = new();
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public double AverageProcessingTimeMs { get; set; }
    }

    public class AS4StateTransitionResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public MessageStatus? OldStatus { get; set; }
        public MessageStatus? NewStatus { get; set; }
        
        public static AS4StateTransitionResult Failure(string errorMessage) => new() { Success = false, ErrorMessage = errorMessage };
        
        public static AS4StateTransitionResult Failure(string messageId, MessageStatus? oldStatus, MessageStatus? newStatus, string? additionalContext) => 
            new() { Success = false, ErrorMessage = $"MessageId: {messageId}, Context: {additionalContext}", OldStatus = oldStatus, NewStatus = newStatus };
    }

    public class AS4StateTransition
    {
        public string MessageId { get; set; } = string.Empty;
        public MessageStatus FromStatus { get; set; }
        public MessageStatus ToStatus { get; set; }
        public DateTime Timestamp { get; set; }
        public string? Reason { get; set; }
    }

    public class SignatureVerificationResult
    {
        public bool SignatureValid { get; set; }
        public bool CertificateValid { get; set; }
        public System.Security.Cryptography.X509Certificates.X509Certificate2? SignerCertificate { get; set; }
        public string? SignatureAlgorithm { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public bool IsValid { get; set; }
    }
}
