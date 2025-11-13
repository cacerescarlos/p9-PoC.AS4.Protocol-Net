#!/bin/bash

# AS4 Native Processing - Complete Demo Script
# This script demonstrates all native processing capabilities

set -e

API_URL="${API_URL:-http://localhost:5000}"
SCRIPT_DIR="$(dirname "$0")"
SAMPLES_DIR="$SCRIPT_DIR/../samples/messages"

# Colors
GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m'

# Function to print section headers
print_section() {
    echo ""
    echo -e "${CYAN}========================================${NC}"
    echo -e "${CYAN}$1${NC}"
    echo -e "${CYAN}========================================${NC}"
    echo ""
}

# Function to print step
print_step() {
    echo -e "${BLUE}▶ $1${NC}"
}

# Function to wait for user
wait_user() {
    echo -e "${YELLOW}Press Enter to continue...${NC}"
    read
}

clear
echo -e "${GREEN}"
cat << "EOF"
   ___   _____ _  _     _   _       _   _           
  / _ \ / ____| || |   | \ | |     | | (_)          
 / /_\ \ (___ | || |_  |  \| | __ _| |_ ___   _____ 
 |  _  |\___ \|__   _| | . ` |/ _` | __| \ \ / / _ \
 | | | |____) |  | |   | |\  | (_| | |_| |\ V /  __/
 \_| |_/_____/   |_|   |_| \_|\__,_|\__|_| \_/ \___|
                                                     
 Native Processing - Complete Demo
EOF
echo -e "${NC}"

echo "API URL: $API_URL"
echo "Samples: $SAMPLES_DIR"
echo ""

# Check server availability
print_step "Checking server availability..."
if ! curl -s -o /dev/null -w "%{http_code}" "$API_URL/api/as4/native/health" | grep -q "200"; then
    echo -e "${YELLOW}⚠ Server is not responding. Please start the API first:${NC}"
    echo "  cd POC.AS4.Protocol.API && dotnet run"
    exit 1
fi
echo -e "${GREEN}✓ Server is running${NC}"
wait_user

# Demo Flow

print_section "1. HEALTH CHECK - System Status"
print_step "GET /api/as4/native/health"
curl -s "$API_URL/api/as4/native/health" | jq .
wait_user

print_section "2. PARSE - Extract Message Information"
print_step "POST /api/as4/native/parse"
echo "Parsing eDelivery message (without processing)..."
curl -s -X POST "$API_URL/api/as4/native/parse" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml" | jq .
wait_user

print_section "3. VALIDATE STRUCTURE - XML Schema Validation"
print_step "POST /api/as4/native/validate-structure"
echo "Validating XML structure..."
curl -s -X POST "$API_URL/api/as4/native/validate-structure" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml" | jq .
wait_user

print_section "4. VALIDATE PROFILE - eDelivery Rules"
print_step "POST /api/as4/native/validate-profile?profile=eDelivery"
echo "Validating against eDelivery profile..."
curl -s -X POST "$API_URL/api/as4/native/validate-profile?profile=eDelivery" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml" | jq .
wait_user

print_section "5. VALIDATE PROFILE - PEPPOL Rules"
print_step "POST /api/as4/native/validate-profile?profile=PEPPOL"
echo "Validating PEPPOL message against its profile..."
curl -s -X POST "$API_URL/api/as4/native/validate-profile?profile=PEPPOL" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/PEPPOL-UserMessage-Simple.xml" | jq .
wait_user

print_section "6. CROSS-VALIDATION - Wrong Profile (Expected Errors)"
print_step "POST /api/as4/native/validate-profile?profile=PEPPOL"
echo "Trying to validate eDelivery message as PEPPOL (should fail)..."
curl -s -X POST "$API_URL/api/as4/native/validate-profile?profile=PEPPOL" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml" | jq .
echo ""
echo -e "${YELLOW}Note: Errors are expected - this demonstrates profile validation${NC}"
wait_user

print_section "7. PROCESS - Complete Flow (eDelivery)"
print_step "POST /api/as4/native/process"
echo "Processing eDelivery message (parse → validate → store → receipt)..."
curl -s -X POST "$API_URL/api/as4/native/process" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml" | jq .
wait_user

print_section "8. PROCESS - Complete Flow (PEPPOL)"
print_step "POST /api/as4/native/process"
echo "Processing PEPPOL message..."
curl -s -X POST "$API_URL/api/as4/native/process" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/PEPPOL-UserMessage-Simple.xml" | jq .
wait_user

print_section "9. PROCESS - Complete Flow (Generic)"
print_step "POST /api/as4/native/process"
echo "Processing Generic message..."
curl -s -X POST "$API_URL/api/as4/native/process" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/Generic-UserMessage-Simple.xml" | jq .
wait_user

print_section "10. GENERATE RECEIPT - Manual Receipt Generation"
print_step "POST /api/as4/native/generate-receipt?messageId=msg-edelivery-001@example.com"
echo "Generating AS4 Receipt for eDelivery message..."
RECEIPT_RESPONSE=$(curl -s -X POST "$API_URL/api/as4/native/generate-receipt?messageId=msg-edelivery-001@example.com" \
  -H "Content-Type: application/soap+xml" \
  --data-binary "@$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml")

echo "$RECEIPT_RESPONSE" | jq .

# Save receipt XML
RECEIPT_XML=$(echo "$RECEIPT_RESPONSE" | jq -r '.receiptXml // empty')
if [ -n "$RECEIPT_XML" ]; then
    echo "$RECEIPT_XML" > "$SAMPLES_DIR/generated-receipt-demo.xml"
    echo ""
    echo -e "${GREEN}✓ Receipt saved to: generated-receipt-demo.xml${NC}"
fi
wait_user

print_section "11. STORAGE STATS - Message Statistics"
print_step "GET /api/as4/native/storage/stats"
echo "Getting message statistics..."
curl -s "$API_URL/api/as4/native/storage/stats?fromDate=2025-11-13T00:00:00Z&toDate=2025-11-13T23:59:59Z" | jq .
wait_user

print_section "12. STORAGE SEARCH - Find Messages"
print_step "POST /api/as4/native/storage/search"
echo "Searching for all processed messages..."
curl -s -X POST "$API_URL/api/as4/native/storage/search" \
  -H "Content-Type: application/json" \
  -d '{
    "fromDate": "2025-11-13T00:00:00Z",
    "maxResults": 10
  }' | jq .
