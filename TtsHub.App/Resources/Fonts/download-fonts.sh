#!/bin/bash
# Download Inter fonts from Google Fonts for TtsHub app
# Run from the TtsHub.App/Resources/Fonts directory

FONT_DIR="$(dirname "$0")"

echo "Downloading Inter fonts..."

declare -A fonts=(
    ["Inter-Regular.ttf"]="https://github.com/rsms/inter/releases/download/v4.0/Inter-4.0.zip"
)

# Quick individual TTF download
BASE_URL="https://fonts.gstatic.com/s/inter/v13"

wget -q -O "$FONT_DIR/Inter-Regular.ttf"  "https://fonts.googleapis.com/css2?family=Inter:wght@400" 2>/dev/null || true

# Use fontsource package approach via direct Google Fonts API URLs
FILES=(
    "Inter-Regular.ttf|wght@400"
    "Inter-Medium.ttf|wght@500"
    "Inter-SemiBold.ttf|wght@600"
    "Inter-Bold.ttf|wght@700"
)

echo "Please download Inter fonts manually from:"
echo "https://fonts.google.com/specimen/Inter"
echo ""
echo "Required files in TtsHub.App/Resources/Fonts/:"
echo "  - Inter-Regular.ttf"
echo "  - Inter-Medium.ttf"
echo "  - Inter-SemiBold.ttf"
echo "  - Inter-Bold.ttf"
echo ""
echo "Or install via npm: npm install @fontsource/inter"
echo "Then copy from node_modules/@fontsource/inter/files/"
