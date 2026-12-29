#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
base="${SHILU_HOME:-$HOME/Library/Application Support/Shilu}"
export UV_PYTHON_INSTALL_DIR="$base/python"
export UV_NO_CONFIG=1
export UV_NO_PROGRESS=1
export UV_CACHE_DIR="$base/cache"
uv="../MacOS/uv"
mkdir -p "$base"
printf 'progress\t8\t正在准备 Python 3.12…\n'
if [[ ! -x "$base/runtime/bin/python" ]]; then
  "$uv" venv --managed-python --python 3.12 "$base/runtime"
fi
printf 'progress\t28\t正在安装本地音视频与转写组件…\n'
"$uv" pip install --python "$base/runtime/bin/python" --only-binary :all: -r requirements.txt
"$base/runtime/bin/python" -I -c "import av,requests,PIL,onnxruntime,faster_whisper"
printf 'ready\t本机处理环境已就绪\n'
