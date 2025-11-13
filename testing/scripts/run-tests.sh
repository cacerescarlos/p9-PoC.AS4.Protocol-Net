#!/bin/bash

# AS4 Native Endpoints - Test Script
# Este script ejecuta pruebas básicas contra los endpoints AS4 Native

set -e  # Salir si hay errores

# Configuración
API_URL="${API_URL:-http://localhost:5000}"
SCRIPT_DIR="$(dirname "$0")"
SAMPLES_DIR="$SCRIPT_DIR/../samples/messages"

# Colores para output
GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

echo "=========================================="
echo "AS4 Native Endpoints - Test Suite"
echo "=========================================="
echo "API URL: $API_URL"
echo "Samples Directory: $SAMPLES_DIR"
echo ""

# Función para imprimir resultados
print_result() {
    if [ $1 -eq 0 ]; then
        echo -e "${GREEN}✓ $2${NC}"
    else
        echo -e "${RED}✗ $2${NC}"
    fi
}

# Test 1: Verificar que el servidor está disponible
echo "Test 1: Checking server availability..."
if curl -s -o /dev/null -w "%{http_code}" "$API_URL/api/as4/native/info" | grep -q "200"; then
    print_result 0 "Server is running"
else
    print_result 1 "Server is not responding"
    echo "Please start the API server first: dotnet run"
    exit 1
fi
echo ""

# Test 2: Enviar mensaje eDelivery
echo "Test 2: Sending eDelivery message..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$API_URL/api/as4/native/send" \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "eDelivery message sent successfully"
else
    print_result 1 "Failed to send eDelivery message (HTTP $HTTP_CODE)"
fi
echo ""

# Test 3: Enviar mensaje PEPPOL
echo "Test 3: Sending PEPPOL message..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$API_URL/api/as4/native/send" \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  --data-binary "@$SAMPLES_DIR/PEPPOL-UserMessage-Simple.xml")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "PEPPOL message sent successfully"
else
    print_result 1 "Failed to send PEPPOL message (HTTP $HTTP_CODE)"
fi
echo ""

# Test 4: Enviar mensaje Generic
echo "Test 4: Sending Generic message..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$API_URL/api/as4/native/send" \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  --data-binary "@$SAMPLES_DIR/Generic-UserMessage-Simple.xml")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "Generic message sent successfully"
else
    print_result 1 "Failed to send Generic message (HTTP $HTTP_CODE)"
fi
echo ""

# Test 5: Consultar mensaje eDelivery
echo "Test 5: Querying eDelivery message..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X GET "$API_URL/api/as4/native/messages/msg-edelivery-001@example.com" \
  -H "Accept: application/json")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "eDelivery message retrieved successfully"
else
    print_result 1 "Failed to retrieve eDelivery message (HTTP $HTTP_CODE)"
fi
echo ""

# Test 6: Buscar mensajes
echo "Test 6: Searching messages..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$API_URL/api/as4/native/messages/search" \
  -H "Content-Type: application/json" \
  -d '{"maxResults": 10}')

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "Message search successful"
else
    print_result 1 "Failed to search messages (HTTP $HTTP_CODE)"
fi
echo ""

# Test 7: Obtener estadísticas
echo "Test 7: Getting statistics..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X GET "$API_URL/api/as4/native/stats" \
  -H "Accept: application/json")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "Statistics retrieved successfully"
else
    print_result 1 "Failed to retrieve statistics (HTTP $HTTP_CODE)"
fi
echo ""

# Test 8: Validar mensaje
echo "Test 8: Validating message..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$API_URL/api/as4/native/validate" \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "Message validation successful"
else
    print_result 1 "Message validation failed (HTTP $HTTP_CODE)"
fi
echo ""

# Test 9: Recibir mensaje
echo "Test 9: Receiving message..."
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$API_URL/api/as4/native/receive" \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  --data-binary "@$SAMPLES_DIR/Generic-UserMessage-Simple.xml")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
if [ "$HTTP_CODE" = "200" ]; then
    print_result 0 "Message received successfully"
else
    print_result 1 "Failed to receive message (HTTP $HTTP_CODE)"
fi
echo ""

echo "=========================================="
echo "Test Suite Completed"
echo "=========================================="
