#!/usr/bin/env bash
# One-time setup after the dev container is created. Offline-safe: it installs
# pinned local tooling and never signs in to Azure or calls any cloud API.
set -euo pipefail

cd "$(dirname "$0")/.."

echo "==> slides/node_modules volume ownership"
sudo chown -R "$(id -un):$(id -gn)" slides/node_modules

echo "==> Python tooling in ~/.venv (pinned, same as CI; Ubuntu blocks system pip, PEP 668)"
if ! python3 -m venv "$HOME/.venv" 2>/dev/null; then
  sudo apt-get update -qq && sudo apt-get install -y -qq python3-venv
  python3 -m venv "$HOME/.venv"
fi
"$HOME/.venv/bin/python" -m pip install --quiet --disable-pip-version-check \
  apm-cli==0.39.2 -r tools/requirements-speaker.txt

echo "==> .NET restore"
dotnet restore tests/MerlinOps.Tests/MerlinOps.Tests.csproj
dotnet restore src/MerlinOps.AppHost/MerlinOps.AppHost.csproj

echo "==> Slidev dependencies and Playwright Chromium (browser E2E)"
(cd slides && npm ci --no-audit --no-fund && npx playwright install --with-deps chromium)

echo "==> Toolchain"
dotnet --version
node --version
"$HOME/.venv/bin/python" --version
pwsh -NoLogo -NoProfile -Command '$PSVersionTable.PSVersion.ToString()'
terraform -version | sed -n 1p   # sed drains the pipe: head would SIGPIPE terraform under pipefail
az version --query '"azure-cli"' -o tsv
"$HOME/.venv/bin/apm" --version

cat <<'EOF'

MerlinOps dev container is ready. Local demo, no Azure needed:
  Terminal 1:  dotnet run --project src/MerlinOps.Api
  Terminal 2:  cd slides && npm run dev
Tests:         dotnet test tests/MerlinOps.Tests/MerlinOps.Tests.csproj
               cd slides && npm test && npx playwright test
EOF