wait_user

print_section "13. STORAGE MESSAGE - Get Specific Message"
print_step "GET /api/as4/native/storage/message/msg-edelivery-001@example.com"
echo "Getting eDelivery message details..."
curl -s "$API_URL/api/as4/native/storage/message/msg-edelivery-001@example.com" | jq .
wait_user

print_section "14. STORAGE HISTORY - Message State Transitions"
print_step "GET /api/as4/native/storage/message/msg-edelivery-001@example.com/history"
echo "Getting message processing history..."
curl -s "$API_URL/api/as4/native/storage/message/msg-edelivery-001@example.com/history" | jq .
wait_user

print_section "15. CERTIFICATES - List Available Certificates"
print_step "GET /api/as4/native/certificates"
echo "Listing configured certificates..."
curl -s "$API_URL/api/as4/native/certificates" | jq .
wait_user

print_section "16. SECURITY - Signature Algorithms"
print_step "GET /api/as4/native/security/signature/algorithms"
echo "Getting supported signature algorithms..."
curl -s "$API_URL/api/as4/native/security/signature/algorithms" | jq .
wait_user

print_section "17. SECURITY - Encryption Algorithms"
print_step "GET /api/as4/native/security/encryption/algorithms"
echo "Getting supported encryption algorithms..."
curl -s "$API_URL/api/as4/native/security/encryption/algorithms" | jq .

print_section "DEMO COMPLETE!"
echo -e "${GREEN}"
cat << "EOF"
╔═══════════════════════════════════════════╗
║                                           ║
║   ✓ All endpoints demonstrated            ║
║   ✓ 3 messages processed                  ║
║   ✓ Receipts generated                    ║
║   ✓ Storage and auditing shown            ║
║                                           ║
║   Next steps:                             ║
║   - Configure certificates                ║
║   - Enable message signing                ║
║   - Enable message encryption             ║
║                                           ║
╚═══════════════════════════════════════════╝
EOF
echo -e "${NC}"

echo ""
echo "Demo artifacts:"
echo "  - Generated receipt: $SAMPLES_DIR/generated-receipt-demo.xml"
echo ""
echo "For more details, see:"
echo "  - DEMO-GUIDE.md - Complete documentation"
echo "  - TEST-COMMANDS.md - Individual commands"
echo "  - JSON-EXAMPLES.md - Payload examples"
echo ""
