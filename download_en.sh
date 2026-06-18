#!/bin/bash
cd /home/linh/Downloads/Linh/Linh/voidTest/LocalModels/piper_voices

echo "Downloading Piper English Voice..."
wget -O en_US-lessac-medium.onnx "https://huggingface.co/rhasspy/piper-voices/resolve/main/en/en_US/lessac/medium/en_US-lessac-medium.onnx?download=true"
wget -O en_US-lessac-medium.onnx.json "https://huggingface.co/rhasspy/piper-voices/resolve/main/en/en_US/lessac/medium/en_US-lessac-medium.onnx.json?download=true"
echo "Done!"
