#!/bin/bash
cd /home/linh/Downloads/Linh/Linh/voidTest/LocalModels/piper_voices

echo "Downloading French (fr_FR-siwis-medium)..."
wget -q --show-progress -O fr_FR-siwis-medium.onnx "https://huggingface.co/rhasspy/piper-voices/resolve/main/fr/fr_FR/siwis/medium/fr_FR-siwis-medium.onnx?download=true"
wget -q --show-progress -O fr_FR-siwis-medium.onnx.json "https://huggingface.co/rhasspy/piper-voices/resolve/main/fr/fr_FR/siwis/medium/fr_FR-siwis-medium.onnx.json?download=true"

echo "Downloading German (de_DE-thorsten-medium)..."
wget -q --show-progress -O de_DE-thorsten-medium.onnx "https://huggingface.co/rhasspy/piper-voices/resolve/main/de/de_DE/thorsten/medium/de_DE-thorsten-medium.onnx?download=true"
wget -q --show-progress -O de_DE-thorsten-medium.onnx.json "https://huggingface.co/rhasspy/piper-voices/resolve/main/de/de_DE/thorsten/medium/de_DE-thorsten-medium.onnx.json?download=true"

echo "Downloading Spanish (es_ES-sharvard-medium)..."
wget -q --show-progress -O es_ES-sharvard-medium.onnx "https://huggingface.co/rhasspy/piper-voices/resolve/main/es/es_ES/sharvard/medium/es_ES-sharvard-medium.onnx?download=true"
wget -q --show-progress -O es_ES-sharvard-medium.onnx.json "https://huggingface.co/rhasspy/piper-voices/resolve/main/es/es_ES/sharvard/medium/es_ES-sharvard-medium.onnx.json?download=true"

echo "Downloading Russian (ru_RU-irina-medium)..."
wget -q --show-progress -O ru_RU-irina-medium.onnx "https://huggingface.co/rhasspy/piper-voices/resolve/main/ru/ru_RU/irina/medium/ru_RU-irina-medium.onnx?download=true"
wget -q --show-progress -O ru_RU-irina-medium.onnx.json "https://huggingface.co/rhasspy/piper-voices/resolve/main/ru/ru_RU/irina/medium/ru_RU-irina-medium.onnx.json?download=true"

echo "All European models downloaded successfully!"
