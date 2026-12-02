#!/usr/bin/env bash
# Rebuilds the web demo from the current sources and serves it, so the settings page (and the panel) can be
# opened in a browser without running the test suite:
#
#   ./scripts/preview-site.sh           # build into .ui-site and serve it on http://127.0.0.1:8781/
#   ./scripts/preview-site.sh 9000      # ... on another port
#
# It is the same pair of steps `npm test` runs through tools/ui-tests/playwright.config.js, so what the browser
# shows is the real agent/PhoneBox.Agent/settings.html and the real panel, not a mock.
# .ui-site is generated on every run and is ignored by git.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
port="${1:-8781}"
py=python
command -v "$py" >/dev/null 2>&1 || py=python3
cd "$root"
"$py" tools/pages/build.py ".ui-site"
echo "settings: http://127.0.0.1:$port/settings/"
echo "panel:    http://127.0.0.1:$port/panel/"
exec "$py" tools/ui-tests/serve.py ".ui-site" "$port"
