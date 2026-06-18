#!/bin/bash
mkdir -p /home/linh/Downloads/Linh/Linh/voidTest/LocalModels
cd /home/linh/Downloads/Linh/Linh/voidTest/LocalModels

echo "1. Downloading Supertonic-3 model..."
wget -O supertonic-3.onnx "https://huggingface.co/Supertone/supertonic/resolve/main/supertonic-3.onnx?download=true"

echo "2. Downloading Piper engine..."
wget -O piper_linux_x86_64.tar.gz "https://github.com/rhasspy/piper/releases/download/2023.11.14-2/piper_linux_x86_64.tar.gz"
tar xzf piper_linux_x86_64.tar.gz

echo "3. Downloading Piper Chinese Voice..."
mkdir -p piper_voices
cd piper_voices
wget -O zh_CN-huayan-medium.onnx "https://huggingface.co/rhasspy/piper-voices/resolve/main/zh/zh_CN/huayan/medium/zh_CN-huayan-medium.onnx?download=true"
wget -O zh_CN-huayan-medium.onnx.json "https://huggingface.co/rhasspy/piper-voices/resolve/main/zh/zh_CN/huayan/medium/zh_CN-huayan-medium.onnx.json?download=true"

echo "All downloads completed!"
