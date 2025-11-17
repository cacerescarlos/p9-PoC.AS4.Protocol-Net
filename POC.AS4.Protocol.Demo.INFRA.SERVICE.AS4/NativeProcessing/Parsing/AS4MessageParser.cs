using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Parsing
{
    public class AS4MessageParser : IAS4MessageParser
    {
        public async Task<AS4Message?> ParseAsync(byte[] rawContent, string? contentType)
        {
            try
            {
                if (rawContent == null || rawContent.Length == 0)
                    return null;

                var contentString = Encoding.UTF8.GetString(rawContent);

                // Limpiar contenido si incluye headers HTTP (como en tu ExtractorXmlAS4)
                contentString = CleanHttpHeaders(contentString);

                var message = new AS4Message
                {
                    RawContent = Encoding.UTF8.GetBytes(contentString),
                    ContentType = contentType
                };

                // Parsear según el tipo de contenido
                if (contentType?.Contains("multipart/related") == true)
                {
                    await ParseMultipartMessage(message, contentString);
                }
                else if (contentType?.Contains("application/soap+xml") == true)
                {
                    await ParseSoapOnlyMessage(message, contentString);
                }
                else
                {
                    // Intento automático de detección
                    if (contentString.Contains("multipart") || contentString.Contains("boundary"))
                    {
                        await ParseMultipartMessage(message, contentString);
                    }
                    else
                    {
                        await ParseSoapOnlyMessage(message, contentString);
                    }
                }

                return message;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<bool> IsValidAS4MessageAsync(byte[] content)
        {
            try
            {
                var contentString = Encoding.UTF8.GetString(content);
                contentString = CleanHttpHeaders(contentString);

                // Validaciones básicas AS4
                return contentString.Contains("http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/") &&
                       (contentString.Contains("UserMessage") ||
                        contentString.Contains("SignalMessage") ||
                        contentString.Contains("Receipt") ||
                        contentString.Contains("Error"));
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<AS4PayloadInfo>> ExtractPayloadsAsync(byte[] content, string? contentType)
        {
            var payloads = new List<AS4PayloadInfo>();

            try
            {
                if (contentType?.Contains("multipart/related") == true)
                {
                    var contentString = Encoding.UTF8.GetString(content);
                    contentString = CleanHttpHeaders(contentString);

                    // Extraer boundary
                    var boundaryMatch = Regex.Match(contentType, @"boundary=""?([^"";\s]+)""?", RegexOptions.IgnoreCase);
                    if (boundaryMatch.Success)
                    {
                        var boundary = boundaryMatch.Groups[1].Value;
                        payloads = ParseMultipartPayloads(contentString, boundary);
                    }
                }
            }
            catch
            {
                // Log error pero no fallar
            }

            return payloads;
        }

        public async Task<AS4SecurityInfo?> ExtractSecurityInfoAsync(byte[] content)
        {
            try
            {
                var contentString = Encoding.UTF8.GetString(content);
                contentString = CleanHttpHeaders(contentString);

                var doc = XDocument.Parse(ExtractSoapEnvelope(contentString));

                var securityInfo = new AS4SecurityInfo();

                // Buscar WS-Security header
                var security = doc.Descendants()
                    .FirstOrDefault(x => x.Name.LocalName == "Security" &&
                                   x.Name.NamespaceName.Contains("wss"));

                if (security != null)
                {
                    // Verificar firma
                    var signature = security.Descendants()
                        .FirstOrDefault(x => x.Name.LocalName == "Signature");
                    securityInfo.IsSigned = signature != null;

                    // Verificar timestamp
                    var timestamp = security.Descendants()
                        .FirstOrDefault(x => x.Name.LocalName == "Timestamp");

                    if (timestamp != null)
                    {
                        var created = timestamp.Descendants()
                            .FirstOrDefault(x => x.Name.LocalName == "Created")?.Value;
                        var expires = timestamp.Descendants()
                            .FirstOrDefault(x => x.Name.LocalName == "Expires")?.Value;

                        if (DateTime.TryParse(created, out var createdDate))
                            securityInfo.TimestampCreated = createdDate;
                        if (DateTime.TryParse(expires, out var expiresDate))
                            securityInfo.TimestampExpires = expiresDate;
                    }
                }

                return securityInfo;
            }
            catch
            {
                return null;
            }
        }

        private string CleanHttpHeaders(string content)
        {
            // Implementar la misma lógica que tienes en ExtractorXmlAS4
            if (content.StartsWith("date:", StringComparison.OrdinalIgnoreCase) ||
                content.StartsWith("Date:", StringComparison.OrdinalIgnoreCase) ||
                content.Contains("\nmime-version:", StringComparison.OrdinalIgnoreCase))
            {
                var bodyStartIndex = content.IndexOf("\r\n\r\n");
                if (bodyStartIndex == -1)
                {
                    bodyStartIndex = content.IndexOf("\n\n");
                }

                if (bodyStartIndex != -1)
                {
                    return content.Substring(bodyStartIndex + 4);
                }
            }

            return content;
        }

        private async Task ParseMultipartMessage(AS4Message message, string content)
        {
            // Extraer SOAP envelope (primera parte)
            var soapEnvelope = ExtractSoapEnvelope(content);
            await ParseSoapHeaders(message, soapEnvelope);

            // Extraer payloads (partes restantes)
            var contentType = message.ContentType ?? "";
            var boundaryMatch = Regex.Match(contentType, @"boundary=""?([^"";\s]+)""?", RegexOptions.IgnoreCase);

            if (boundaryMatch.Success)
            {
                var boundary = boundaryMatch.Groups[1].Value;
                message.Payloads = ParseMultipartPayloads(content, boundary);
            }
        }

        private async Task ParseSoapOnlyMessage(AS4Message message, string content)
        {
            await ParseSoapHeaders(message, content);
            
            // Extraer payload del soap:Body si existe
            try
            {
                var doc = XDocument.Parse(content);
                var soapNs = XNamespace.Get("http://www.w3.org/2003/05/soap-envelope");
                var soapAltNs = XNamespace.Get("http://schemas.xmlsoap.org/soap/envelope/");
                
                var body = doc.Descendants(soapNs + "Body").FirstOrDefault() 
                    ?? doc.Descendants(soapAltNs + "Body").FirstOrDefault();
                
                if (body != null && body.HasElements)
                {
                    var bodyContent = body.FirstNode;
                    if (bodyContent != null)
                    {
                        var contentBytes = Encoding.UTF8.GetBytes(bodyContent.ToString());
                        
                        // Si ya hay un payload placeholder del PayloadInfo, actualizarlo
                        if (message.Payloads.Count > 0)
                        {
                            message.Payloads[0].Content = contentBytes;
                        }
                        else
                        {
                            // Sino, crear uno nuevo
                            var payload = new AS4PayloadInfo
                            {
                                PartId = "soap-body-content",
                                ContentId = "soap-body-content",
                                MimeType = "application/xml",
                                Content = contentBytes
                            };
                            message.Payloads.Add(payload);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error extracting SOAP body payload: {ex.Message}");
            }
        }

        private async Task ParseSoapHeaders(AS4Message message, string soapContent)
        {
            try
            {
                var doc = XDocument.Parse(soapContent);
                
                // Buscar el namespace correcto - puede ser ebms o ebxml-messaging
                var ns = XNamespace.Get("http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/");
                var nsAlt = XNamespace.Get("http://docs.oasis-open.org/ebxml-messaging/ebms/v3.0/ns/core/200704/");

                // Buscar UserMessage o SignalMessage con ambos namespaces
                var userMessage = doc.Descendants(ns + "UserMessage").FirstOrDefault() 
                    ?? doc.Descendants(nsAlt + "UserMessage").FirstOrDefault();
                    
                var signalMessage = doc.Descendants(ns + "SignalMessage").FirstOrDefault()
                    ?? doc.Descendants(nsAlt + "SignalMessage").FirstOrDefault();

                // Determinar qué namespace está usando el documento
                var activeNs = userMessage?.Name.Namespace ?? signalMessage?.Name.Namespace ?? ns;

                if (userMessage != null)
                {
                    message.MessageType = AS4MessageType.UserMessage;
                    ParseUserMessage(message, userMessage, activeNs);
                }
                else if (signalMessage != null)
                {
                    var receipt = signalMessage.Descendants(activeNs + "Receipt").FirstOrDefault();
                    var error = signalMessage.Descendants(activeNs + "Error").FirstOrDefault();

                    if (receipt != null)
                        message.MessageType = AS4MessageType.Receipt;
                    else if (error != null)
                        message.MessageType = AS4MessageType.Error;

                    ParseSignalMessage(message, signalMessage, activeNs);
                }
            }
            catch (Exception ex)
            {
                // Log error pero no fallar completamente
                System.Diagnostics.Debug.WriteLine($"Error parsing SOAP headers: {ex.Message}");
            }
        }

        private void ParseUserMessage(AS4Message message, XElement userMessage, XNamespace ns)
        {
            // MessageInfo
            var messageInfo = userMessage.Element(ns + "MessageInfo");
            if (messageInfo != null)
            {
                message.MessageId = messageInfo.Element(ns + "MessageId")?.Value ?? "";
                message.RefToMessageId = messageInfo.Element(ns + "RefToMessageId")?.Value ?? "";
                if (DateTime.TryParse(messageInfo.Element(ns + "Timestamp")?.Value, out var timestamp))
                    message.Timestamp = timestamp;
            }

            // PartyInfo
            var partyInfo = userMessage.Element(ns + "PartyInfo");
            if (partyInfo != null)
            {
                var from = partyInfo.Element(ns + "From");
                var to = partyInfo.Element(ns + "To");

                if (from != null)
                {
                    message.From = new AS4PartyInfo
                    {
                        PartyId = from.Element(ns + "PartyId")?.Value ?? "",
                        PartyIdType = from.Element(ns + "PartyId")?.Attribute("type")?.Value ?? "",
                        Role = from.Element(ns + "Role")?.Value ?? ""
                    };
                }

                if (to != null)
                {
                    message.To = new AS4PartyInfo
                    {
                        PartyId = to.Element(ns + "PartyId")?.Value ?? "",
                        PartyIdType = to.Element(ns + "PartyId")?.Attribute("type")?.Value ?? "",
                        Role = to.Element(ns + "Role")?.Value ?? ""
                    };
                }
            }

            // CollaborationInfo
            var collabInfo = userMessage.Element(ns + "CollaborationInfo");
            if (collabInfo != null)
            {
                message.CollaborationInfo = new AS4CollaborationInfo
                {
                    Service = collabInfo.Element(ns + "Service")?.Value ?? "",
                    ServiceType = collabInfo.Element(ns + "Service")?.Attribute("type")?.Value ?? "",
                    Action = collabInfo.Element(ns + "Action")?.Value ?? "",
                    ConversationId = collabInfo.Element(ns + "ConversationId")?.Value ?? ""
                };
            }

            // MessageProperties
            var messageProperties = userMessage.Element(ns + "MessageProperties");
            if (messageProperties != null)
            {
                foreach (var property in messageProperties.Elements(ns + "Property"))
                {
                    var name = property.Attribute("name")?.Value;
                    var value = property.Value;
                    if (!string.IsNullOrEmpty(name))
                    {
                        message.Properties[name] = value ?? "";
                    }
                }
            }

            // PayloadInfo - Extraer información de los payloads esperados
            var payloadInfo = userMessage.Element(ns + "PayloadInfo");
            if (payloadInfo != null)
            {
                foreach (var partInfo in payloadInfo.Elements(ns + "PartInfo"))
                {
                    var href = partInfo.Attribute("href")?.Value;
                    if (!string.IsNullOrEmpty(href))
                    {
                        // Crear un placeholder para el payload que se llenará después
                        var payloadPlaceholder = new AS4PayloadInfo
                        {
                            ContentId = href.Replace("cid:", ""),
                            PartId = href.Replace("cid:", ""),
                            MimeType = "application/xml" // Default, se actualizará si hay PartProperties
                        };

                        // Extraer PartProperties si existen
                        var partProperties = partInfo.Element(ns + "PartProperties");
                        if (partProperties != null)
                        {
                            foreach (var prop in partProperties.Elements(ns + "Property"))
                            {
                                var propName = prop.Attribute("name")?.Value;
                                var propValue = prop.Value;
                                
                                if (propName == "MimeType")
                                {
                                    payloadPlaceholder.MimeType = propValue;
                                }
                            }
                        }

                        // Nota: El contenido se llenará en ParseSoapOnlyMessage o ParseMultipartMessage
                        message.Payloads.Add(payloadPlaceholder);
                    }
                }
            }
        }

        private void ParseSignalMessage(AS4Message message, XElement signalMessage, XNamespace ns)
        {
            // MessageInfo básico para SignalMessage
            var messageInfo = signalMessage.Element(ns + "MessageInfo");
            if (messageInfo != null)
            {
                message.MessageId = messageInfo.Element(ns + "MessageId")?.Value ?? "";
                message.RefToMessageId = messageInfo.Element(ns + "RefToMessageId")?.Value ?? "";
                if (DateTime.TryParse(messageInfo.Element(ns + "Timestamp")?.Value, out var timestamp))
                    message.Timestamp = timestamp;
            }
        }

        private string ExtractSoapEnvelope(string content)
        {
            if (content.Contains("multipart") && content.Contains("boundary"))
            {
                // Para multipart, buscar la primera parte que contiene SOAP
                var parts = content.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var part in parts)
                {
                    if (part.Contains("soap:Envelope") || part.Contains("Envelope"))
                    {
                        // Extraer solo el XML, omitir headers MIME
                        var lines = part.Split('\n');
                        var xmlStart = -1;
                        for (int i = 0; i < lines.Length; i++)
                        {
                            if (lines[i].TrimStart().StartsWith("<?xml") || lines[i].TrimStart().StartsWith("<soap:") || lines[i].TrimStart().StartsWith("<Envelope"))
                            {
                                xmlStart = i;
                                break;
                            }
                        }

                        if (xmlStart >= 0)
                        {
                            return string.Join('\n', lines.Skip(xmlStart));
                        }
                    }
                }
            }

            return content;
        }

        private List<AS4PayloadInfo> ParseMultipartPayloads(string content, string boundary)
        {
            var payloads = new List<AS4PayloadInfo>();

            try
            {
                var parts = content.Split(new[] { $"--{boundary}" }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var part in parts.Skip(1)) // Skip primera parte (SOAP)
                {
                    if (part.Trim().StartsWith("--") || string.IsNullOrWhiteSpace(part))
                        continue;

                    var payload = ParseSinglePayload(part);
                    if (payload != null)
                    {
                        payloads.Add(payload);
                    }
                }
            }
            catch
            {
                // Log error
            }

            return payloads;
        }

        private AS4PayloadInfo? ParseSinglePayload(string part)
        {
            try
            {
                var lines = part.Split('\n');
                var payload = new AS4PayloadInfo();
                var contentStartIndex = -1;

                // Parsear headers MIME
                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i].Trim();

                    if (string.IsNullOrEmpty(line))
                    {
                        contentStartIndex = i + 1;
                        break;
                    }

                    if (line.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase))
                    {
                        payload.MimeType = line.Substring("Content-Type:".Length).Trim();
                    }
                    else if (line.StartsWith("Content-ID:", StringComparison.OrdinalIgnoreCase))
                    {
                        payload.ContentId = line.Substring("Content-ID:".Length).Trim().Trim('<', '>');
                        payload.PartId = payload.ContentId;
                    }
                }

                // Extraer contenido
                if (contentStartIndex >= 0 && contentStartIndex < lines.Length)
                {
                    var contentLines = lines.Skip(contentStartIndex);
                    var contentString = string.Join('\n', contentLines).Trim();
                    payload.Content = Encoding.UTF8.GetBytes(contentString);
                }

                return payload.Content.Length > 0 ? payload : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
