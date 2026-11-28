#!/usr/bin/env bash
# Install the HoloOcean 2.4.0 Python client and the Ocean world package.
#
# HoloOcean's source is private. GitHub must be linked to an Epic Games account
# or the clone returns "repository not found". See:
# https://byu-holoocean.github.io/holoocean-docs/v2.4.0/usage/installation.html
#
# The Ocean binaries are several gigabytes and are not stored in git.
# A Vulkan-capable GPU is required to run a scenario.

set -euo pipefail

REF="${HOLOOCEAN_REF:-v2.4.0}"
DEST="${HOLOOCEAN_DIR:-${HOME}/holoocean}"

if ! command -v git >/dev/null 2>&1; then
  echo "git is required" >&2
  exit 1
fi

if [[ ! -d "${DEST}/.git" ]]; then
  echo "Cloning HoloOcean ${REF} into ${DEST}"
  git clone --branch "${REF}" --depth 1 https://github.com/byu-holoocean/HoloOcean.git "${DEST}"
else
  echo "Updating ${DEST} to ${REF}"
  git -C "${DEST}" fetch --depth 1 origin "${REF}"
  git -C "${DEST}" checkout "${REF}"
fi

PIP_FLAGS=()
if python3 -m pip install --help 2>/dev/null | grep -q -- '--break-system-packages'; then
  PIP_FLAGS+=(--break-system-packages)
fi

python3 -m pip install "${PIP_FLAGS[@]}" "${DEST}/client"
python3 -c "import holoocean; holoocean.install('Ocean')"

echo "HoloOcean ${REF} client and Ocean worlds are installed."
echo "Launch with: ros2 launch okmr_sim sim.launch.py"
